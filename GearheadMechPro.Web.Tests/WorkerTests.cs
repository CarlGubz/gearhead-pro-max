// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using System.Text.Json.Nodes;
using GearheadMechPro.Web.Workers;
using Xunit;

namespace GearheadMechPro.Web.Tests;

public class PythonLiteralTests
{
    [Theory]
    [InlineData("plain", "\"plain\"")]
    [InlineData("C:\\work\\a.step", "\"C:\\\\work\\\\a.step\"")]
    [InlineData("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [InlineData("two\nlines", "\"two\\nlines\"")]
    [InlineData("ümlaut", "\"ümlaut\"")]
    public void A_string_becomes_a_double_quoted_python_literal(string value, string expected)
    {
        Assert.Equal(expected, PythonLiteral.String(value));
    }

    [Fact]
    public void A_name_cannot_end_its_string()
    {
        // An item name built to break out of the literal stays inside it
        string literal = PythonLiteral.String("x\"); import os; os.remove(\"y");
        Assert.StartsWith("\"", literal);
        Assert.EndsWith("\"", literal);
        Assert.DoesNotContain("\");", literal.Replace("\\\"", ""));
    }

    [Fact]
    public void Line_separators_are_escaped()
    {
        Assert.Equal("\"a\\u2028b\\u2029c\"", PythonLiteral.String("a\u2028b\u2029c"));
    }

    [Fact]
    public void Lists_and_numbers_are_python_source()
    {
        Assert.Equal("[\"a\", \"b\"]", PythonLiteral.StringList(new[] { "a", "b" }));
        Assert.Equal("[1, 2.5, -0.001]", PythonLiteral.NumberList(new[] { 1, 2.5, -0.001 }));
        Assert.Equal("True", PythonLiteral.Bool(true));
        Assert.Throws<ArgumentException>(() => PythonLiteral.Number(double.NaN));
    }
}

public class WorkerSettingsWriterTests
{
    [Fact]
    public void The_host_decides_the_endpoint_the_solver_and_the_window()
    {
        JsonObject settings = new()
        {
            ["Automation"] = new JsonObject { ["$type"] = 10525, ["port"] = 1, ["accessToken"] = "shipped", ["isReadOnly"] = true },
            ["Colors"] = new JsonObject { ["$type"] = 1, ["x"] = "kept" }
        };
        WorkerSettingsWriter.Apply(settings, new WorkerSettingsWriter.WorkerSettings(18700, "token", false, 1000, @"C:\data\jane",
                                                                                      @"C:\app\Solver\ccx.exe", 8));
        Assert.Equal(18700, settings["Automation"]!["port"]!.GetValue<int>());
        Assert.Equal("token", settings["Automation"]!["accessToken"]!.GetValue<string>());
        Assert.False(settings["Automation"]!["isReadOnly"]!.GetValue<bool>());
        Assert.Equal(600, settings["Automation"]!["requestTimeout"]!.GetValue<int>());   // clamped to the server's maximum
        Assert.Equal(@"C:\app\Solver\ccx.exe", settings["Solver"]!["calculixExe"]!.GetValue<string>());
        Assert.Equal(10543, settings["Solver"]!["$type"]!.GetValue<int>());              // a section the template lacked
        Assert.Equal(8, settings["Solver"]!["numCPUs"]!.GetValue<int>());
        Assert.Equal("Normal", settings["General"]!["formWindowState"]!.GetValue<string>());
        Assert.Equal("kept", settings["Colors"]!["x"]!.GetValue<string>());
    }

    [Fact]
    public void The_users_settings_are_merged_value_by_value()
    {
        JsonObject template = new() { ["Graphics"] = new JsonObject { ["a"] = 1, ["b"] = 2 } };
        WorkerSettingsWriter.Merge(template, new JsonObject
        {
            ["Graphics"] = new JsonObject { ["b"] = 3 },
            ["Widgets"] = new JsonObject { ["c"] = 4 }
        });
        Assert.Equal(1, template["Graphics"]!["a"]!.GetValue<int>());
        Assert.Equal(3, template["Graphics"]!["b"]!.GetValue<int>());
        Assert.Equal(4, template["Widgets"]!["c"]!.GetValue<int>());
    }

    [Fact]
    public void A_missing_or_broken_template_is_an_empty_one()
    {
        Assert.Empty(WorkerSettingsWriter.LoadTemplate(null));
        Assert.Empty(WorkerSettingsWriter.LoadTemplate(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json")));
        string broken = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        File.WriteAllText(broken, "{ not json");
        try { Assert.Empty(WorkerSettingsWriter.LoadTemplate(broken)); }
        finally { File.Delete(broken); }
    }
}

public class ToolResultTests
{
    [Fact]
    public void Json_text_is_parsed_and_images_are_kept()
    {
        JsonNode result = JsonNode.Parse("""
            {"content": [{"type": "text", "text": "{\"fileName\": \"a.png\"}"},
                         {"type": "image", "mimeType": "image/png", "data": "AAAA"}], "isError": false}
            """)!;
        ToolResult parsed = McpWorkerClient.ParseToolResult(result);
        Assert.False(parsed.IsError);
        Assert.Equal("a.png", parsed.Json!["fileName"]!.GetValue<string>());
        Assert.Single(parsed.Images);
        Assert.Equal("AAAA", parsed.ToResponse()["images"]![0]!["data"]!.GetValue<string>());
    }

    [Fact]
    public void Plain_text_and_errors_stay_text()
    {
        JsonNode result = JsonNode.Parse("""{"content": [{"type": "text", "text": "Busy: a dialog is open"}], "isError": true}""")!;
        ToolResult parsed = McpWorkerClient.ParseToolResult(result);
        Assert.True(parsed.IsError);
        Assert.Null(parsed.Json);
        Assert.Equal("Busy: a dialog is open", parsed.ToResponse()["result"]!.GetValue<string>());
    }

    [Fact]
    public void Text_that_only_looks_like_json_stays_text()
    {
        JsonNode result = JsonNode.Parse("""{"content": [{"type": "text", "text": "{ not json"}]}""")!;
        Assert.Null(McpWorkerClient.ParseToolResult(result).Json);
    }
}
