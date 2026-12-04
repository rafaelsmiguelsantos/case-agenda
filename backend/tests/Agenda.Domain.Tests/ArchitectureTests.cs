using System.Reflection;
using Agenda.Domain.Contacts;

namespace Agenda.Domain.Tests;

/// <summary>
/// Guards the dependency rule of the hexagon: the core may not know about the
/// outside. A reviewer should not have to take the folder names on trust.
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly string[] ForbiddenPrefixes =
    [
        "Agenda.",                          // no other layer of this solution
        "Microsoft.EntityFrameworkCore",    // no ORM
        "Microsoft.AspNetCore",             // no web framework
        "Microsoft.Extensions",             // no hosting or DI container
        "Dapper",
        "RabbitMQ",
        "AutoMapper",
        "FluentValidation",
        "MediatR",
        "System.IdentityModel",
    ];

    [Fact]
    public void The_domain_depends_on_nothing_but_the_base_class_library()
    {
        var offenders = ReferencedAssemblyNames(typeof(Contact).Assembly)
            .Where(name => ForbiddenPrefixes.Any(prefix =>
                name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToArray();

        offenders.Should().BeEmpty(
            "the domain is the centre of the hexagon and must stay framework free");
    }

    private static IEnumerable<string> ReferencedAssemblyNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name)
            .Where(name => name is not null)
            .Select(name => name!);
}
