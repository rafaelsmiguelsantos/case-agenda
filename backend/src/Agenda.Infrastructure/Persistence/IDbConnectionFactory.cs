using System.Data.Common;

namespace Agenda.Infrastructure.Persistence;

/// <summary>
/// Hands out raw ADO.NET connections for the Dapper read side. Keeping it behind
/// an interface lets the integration tests share one in-memory SQLite connection.
/// </summary>
public interface IDbConnectionFactory
{
    Task<DbConnection> OpenAsync(CancellationToken cancellationToken = default);
}
