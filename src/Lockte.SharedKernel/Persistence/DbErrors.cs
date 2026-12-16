using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lockte.SharedKernel.Persistence;

/// <summary>The database errors the system answers to (PostgreSQL SQLSTATE codes).</summary>
public static class DbErrors
{
    /// <summary>23505: a unique index refused a duplicate (SQL Server 2601/2627).</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    /// <summary>23503: a foreign key refused the statement (SQL Server 547).</summary>
    public static bool IsForeignKeyViolation(this DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
}
