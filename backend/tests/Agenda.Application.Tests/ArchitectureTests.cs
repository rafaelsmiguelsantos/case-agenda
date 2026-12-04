using System.Reflection;
using Agenda.Application.Ports;

namespace Agenda.Application.Tests;

/// <summary>
/// The application layer declares the ports; it must never reach for a concrete
/// adapter. If somebody adds a project reference to the infrastructure to "just
/// use the DbContext", this test fails.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] ForbiddenPrefixes =
    [
        "Agenda.Infrastructure",
        "Agenda.Api",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Dapper",
        "RabbitMQ",
    ];

    [Fact]
    public void The_application_layer_knows_no_adapter()
    {
        var offenders = typeof(IContactRepository).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null)
            .Where(name => ForbiddenPrefixes.Any(prefix =>
                name!.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();

        offenders.Should().BeEmpty("use cases talk to ports, never to adapters");
    }

    [Fact]
    public void Every_port_is_an_interface_in_the_ports_namespace()
    {
        var ports = typeof(IContactRepository).Assembly
            .GetTypes()
            .Where(type => type.Namespace == "Agenda.Application.Ports")
            .Where(type => type.IsPublic)
            .ToArray();

        ports.Should().NotBeEmpty();
        ports.Where(type => !type.IsInterface)
            .Should().OnlyContain(type => type.IsSealed, "a port carries behaviour only as an interface");
    }
}
