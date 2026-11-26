using CvAgent.Api.Agent;

var builder = WebApplication.CreateBuilder(args);
builder.Services
    .AddOptions<AnthropicOptions>()
    .Bind(builder.Configuration.GetSection(AnthropicOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<ProfileStore>();
builder.Services.AddHealthChecks();
var app = builder.Build();
_ = app.Services.GetRequiredService<ProfileStore>();
app.MapHealthChecks("/health");
app.Run();