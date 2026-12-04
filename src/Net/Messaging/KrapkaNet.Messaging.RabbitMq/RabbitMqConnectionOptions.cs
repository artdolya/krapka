namespace KrapkaNet.Messaging.RabbitMq;

/// <summary>Settings used to connect RabbitMQ publishers and consumers to a virtual host.</summary>
public class RabbitMqConnectionOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
}
