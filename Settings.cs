namespace Semestrovka_1;

public class Settings
{
    public Server Server { get; set; } = new();
    public Dictionary<string, string> Pages { get; set; } = new();
    public DatabaseSettings Database { get; set; } = new();
}

public class Server
{
    public string Port { get; set; } = "8888";
    public string Host { get; set; } = "127.0.0.1";
    public string Path { get; set; } = "connection";
}

public class DatabaseSettings
{
    public string Host { get; set; } = "localhost";
    public string Port { get; set; } = "5432";
    public string Name { get; set; } = "uno_wiki";
    public string Username { get; set; } = "postgres";
    public string Password { get; set; } = "";
}