using Serilog.Events;

namespace TennisElo.Api.Hosting;

public static class RequestLogLevel
{
    /// <summary>Failures are errors. Successful health checks, sent every few seconds by the host, are left out of the logs.</summary>
    public static LogEventLevel Get(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        return context.Request.Path == "/health" ? LogEventLevel.Verbose : LogEventLevel.Information;
    }
}
