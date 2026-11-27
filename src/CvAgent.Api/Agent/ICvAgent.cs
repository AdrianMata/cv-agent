namespace CvAgent.Api.Agent;

public interface ICvAgent
{
    Task<AgentReply> ReplyAsync(IReadOnlyList<ChatTurn> conversation, CancellationToken cancellationToken);
}