using System.ComponentModel.DataAnnotations;

namespace CvAgent.Api.Agent;

public sealed class AnthropicOptions
{
    public const string SectionName = "Anthropic";

    [Required]
    public string ApiKey { get; init; } = string.Empty;

    [Required]
    public string Model { get; init; } = string.Empty;
}