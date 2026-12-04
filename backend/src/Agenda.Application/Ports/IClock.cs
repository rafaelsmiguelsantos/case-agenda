namespace Agenda.Application.Ports;

/// <summary>
/// Port for "what time is it". Injected everywhere instead of touching
/// <see cref="DateTimeOffset.UtcNow"/> so time dependent rules (BR-07, BR-10)
/// are deterministic under test.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }

    DateOnly Today => DateOnly.FromDateTime(UtcNow.UtcDateTime);
}
