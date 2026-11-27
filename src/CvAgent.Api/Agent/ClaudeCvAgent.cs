using System.Text;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace CvAgent.Api.Agent;

public sealed class ClaudeCvAgent(
    AnthropicClient client, 
    IOptions<AnthropicOptions> options,
    ProfileStore profile) : ICvAgent
{
    private readonly string _model = options.Value.Model;
    private readonly string _systemPrompt = SystemPrompt.Build(profile.Content);

    public async Task<AgentReply> ReplyAsync(IReadOnlyList<ChatTurn> conversation, CancellationToken cancellationToken)
    {
        MessageCreateParams parameters = new()
        {
            Model = _model,
            MaxTokens = 1024,
            System = _systemPrompt,
            Messages = conversation.Select(ToMessage).ToList(),
        };

        var message = await client.Messages.Create(parameters, cancellationToken);

        var text = new StringBuilder();
        foreach (var block in message.Content)
        {
            if (block.TryPickText(out var textBlock))
                text.Append(textBlock.Text);
        }

        return new AgentReply(text.ToString(), message.Usage.InputTokens, message.Usage.OutputTokens);
    }

    private static MessageParam ToMessage(ChatTurn turn) => turn.Role switch
    {
        ChatRole.User => new UserMessageParam { Content = turn.Text },
        _ => new AssistantMessageParam { Content = turn.Text },
    };
}