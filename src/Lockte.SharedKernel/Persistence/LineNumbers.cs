using Microsoft.EntityFrameworkCore;

namespace Lockte.SharedKernel.Persistence;

/// <summary>
/// เลื่อนบรรทัดขึ้นลง (แก้ไข 12/12/2569): lines whose ลำดับ is unique per document trade numbers when a line is moved. A save
/// row by row trips the unique index (EF refuses the cycle outright). PostgreSQL checks a unique index row by row even inside one
/// UPDATE, so the numbers are written twice: first as their negatives (no line uses one), then as themselves. Run it after the
/// save, inside the same transaction.
/// The new numbers are not in the history (the rest of the edit is).
/// </summary>
public static class LineNumbers
{
    /// <summary>Sets <paramref name="column"/> of each <typeparamref name="TLine"/> row (by Id) to its number, in one statement.</summary>
    public static async Task SetAsync<TLine>(DbContext db, string column, IReadOnlyDictionary<int, int> numberOfId) where TLine : class
    {
        if (numberOfId.Count == 0) return;
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Set line numbers inside the transaction of the save.");
        var entity = db.Model.FindEntityType(typeof(TLine)) ?? throw new InvalidOperationException($"{typeof(TLine).Name} is not in this context.");
        var table = entity.GetSchema() is { } schema ? $"\"{schema}\".\"{entity.GetTableName()}\"" : $"\"{entity.GetTableName()}\"";
        var columnName = entity.FindProperty(column)?.GetColumnName() ?? throw new ArgumentException($"No property {column}.", nameof(column));
        var cases = string.Join(" ", numberOfId.Select(p => $"WHEN {p.Key} THEN {p.Value}"));
        var ids = string.Join(",", numberOfId.Keys);
        await db.Database.ExecuteSqlRawAsync($"UPDATE {table} SET \"{columnName}\" = -(CASE \"Id\" {cases} END) WHERE \"Id\" IN ({ids})");
        await db.Database.ExecuteSqlRawAsync($"UPDATE {table} SET \"{columnName}\" = -\"{columnName}\" WHERE \"Id\" IN ({ids})");
    }
}
