namespace Agenda.Infrastructure.Messaging;

/// <summary>Bound from the <c>RabbitMq</c> configuration section.</summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    /// <summary>
    /// When false the application runs with a no-op publisher. The case study
    /// must work without a broker, so messaging is opt-in.
    /// </summary>
    public bool Enabled { get; set; }

    public string HostName { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    /// <summary>Topic exchange the contact events are published to.</summary>
    public string Exchange { get; set; } = "agenda.events";
}
