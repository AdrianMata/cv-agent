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

    public async Task<string> AskAsync(string question, CancellationToken cancellationToken)
    {
        MessageCreateParams parameters = new()
        {
            Model = _model,
            MaxTokens = 1024,
            System = _systemPrompt,
            Messages = [new UserMessageParam { Content = question}]
        };

        var message = await client.Messages.Create(parameters, cancellationToken);
        var answer = new StringBuilder();
        foreach (var block in message.Content) {
            if (block.TryPickText(out var textBlock))
                answer.Append(textBlock.Text);
        }
        return answer.ToString();
    }
}