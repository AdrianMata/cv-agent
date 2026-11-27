using System.ComponentModel.DataAnnotations;

namespace CvAgent.Api.Agent;

public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    [Required, MinLength(32)]
    public string ApiKey { get; init; } = string.Empty;
}