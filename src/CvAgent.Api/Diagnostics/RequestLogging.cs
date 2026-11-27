namespace CvAgent.Api.Diagnostics;

public static class RequestLogging
{
    private static readonly HashSet<string> Secret =
        new(StringComparer.OrdinalIgnoreCase) { "Authorization", "x-api-key", "Cookie" };

    // Registra cada petición a /responses para descubrir el contrato real de la plataforma.
    public static IApplicationBuilder UseResponsesRequestLogging(this IApplicationBuilder app) =>
        app.Use(async (http, next) =>
        {
            if (http.Request.Path.Value?.EndsWith("/responses", StringComparison.OrdinalIgnoreCase) != true)
            {
                await next();
                return;
            }

            var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("RequestLog");

            http.Request.EnableBuffering();
            using var reader = new StreamReader(http.Request.Body, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            http.Request.Body.Position = 0;

            var headers = string.Join("; ", http.Request.Headers.Select(h =>
                $"{h.Key}={(Secret.Contains(h.Key) ? Mask(h.Value.ToString()) : h.Value.ToString())}"));

            logger.LogInformation("REQ {Method} {Path} | {Headers} | {Body}",
                http.Request.Method, http.Request.Path, headers,
                body.Length > 4000 ? body[..4000] + "..." : body);

            await next();

            logger.LogInformation("RES {Status} {Path}", http.Response.StatusCode, http.Request.Path);
        });

    // Muestra solo el inicio (por ejemplo "Bearer abc") para saber el esquema, nunca la key completa.
    private static string Mask(string value) => value.Length <= 10 ? "***" : value[..10] + "***";
}