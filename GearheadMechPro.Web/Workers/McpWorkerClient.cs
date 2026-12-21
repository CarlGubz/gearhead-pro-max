// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GearheadMechPro.Web.Workers;

/// <summary>The answer of a tool of a worker: its text (JSON when it is JSON), its images, and whether it failed.</summary>
public sealed class ToolResult
{
    public bool IsError { get; init; }
    public string Text { get; init; } = "";
    public JsonNode? Json { get; init; }
    public List<ToolImage> Images { get; init; } = new();

    /// <summary>The answer as the browser receives it: the JSON when there is one, else the text.</summary>
    public JsonObject ToResponse()
    {
        JsonObject response = new()
        {
            ["isError"] = IsError,
            ["result"] = Json?.DeepClone() ?? JsonValue.Create(Text)
        };
        if (Images.Count > 0)
        {
            JsonArray images = new();
            foreach (ToolImage image in Images)
                images.Add(new JsonObject { ["mimeType"] = image.MimeType, ["data"] = image.Base64 });
            response["images"] = images;
        }
        return response;
    }
}

public sealed record ToolImage(string MimeType, string Base64);

/// <summary>A failure of the worker itself (not of the Python a user ran): unreachable, crashed, refused.</summary>
public sealed class WorkerException : Exception
{
    public int StatusCode { get; }

    public WorkerException(string message, int statusCode = StatusCodes.Status502BadGateway, Exception? inner = null)
        : base(message, inner)
    {
        StatusCode = statusCode;
    }
}

/// <summary>
/// The MCP (JSON-RPC over HTTP) client of one worker. The worker listens on 127.0.0.1 only, wants the bearer
/// token the host gave it, and refuses any request with an Origin header - which a server-side HttpClient never
/// sends - so it can only be reached through this host.
/// </summary>
public sealed class McpWorkerClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };
    private readonly HttpClient _http;
    private readonly string _token;
    private long _nextId;

    public Uri Endpoint { get; }

    public McpWorkerClient(HttpClient http, Uri endpoint, string token)
    {
        _http = http;
        Endpoint = endpoint;
        _token = token;
    }

    public async Task<JsonNode?> InitializeAsync(CancellationToken cancellationToken)
    {
        JsonObject parameters = new()
        {
            ["protocolVersion"] = "2025-06-18",
            ["capabilities"] = new JsonObject(),
            ["clientInfo"] = new JsonObject { ["name"] = "gearhead-mech-pro-web", ["version"] = "1.0.0" }
        };
        return await SendAsync("initialize", parameters, TimeSpan.FromSeconds(15), cancellationToken);
    }

    /// <summary>Calls a tool and waits up to the given time (the worker answers a long call with a call id first).</summary>
    public async Task<ToolResult> CallToolAsync(string name, JsonObject? arguments, TimeSpan timeout,
                                                CancellationToken cancellationToken)
    {
        JsonObject parameters = new()
        {
            ["name"] = name,
            ["arguments"] = arguments ?? new JsonObject()
        };
        JsonNode? result = await SendAsync("tools/call", parameters, timeout, cancellationToken);
        return ParseToolResult(result);
    }

    /// <summary>Forwards a raw JSON-RPC body (the /mcp proxy) and returns the raw answer.</summary>
    public async Task<(int Status, string Body, string ContentType)> ForwardAsync(string body, TimeSpan timeout,
                                                                                 CancellationToken cancellationToken)
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(timeout);
        using HttpRequestMessage request = CreateRequest(body);
        try
        {
            using HttpResponseMessage response = await _http.SendAsync(request, linked.Token);
            string text = await response.Content.ReadAsStringAsync(linked.Token);
            string contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
            return ((int)response.StatusCode, text, contentType);
        }
        catch (HttpRequestException exception)
        {
            throw new WorkerException("The session's worker does not answer: " + exception.Message, inner: exception);
        }
    }

    private async Task<JsonNode?> SendAsync(string method, JsonObject parameters, TimeSpan timeout,
                                            CancellationToken cancellationToken)
    {
        long id = Interlocked.Increment(ref _nextId);
        JsonObject message = new()
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["method"] = method,
            ["params"] = parameters
        };
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(timeout);
        using HttpRequestMessage request = CreateRequest(message.ToJsonString(SerializerOptions));
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, linked.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new WorkerException("The session's worker did not answer within " + (int)timeout.TotalSeconds + " s.",
                                      StatusCodes.Status504GatewayTimeout);
        }
        catch (HttpRequestException exception)
        {
            throw new WorkerException("The session's worker does not answer: " + exception.Message, inner: exception);
        }
        using (response)
        {
            string text = await response.Content.ReadAsStringAsync(linked.Token);
            if (!response.IsSuccessStatusCode)
                throw new WorkerException("The session's worker refused the call (" + (int)response.StatusCode + "): " + text);
            JsonNode? document;
            try
            {
                document = JsonNode.Parse(text);
            }
            catch (JsonException exception)
            {
                throw new WorkerException("The session's worker answered something that is not JSON.", inner: exception);
            }
            JsonNode? error = document?["error"];
            if (error != null)
                throw new WorkerException("The session's worker refused " + method + ": " + (error["message"]?.ToString() ?? error.ToJsonString()));
            return document?["result"];
        }
    }

    private HttpRequestMessage CreateRequest(string body)
    {
        HttpRequestMessage request = new(HttpMethod.Post, Endpoint)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    internal static ToolResult ParseToolResult(JsonNode? result)
    {
        bool isError = result?["isError"]?.GetValue<bool>() ?? false;
        StringBuilder text = new();
        List<ToolImage> images = new();
        if (result?["content"] is JsonArray content)
        {
            foreach (JsonNode? item in content)
            {
                string? type = item?["type"]?.GetValue<string>();
                if (type == "text")
                {
                    if (text.Length > 0) text.Append('\n');
                    text.Append(item?["text"]?.GetValue<string>());
                }
                else if (type == "image")
                {
                    images.Add(new ToolImage(item?["mimeType"]?.GetValue<string>() ?? "image/png",
                                             item?["data"]?.GetValue<string>() ?? ""));
                }
            }
        }
        string value = text.ToString();
        JsonNode? json = null;
        string trimmed = value.TrimStart();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            try
            {
                json = JsonNode.Parse(value);
            }
            catch (JsonException)
            {
                json = null;
            }
        }
        return new ToolResult { IsError = isError, Text = value, Json = json, Images = images };
    }
}
