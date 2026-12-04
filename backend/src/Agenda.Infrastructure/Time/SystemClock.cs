using Agenda.Application.Ports;

namespace Agenda.Infrastructure.Time;

/// <summary>Production adapter for <see cref="IClock"/>.</summary>
internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
