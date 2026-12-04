using Agenda.Application.Common.Mapping;
using Agenda.Application.Ports;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;

namespace Agenda.Application.Tests.Infrastructure;

/// <summary>A clock the test moves by hand, so time based rules are deterministic.</summary>
public sealed class FakeClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;

    public static FakeClock At(int year, int month, int day) =>
        new(new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero));

    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}

/// <summary>A principal fixed to one owner id.</summary>
public sealed class FakeCurrentUser(Guid id) : ICurrentUser
{
    public Guid Id { get; } = id;

    public string Email => "owner@agenda.dev";

    public bool IsAuthenticated => Id != Guid.Empty;
}

/// <summary>
/// Builds the real AutoMapper configuration the application registers, so the
/// handler tests assert on the mapping that production uses.
/// </summary>
public static class TestMapper
{
    public static IMapper Create(IClock clock)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton(clock);
        services.AddTransient<ContactAgeResolver>();
        services.AddAutoMapper(configuration =>
            configuration.AddMaps(typeof(ContactMappingProfile).Assembly));

        return services.BuildServiceProvider().GetRequiredService<IMapper>();
    }
}
