using CvAgent.Api.Agent;
using CvAgent.Api.Contracts;

namespace CvAgent.Api.Endpoints;

public static class AskEndpoint
{
    public static IEndpointRouteBuilder MapAskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/ask", async (AskRequest request, ICvAgent agent, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return Results.BadRequest("La pregunta es obligatoria.");

            var answer = await agent.AskAsync(request.Question, ct);
            return Results.Ok(new AskResponse(answer));
        });

        return app;
    }
}