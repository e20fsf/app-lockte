using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Lockte.SharedKernel.Persistence;

/// <summary>
/// PostgreSQL mappings that keep the behaviour the system had on SQL Server (SQL_Latin1_General_CP1_CI_AS):
/// <list type="bullet">
/// <item>text is <c>citext</c> — equality, unique indexes, LIKE / Contains / StartsWith ignore case as before;</item>
/// <item><see cref="DateTimeOffset"/> is <c>timestamptz</c>, which keeps UTC only: written as UTC, read back in the
/// server's local time (Asia/Bangkok), so screens and reports show the same times as before;</item>
/// <item><see cref="DateTime"/> is <c>timestamp without time zone</c> (a wall-clock value, as datetime2 was);</item>
/// <item>the concurrency token <see cref="IAudited.RowVersion"/> is the system column <c>xmin</c>, kept as bytes for the screens.</item>
/// </list>
/// </summary>
public static class PostgresConventions
{
    public const string CaseInsensitiveText = "citext";

    private static readonly ValueConverter<DateTimeOffset, DateTimeOffset> Utc =
        new(v => v.ToUniversalTime(), v => v.ToLocalTime());

    private static readonly ValueConverter<byte[], uint> Xmin =
        new(v => v.Length == 4 ? BitConverter.ToUInt32(v, 0) : 0u, v => BitConverter.GetBytes(v));

    private static readonly ValueComparer<byte[]> Bytes =
        new((a, b) => a == null ? b == null : b != null && a.SequenceEqual(b), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToArray());

    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension(CaseInsensitiveText);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            foreach (var property in entityType.GetProperties())
                Map(modelBuilder, entityType, property);
    }

    private static void Map(ModelBuilder modelBuilder, IMutableEntityType entityType, IMutableProperty property)
    {
        var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        if (type == typeof(string) && property.GetColumnType() is null && property.GetValueConverter() is null)
            property.SetColumnType(CaseInsensitiveText);
        else if (type == typeof(DateTimeOffset) && property.GetValueConverter() is null)
            property.SetValueConverter(Utc);
        else if (type == typeof(DateTime) && property.GetColumnType() is null)
            property.SetColumnType("timestamp without time zone");
    }

    /// <summary>Maps <see cref="IAudited.RowVersion"/> of an entity to <c>xmin</c> (no column is created for it).</summary>
    public static void MapRowVersion(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder entity)
        => entity.Property(nameof(IAudited.RowVersion))
            .HasColumnName("xmin").HasColumnType("xid")
            .HasConversion(Xmin, Bytes)
            .IsRowVersion();
}
