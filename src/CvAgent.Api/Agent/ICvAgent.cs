namespace CvAgent.Api.Agent;

public interface ICvAgent
{
    Task<string> AskAsync(string question, CancellationToken cancellationToken);
}