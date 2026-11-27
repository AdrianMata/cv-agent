using System.Security.Cryptography;
using System.Text;
using CvAgent.Api.Agent;
using CvAgent.Api.Contracts;
using Microsoft.Extensions.Options;

namespace CvAgent.Api.Endpoints;

public sealed class ApiKeyFilter(IOptions<AgentOptions> options) : IEndpointFilter
{
    private readonly byte[] _expected = Encoding.UTF8.GetBytes(options.Value.ApiKey);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var headers = context.HttpContext.Request.Headers;
        var auth = headers.Authorization.ToString();

        // Acepta "Authorization: Bearer <key>" o "x-api-key: <key>".
        var provided = auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? auth[7..].Trim()
            : headers["x-api-key"].ToString();

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), _expected))
        {
            return Results.Json(
                new ErrorResponse(new ErrorDetail("API key inválida o ausente.", "invalid_request", Code: "unauthorized")),
                statusCode: 401);
        }

        return await next(context);
    }
}