using System.Text.Json;

namespace CvAgent.Api.Contracts;

public sealed record CreateResponseRequest(
    string? Model,
    JsonElement Input,
    string? PreviousResponseId,
    bool? Stream);

public sealed record ResponseObject(
    string Id,
    long CreatedAt,
    string Status,
    string Model,
    IReadOnlyList<OutputMessage> Output,
    ResponseUsage? Usage)
{
    public string Object => "response";
}

public sealed record OutputMessage(string Id, string Status, IReadOnlyList<OutputText> Content)
{
    public string Type => "message";
    public string Role => "assistant";
}

public sealed record OutputText(string Text)
{
    public string Type => "output_text";
    public IReadOnlyList<object> Annotations { get; } = [];
}

public sealed record ResponseUsage(long InputTokens, long OutputTokens, long TotalTokens);

public sealed record ErrorResponse(ErrorDetail Error);

public sealed record ErrorDetail(string Message, string Type, string? Param = null, string? Code = null);