using System.Text;
using Lockte.Prod;

namespace Lockte.Migration;

/// <summary>
/// รูปชิ้นงานของสเปคตรวจ QA: loads the folder <c>tools/qa-spec-images</c> wrote (<c>mapping.csv</c> = report,image and <c>images/*.png</c>) onto the specs of the same name. Changes nothing else, so it
/// runs on a database where the QA already edits the specs: a spec that has a picture keeps it unless asked to replace. The report lists by name what got no picture — names only, no pictures.
/// </summary>
public sealed class QaSpecImageMigration(QaSpecImport import)
{
    private const string Table = "รูปชิ้นงาน QA";
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public async Task<MigrationReport> RunAsync(string folder, string? outputFolder = null, bool replace = false)
    {
        var report = new MigrationReport();
        var mapping = Path.Combine(folder, "mapping.csv");
        if (!File.Exists(mapping)) throw new FileNotFoundException($"ไม่พบ {mapping} — ใช้โฟลเดอร์ที่ tools/qa-spec-images เขียนไว้", mapping);

        var rows = new List<QaSpecImageRow>();
        int listed = 0, notExtracted = 0, badFile = 0;
        foreach (var line in File.ReadAllLines(mapping, Encoding.UTF8).Skip(1).Where(l => l.Length > 0))
        {
            var fields = SplitCsv(line);
            if (fields.Count < 2) continue;
            listed++;
            var (name, image) = (fields[0], fields[1]);
            if (image.Length == 0) { notExtracted++; report.Add(Table, name, "NF-06", "ดึงรูปจากรายงานเดิมไม่ได้", "ไม่มีรูป ให้ QA เพิ่มในหน้าสเปค"); continue; }
            var path = Path.Combine(folder, "images", Path.GetFileName(image));
            var data = File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
            if (data is null || data.Length > QaSpecRegistry.MaxImageBytes || !data.AsSpan().StartsWith(PngSignature))
            {
                badFile++;
                report.Add(Table, name, "NF-06", data is null ? $"ไม่พบไฟล์ {image}" : $"ไฟล์ {image} ไม่ใช่ PNG หรือใหญ่เกิน {QaSpecRegistry.MaxImageBytes / 1024 / 1024} MB", MigrationReport.NotLoaded);
                continue;
            }
            rows.Add(new QaSpecImageRow(name, data, "image/png"));
        }

        var result = await import.AttachImagesAsync(rows, replace);
        foreach (var name in result.NoSpec) report.Add(Table, name, "NF-06", "ไม่พบสเปคชื่อนี้ (รายงานไม่ได้เป็นสเปค หรือ QA เปลี่ยนชื่อ)", MigrationReport.NotLoaded);
        foreach (var name in result.KeptExisting) report.Add(Table, name, "NF-06", "สเปคมีรูปอยู่แล้ว", "คงรูปเดิม");
        report.Tables.Add(new TableCount("รายงานที่มีรูปชิ้นงาน (OLE)", "prod.QaModelSpecs.ImageData", listed, result.KeptExisting.Count, notExtracted + badFile + result.NoSpec.Count,
            result.Attached.Count, await import.CountWithImageAsync(result.Attached)));
        report.Notes.Add($"รูปชิ้นงาน: รายงานที่มีรูป {listed} · ใส่รูปให้สเปค {result.Attached.Count} · ดึงรูปไม่ได้ {notExtracted} · ไฟล์มีปัญหา {badFile} · ไม่พบสเปค {result.NoSpec.Count} · มีรูปอยู่แล้ว (ไม่ทับ) {result.KeptExisting.Count}");
        if (outputFolder is not null) report.WriteTo(outputFolder);
        return report;
    }

    /// <summary>One CSV line: fields separated by commas, a field in quotes may hold commas and doubled quotes.</summary>
    internal static List<string> SplitCsv(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else field.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { fields.Add(field.ToString()); field.Clear(); }
            else field.Append(c);
        }
        fields.Add(field.ToString());
        return fields;
    }
}
