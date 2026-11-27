using System.Diagnostics;
using CvAgent.Api.Agent;
using CvAgent.Api.Contracts;
using Microsoft.Extensions.Options;

namespace CvAgent.Api.Endpoints;

public static class ResponsesEndpoints
{
    public static IEndpointRouteBuilder MapResponsesEndpoints(this IEndpointRouteBuilder app)
    {
        // Dos rutas: funciona si se registra la URL base con o sin /v1.
        foreach (var route in new[] { "/", "/v1", "/responses", "/v1/responses" })
            app.MapPost(route, HandleAsync).AddEndpointFilter<ApiKeyFilter>();

        return app;
    }

    private static async Task<IResult> HandleAsync(
        CreateResponseRequest request,
        ICvAgent agent,
        IOptions<AnthropicOptions> options,
        ILoggerFactory loggerFactory,
        HttpContext http,
        CancellationToken ct)
    {
        var logger = loggerFactory.CreateLogger("Responses");

        if (!InputParser.TryParse(request.Input, out var turns, out var error))
            return Error(400, error!, "invalid_request", "input");

        if (request.PreviousResponseId is not null)
            logger.LogWarning("previous_response_id recibido, aún no soportado: {Id}", request.PreviousResponseId);

        var started = Stopwatch.GetTimestamp();
        AgentReply reply;
        try
        {
            reply = await agent.ReplyAsync(turns, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Fallo al llamar al modelo");
            return Error(500, "El agente no pudo generar una respuesta. Intenta de nuevo.", "model_error");
        }

        logger.LogInformation(
            "Respuesta en {Ms:F0} ms | tokens in={In} out={Out} | turnos={Turns} | stream={Stream}",
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            reply.InputTokens, reply.OutputTokens, turns.Count, request.Stream == true);

        var response = new ResponseObject(
            Id: $"resp_{Guid.NewGuid():N}",
            CreatedAt: DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Status: "completed",
            Model: options.Value.Model,
            Output: [new OutputMessage($"msg_{Guid.NewGuid():N}", "completed", [new OutputText(reply.Text)])],
            Usage: new ResponseUsage(reply.InputTokens, reply.OutputTokens, reply.InputTokens + reply.OutputTokens));

        if (request.Stream == true)
        {
            await SseWriter.WriteAsync(http, response, ct);
            return Results.Empty;
        }

        return Results.Ok(response);
    }

    private static IResult Error(int status, string message, string type, string? param = null) =>
        Results.Json(new ErrorResponse(new ErrorDetail(message, type, param)), statusCode: status);
}