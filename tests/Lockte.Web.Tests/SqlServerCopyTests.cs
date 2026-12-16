using Lockte.Migration;
using static Lockte.Migration.SqlServerCopy;

namespace Lockte.Web.Tests;

/// <summary>The move from SQL Server to PostgreSQL (copy-sqlserver): what it copies, how values are converted and compared.</summary>
public class SqlServerCopyTests
{
    private const string From = "Server=x;Database=Lockte;User Id=u;Password=p";
    private const string To = "Host=y;Database=lockte;Username=u";

    [Fact]
    public void The_command_line_needs_both_databases_and_the_target_named_again()
    {
        Assert.Contains("--confirm", Parse(["--from", From, "--to", To, "--out", "o"]).Error);
        Assert.Contains("ไม่ตรงกับฐานข้อมูลปลายทาง", Parse(["--from", From, "--to", To, "--confirm", "Lockte", "--out", "o"]).Error); // case matters
        var ok = Parse(["--from", From, "--to", To, "--confirm", "lockte", "--out", "o", "--verify-only"]).Options!;
        Assert.Equal((true, false), (ok.VerifyOnly, ok.MarkGoLive));
    }

    private static Table Target(string name, params Column[] columns) => new("hr", name, columns, ["Id"]);

    private static Column Col(string name, bool nullable = false, bool hasDefault = false) => new(name, "int4", nullable, hasDefault, false);

    [Fact]
    public void Columns_match_by_name_and_the_old_rowversion_is_left_behind()
    {
        var source = new Dictionary<(string, string), Dictionary<string, string>>
        {
            [("HR", "employees")] = new(StringComparer.OrdinalIgnoreCase) { ["id"] = "int", ["Name"] = "nvarchar", ["RowVersion"] = "timestamp" },
        };
        var (plan, problems, notes) = Match([Target("Employees", Col("Id"), Col("Name"), Col("Note", nullable: true))], source);

        Assert.Empty(problems);
        Assert.Equal(["Id", "Name"], plan.Single().Columns.Select(c => c.Name));
        Assert.Contains(notes, n => n.Contains("Note"));
    }

    [Fact]
    public void Anything_that_would_lose_data_stops_the_copy()
    {
        var source = new Dictionary<(string, string), Dictionary<string, string>>
        {
            [("hr", "Employees")] = new(StringComparer.OrdinalIgnoreCase) { ["Id"] = "int", ["Extra"] = "int" },
            [("hr", "Gone")] = new(StringComparer.OrdinalIgnoreCase) { ["Id"] = "int" },
        };
        var (_, problems, _) = Match([Target("Employees", Col("Id"), Col("Required")), Target("Missing", Col("Id"))], source);

        Assert.Contains(problems, p => p.Contains("Required") && p.Contains("ห้ามว่าง"));
        Assert.Contains(problems, p => p.Contains("Extra") && p.Contains("ข้อมูลจะหาย"));
        Assert.Contains(problems, p => p.StartsWith("hr.Missing"));
        Assert.Contains(problems, p => p.StartsWith("hr.Gone"));
    }

    [Fact]
    public void Values_are_written_as_PostgreSQL_takes_them()
    {
        var bangkok = new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.FromHours(7));
        Assert.Equal(TimeSpan.Zero, ((DateTimeOffset)ToPostgres(bangkok, "timestamptz", "")).Offset);
        Assert.Equal(DateTimeKind.Unspecified, ((DateTime)ToPostgres(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local), "timestamp", "")).Kind);
        Assert.Equal(new DateOnly(2026, 1, 2), ToPostgres(new DateTime(2026, 1, 2), "date", ""));
        Assert.Equal((short)7, ToPostgres((byte)7, "int2", ""));
        Assert.Throws<InvalidDataException>(() => ToPostgres("a\0b", "citext", "hr.Employees.Name"));
    }

    [Fact]
    public void Compared_values_ignore_spelling_but_not_meaning()
    {
        Assert.Equal(Canonical(1.50m), Canonical(1.5m));
        Assert.NotEqual(Canonical(1.5m), Canonical(1.51m));
        // PostgreSQL keeps microseconds; SQL Server kept 100 ns ticks
        Assert.Equal(Canonical(new DateTime(638_000_000_000_000_001)), Canonical(new DateTime(638_000_000_000_000_000)));
        var utc = new DateTimeOffset(2026, 12, 15, 2, 30, 0, TimeSpan.Zero);
        Assert.Equal(Canonical(utc), Canonical(utc.ToOffset(TimeSpan.FromHours(7))));
    }
}
