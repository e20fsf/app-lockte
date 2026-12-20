using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

// ส่งรูปชิ้นงานของใบตรวจ QA ออกจาก ผลผลิตและORDER.accdb เดิม. อ่านนิยามรายงานที่กู้ไว้ (reports_decompiled/*.txt, UTF-16) หากรอบ OLE ของรูปชิ้นงาน
// (UnboundObjectFrame/BoundObjectFrame กว้าง ≥ 1000 twip ไม่อยู่บนสุด — กติกาเดียวกับ QaSheetReader ของ Lockte.Migration) แล้วให้ Word วาดเอกสารที่ฝังไว้เป็น PNG
// ใช้: QaSpecImages <โฟลเดอร์ reports_decompiled> <โฟลเดอร์ปลายทาง นอก repo>
// ปลายทาง: images/<sha256 8 ตัว>.png (หนึ่งไฟล์ต่อรูปที่ไม่ซ้ำ), mapping.csv (report,image — report = ชื่อสเปค), summary.txt (จำนวน + รายงานที่ดึงไม่ได้)
// รูปเป็นความลับทางเทคนิคของบริษัท: ห้าม commit (repo เป็น public)
if (args.Length != 2)
{
    Console.Error.WriteLine("ใช้: QaSpecImages <โฟลเดอร์ reports_decompiled> <โฟลเดอร์ปลายทาง>");
    return 2;
}
Console.OutputEncoding = Encoding.UTF8;
var (reportsFolder, outputFolder) = (args[0], args[1]);
Directory.CreateDirectory(Path.Combine(outputFolder, "images"));

// the frames are about 6 × 8.5 cm; 1600 px across the Word page keeps the lines sharp in print and the PNG well under the 2 MB a spec accepts
using var word = new WordRenderer(1600);
var rows = new List<string> { "report,image" };
var missing = new List<string>();
var unique = new HashSet<string>();
int withFrame = 0, exported = 0;
foreach (var file in Directory.EnumerateFiles(reportsFolder, "*.txt").Order(StringComparer.Ordinal))
{
    var name = Path.GetFileNameWithoutExtension(file);
    var frame = ReadFrames(File.ReadAllLines(file, Encoding.Unicode)).Where(f => f.Width >= 1000 && f.Top > 0).OrderByDescending(f => (long)f.Width * f.Height).FirstOrDefault();
    if (frame is null) continue;
    withFrame++;
    var png = frame.Blob.Length == 0 ? null : word.Render(frame.Blob);
    if (png is null)
    {
        missing.Add($"ดึงรูปไม่ได้: {name} ({frame.Class ?? "ไม่ทราบชนิด"}, ข้อมูล {frame.Blob.Length:N0} ไบต์)");
        rows.Add($"{Csv(name)},");
        continue;
    }
    png = Shrink(png, 2_000_000);
    var hash = Convert.ToHexString(SHA256.HashData(png))[..8].ToLowerInvariant();
    if (unique.Add(hash)) File.WriteAllBytes(Path.Combine(outputFolder, "images", hash + ".png"), png);
    exported++;
    rows.Add($"{Csv(name)},{hash}.png");
    Console.WriteLine($"{exported,3} {name} → {hash}.png ({png.Length / 1024:N0} KB)");
}

File.WriteAllLines(Path.Combine(outputFolder, "mapping.csv"), rows, new UTF8Encoding(true));
var summary = new List<string> { $"รายงานที่มีรอบรูปชิ้นงาน {withFrame} · ดึงรูปได้ {exported} · ดึงไม่ได้ {missing.Count} · รูปที่ไม่ซ้ำ {unique.Count}" };
summary.AddRange(missing);
File.WriteAllLines(Path.Combine(outputFolder, "summary.txt"), summary, new UTF8Encoding(true));
summary.ForEach(Console.WriteLine);
return missing.Count == 0 ? 0 : 1;

static string Csv(string text) => text.Contains(',') || text.Contains('"') ? "\"" + text.Replace("\"", "\"\"") + "\"" : text;

/// <summary>Scales a PNG down (by 3/4 each round) until it is at most <paramref name="limit"/> bytes.</summary>
static byte[] Shrink(byte[] png, int limit)
{
    while (png.Length > limit)
    {
        using var source = new Bitmap(new MemoryStream(png));
        using var smaller = new Bitmap(source.Width * 3 / 4, source.Height * 3 / 4, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(smaller))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, 0, 0, smaller.Width, smaller.Height);
        }
        using var output = new MemoryStream();
        smaller.Save(output, ImageFormat.Png);
        png = output.ToArray();
    }
    return png;
}

/// <summary>
/// The object frames of a report definition with their place and OLE data. A frame's own properties run from its <c>Begin …ObjectFrame</c> to the next control's <c>Begin</c>;
/// the frames of the defaults block (no Top) come out with Top 0.
/// </summary>
static List<OleFrame> ReadFrames(string[] lines)
{
    var frames = new List<OleFrame>();
    for (var i = 0; i < lines.Length; i++)
    {
        var start = lines[i].Trim();
        if (start is not ("Begin UnboundObjectFrame" or "Begin BoundObjectFrame")) continue;
        int? width = null, height = null, top = null;
        string? cls = null;
        var blob = new List<byte>();
        for (i++; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith("Begin ", StringComparison.Ordinal) && !line.Contains('=')) { i--; break; }
            if (line.StartsWith("OleData", StringComparison.Ordinal) && line.EndsWith("Begin", StringComparison.Ordinal))
            {
                for (i++; i < lines.Length && lines[i].Trim() != "End"; i++)
                {
                    var hex = lines[i].Trim().TrimEnd(',', ' ');
                    if (hex.StartsWith("0x", StringComparison.Ordinal)) blob.AddRange(Convert.FromHexString(hex[2..]));
                }
                continue;
            }
            width ??= Number(line, "Width");
            height ??= Number(line, "Height");
            top ??= Number(line, "Top");
            if (cls is null && line.StartsWith("Class =", StringComparison.Ordinal)) cls = line[7..].Trim().Trim('"');
        }
        frames.Add(new OleFrame(width ?? 0, height ?? 0, top ?? 0, cls, blob.ToArray()));
    }
    return frames;

    static int? Number(string line, string property)
        => line.StartsWith(property, StringComparison.Ordinal) && line[property.Length..].TrimStart() is ['=', .. var rest]
            && int.TryParse(rest.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
}

internal sealed record OleFrame(int Width, int Height, int Top, string? Class, byte[] Blob);
