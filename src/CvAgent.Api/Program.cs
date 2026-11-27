using System.Text.Json;
using System.Text.Json.Serialization;
using Anthropic;
using CvAgent.Api.Agent;
using CvAgent.Api.Diagnostics;
using CvAgent.Api.Endpoints;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<AnthropicOptions>()
    .Bind(builder.Configuration.GetSection(AnthropicOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<AgentOptions>()
    .Bind(builder.Configuration.GetSection(AgentOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddSingleton<ProfileStore>();
builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<IOptions<AnthropicOptions>>().Value;
    return new AnthropicClient { ApiKey = options.ApiKey };
});
builder.Services.AddSingleton<ICvAgent, ClaudeCvAgent>();
builder.Services.AddHealthChecks();

var app = builder.Build();
_ = app.Services.GetRequiredService<ProfileStore>();

app.UseResponsesRequestLogging();
app.MapHealthChecks("/health");
app.MapResponsesEndpoints();

app.Run();