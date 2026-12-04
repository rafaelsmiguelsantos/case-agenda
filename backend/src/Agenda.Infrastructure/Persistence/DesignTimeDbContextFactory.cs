using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agenda.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c>. Keeping it here means migrations can be
/// generated without booting the web host or reading its configuration.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AgendaDbContext>
{
    public AgendaDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AgendaDbContext>()
            .UseSqlite("Data Source=agenda-design.db")
            .Options;

        return new AgendaDbContext(options);
    }
}
