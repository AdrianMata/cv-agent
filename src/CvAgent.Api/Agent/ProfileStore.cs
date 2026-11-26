namespace CvAgent.Api.Agent;

public sealed class ProfileStore
{
    public string Content { get; }

    public ProfileStore()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "profile.md");
        if (!File.Exists(path))
            throw new FileNotFoundException($"No se encontró el perfil en {path}", path);
        Content = File.ReadAllText(path);
        if (string.IsNullOrWhiteSpace(Content))
            throw new InvalidOperationException("El archivo de perfil está vacío");
    }
}