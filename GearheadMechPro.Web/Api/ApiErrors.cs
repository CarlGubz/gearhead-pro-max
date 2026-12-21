// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;

namespace GearheadMechPro.Web.Api;

/// <summary>Turns the exceptions of the API into JSON answers with the right status.</summary>
public static class ApiErrors
{
    public static IApplicationBuilder UseGearheadApiErrors(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (Exception exception) when (!context.Response.HasStarted && IsKnown(exception, out int status))
            {
                ILogger logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GearheadMechPro.Web.Api");
                if (status >= 500) logger.LogError(exception, "{Method} {Path} failed.", context.Request.Method, context.Request.Path);
                else logger.LogInformation("{Method} {Path}: {Message}", context.Request.Method, context.Request.Path, exception.Message);
                context.Response.Clear();
                context.Response.StatusCode = status;
                await context.Response.WriteAsJsonAsync(new { error = exception.Message });
            }
        });
    }

    private static bool IsKnown(Exception exception, out int status)
    {
        status = exception switch
        {
            WorkerException worker => worker.StatusCode,
            WorkspacePathException => StatusCodes.Status400BadRequest,
            FileNotFoundException or DirectoryNotFoundException => StatusCodes.Status404NotFound,
            UnauthorizedAccessException => StatusCodes.Status403Forbidden,
            BadHttpRequestException bad => bad.StatusCode,
            ArgumentException or FormatException or System.Text.Json.JsonException => StatusCodes.Status400BadRequest,
            IOException => StatusCodes.Status409Conflict,
            OperationCanceledException => 499,
            _ => 0
        };
        return status != 0;
    }
}
