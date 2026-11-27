using CvAgent.Api.Agent;
using Anthropic;
using Microsoft.Extensions.Options;
using CvAgent.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddOptions<AnthropicOptions>()
    .Bind(builder.Configuration.GetSection(AnthropicOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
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
app.MapHealthChecks("/health");
app.MapAskEndpoints();
app.Run();