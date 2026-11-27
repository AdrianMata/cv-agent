using System.Text.Json;
using CvAgent.Api.Agent;

namespace CvAgent.Api.Contracts;

public static class InputParser
{
    private const int MaxTurns = 20;
    private const int MaxChars = 20_000;

    public static bool TryParse(JsonElement input, out List<ChatTurn> turns, out string? error)
    {
        turns = [];
        error = null;

        switch (input.ValueKind)
        {
            case JsonValueKind.String:
                Add(turns, ChatRole.User, input.GetString());
                break;

            case JsonValueKind.Array:
                foreach (var item in input.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("role", out var roleEl))
                        continue;

                    // Los mensajes system/developer se ignoran a propósito:
                    // quien llama no puede reemplazar las instrucciones del agente.
                    ChatRole? role = roleEl.GetString() switch
                    {
                        "user" => ChatRole.User,
                        "assistant" => ChatRole.Assistant,
                        _ => null
                    };

                    if (role is not null && item.TryGetProperty("content", out var content))
                        Add(turns, role.Value, ReadContent(content));
                }
                break;

            default:
                error = "El campo 'input' es obligatorio: un texto o una lista de mensajes.";
                return false;
        }

        // Claude exige que la conversación empiece con el usuario.
        while (turns.Count > 0 && turns[0].Role == ChatRole.Assistant)
            turns.RemoveAt(0);

        // Límite de costo: solo los últimos turnos.
        if (turns.Count > MaxTurns)
            turns = turns[^MaxTurns..];

        if (turns.Count == 0 || turns[^1].Role != ChatRole.User)
        {
            error = "El 'input' debe terminar con un mensaje del usuario.";
            return false;
        }

        if (turns.Sum(t => t.Text.Length) > MaxChars)
        {
            error = $"La conversación excede {MaxChars} caracteres.";
            return false;
        }

        return true;
    }

    private static string ReadContent(JsonElement content) => content.ValueKind switch
    {
        JsonValueKind.String => content.GetString() ?? "",
        JsonValueKind.Array => string.Join("\n", content.EnumerateArray()
            .Where(p => p.ValueKind == JsonValueKind.Object && p.TryGetProperty("text", out _))
            .Select(p => p.GetProperty("text").GetString())),
        _ => ""
    };

    // Une turnos consecutivos del mismo rol, porque Claude exige que se alternen.
    private static void Add(List<ChatTurn> turns, ChatRole role, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        if (turns.Count > 0 && turns[^1].Role == role)
            turns[^1] = turns[^1] with { Text = turns[^1].Text + "\n\n" + text };
        else
            turns.Add(new ChatTurn(role, text));
    }
}