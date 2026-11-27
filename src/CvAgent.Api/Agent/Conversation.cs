namespace CvAgent.Api.Agent;

public enum ChatRole { User, Assistant }

public sealed record ChatTurn(ChatRole Role, string Text);

public sealed record AgentReply(string Text, long InputTokens, long OutputTokens);