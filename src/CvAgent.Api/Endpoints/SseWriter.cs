using System.Text.Json;
using CvAgent.Api.Contracts;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace CvAgent.Api.Endpoints;

// Emite una respuesta ya generada como la secuencia de eventos SSE de Open Responses.
// El texto va en un solo delta: compatible con clientes que piden stream,
// sin streaming token a token (eso queda como siguiente iteración).
public static class SseWriter
{
    public static async Task WriteAsync(HttpContext http, ResponseObject done, CancellationToken ct)
    {
        var json = http.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        http.Response.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-cache";

        var message = done.Output[0];
        var part = message.Content[0];
        var started = done with { Status = "in_progress", Output = [], Usage = null };
        var seq = 0;

        async Task Send(string type, object payload)
        {
            await http.Response.WriteAsync($"event: {type}\ndata: {JsonSerializer.Serialize(payload, json)}\n\n", ct);
            await http.Response.Body.FlushAsync(ct);
        }

        await Send("response.created", new { Type = "response.created", SequenceNumber = seq++, Response = started });
        await Send("response.in_progress", new { Type = "response.in_progress", SequenceNumber = seq++, Response = started });
        await Send("response.output_item.added", new { Type = "response.output_item.added", SequenceNumber = seq++, OutputIndex = 0, Item = message with { Status = "in_progress", Content = [] } });
        await Send("response.content_part.added", new { Type = "response.content_part.added", SequenceNumber = seq++, ItemId = message.Id, OutputIndex = 0, ContentIndex = 0, Part = new OutputText("") });
        await Send("response.output_text.delta", new { Type = "response.output_text.delta", SequenceNumber = seq++, ItemId = message.Id, OutputIndex = 0, ContentIndex = 0, Delta = part.Text });
        await Send("response.output_text.done", new { Type = "response.output_text.done", SequenceNumber = seq++, ItemId = message.Id, OutputIndex = 0, ContentIndex = 0, Text = part.Text });
        await Send("response.content_part.done", new { Type = "response.content_part.done", SequenceNumber = seq++, ItemId = message.Id, OutputIndex = 0, ContentIndex = 0, Part = part });
        await Send("response.output_item.done", new { Type = "response.output_item.done", SequenceNumber = seq++, OutputIndex = 0, Item = message });
        await Send("response.completed", new { Type = "response.completed", SequenceNumber = seq++, Response = done });
    }
}