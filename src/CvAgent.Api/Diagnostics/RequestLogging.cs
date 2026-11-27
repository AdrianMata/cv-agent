using System.Diagnostics;

namespace CvAgent.Api.Diagnostics;

public static class RequestLogging
{
    // Solo metadatos: el contrato ya se descubrió y el body contiene preguntas de usuarios.
    public static IApplicationBuilder UseResponsesRequestLogging(this IApplicationBuilder app) =>
        app.Use(async (http, next) =>
        {
            if (http.Request.Path.StartsWithSegments("/health") || HttpMethods.IsGet(http.Request.Method))
            {
                await next();
                return;
            }

            var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RequestLog");
            var started = Stopwatch.GetTimestamp();

            await next();

            logger.LogInformation("{Method} {Path} -> {Status} en {Ms:F0} ms",
                http.Request.Method, http.Request.Path, http.Response.StatusCode,
                Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        });
}