using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

// Shared with tools/qa-spec-images (linked there): renders a Word document embedded as OLE in an Access report to a trimmed PNG.

/// <summary>
/// The picture of an RPT-05/06 sheet is a Word document embedded as OLE; the metafile cached beside it lacks the large circle, the arrows and the P1…P6 texts that Word
/// draws from the document. With Word installed the document itself is opened (read only), its content taken as an EMF and trimmed to the drawing.
/// </summary>
internal sealed class WordRenderer(int width = 2400) : IDisposable
{
    private readonly Dictionary<string, byte[]?> cache = [];
    private dynamic? word;
    private bool unavailable;

    public byte[]? Render(byte[] blob)
    {
        var key = Convert.ToHexString(SHA256.HashData(blob));
        if (cache.TryGetValue(key, out var done)) return done;
        return cache[key] = RenderCore(blob);
    }

    private byte[]? RenderCore(byte[] blob)
    {
        ReadOnlySpan<byte> compound = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
        var at = blob.AsSpan().IndexOf(compound);
        if (at < 0 || unavailable) return null;
        var file = Path.Combine(Path.GetTempPath(), $"ole-{Guid.NewGuid():N}.doc");
        try
        {
            if (word is null)
            {
                var type = Type.GetTypeFromProgID("Word.Application");
                if (type is null) { unavailable = true; return null; }
                word = Activator.CreateInstance(type)!;
                word.Visible = false;
                word.DisplayAlerts = 0;
            }
            File.WriteAllBytes(file, blob[at..]);
            dynamic document = word.Documents.Open(file, false, true);
            try
            {
                byte[] emf = (byte[])document.Content.EnhMetaFileBits;
                using var page = NativeMethods.PlayEmf(emf, width);
                return page is null ? null : Trim(page);
            }
            finally { document.Close(0); }
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException)
        {
            return null;
        }
        finally { try { File.Delete(file); } catch (IOException) { } }
    }

    /// <summary>Crops the white margin around the drawing (keeping a small border) and saves it as PNG.</summary>
    private static byte[] Trim(Bitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (var y = 0; y < source.Height; y++)
            for (var x = 0; x < source.Width; x++)
            {
                var c = source.GetPixel(x, y);
                if (c.R > 245 && c.G > 245 && c.B > 245) continue;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
            }
        if (maxX < 0) throw new InvalidCastException("blank page");
        const int border = 24;
        var rect = Rectangle.FromLTRB(Math.Max(0, minX - border), Math.Max(0, minY - border), Math.Min(source.Width, maxX + border + 1), Math.Min(source.Height, maxY + border + 1));
        using var cropped = source.Clone(rect, source.PixelFormat);
        using var output = new MemoryStream();
        cropped.Save(output, ImageFormat.Png);
        return output.ToArray();
    }

    public void Dispose()
    {
        if (word is null) return;
        try { word.Quit(0); } catch (System.Runtime.InteropServices.COMException) { }
    }
}

internal static class NativeMethods
{
    /// <summary>Plays every record of an EMF with GDI (GDI+ DrawImage dropped records) on a white bitmap <paramref name="width"/> pixels wide.</summary>
    internal static Bitmap? PlayEmf(byte[] emf, int width)
    {
        var handle = NativeMethods.SetEnhMetaFileBits((uint)emf.Length, emf);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var header = new byte[100];
            NativeMethods.GetEnhMetaFileHeader(handle, (uint)header.Length, header);
            // rclFrame (0.01 mm) at offset 24: left, top, right, bottom
            double widthMm = (BitConverter.ToInt32(header, 32) - BitConverter.ToInt32(header, 24)) / 100.0;
            double heightMm = (BitConverter.ToInt32(header, 36) - BitConverter.ToInt32(header, 28)) / 100.0;
            if (widthMm <= 0 || heightMm <= 0) return null;
            var height = (int)Math.Round(width * heightMm / widthMm);
            var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(bitmap);
            g.Clear(Color.White);
            var hdc = g.GetHdc();
            try
            {
                var bounds = new NativeMethods.Rect { Left = 0, Top = 0, Right = width, Bottom = height };
                NativeMethods.PlayEnhMetaFile(hdc, handle, ref bounds);
            }
            finally { g.ReleaseHdc(hdc); }
            return bitmap;
        }
        finally { NativeMethods.DeleteEnhMetaFile(handle); }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("gdi32.dll")] internal static extern IntPtr SetEnhMetaFileBits(uint size, byte[] bits);
    [DllImport("gdi32.dll")] internal static extern uint GetEnhMetaFileHeader(IntPtr handle, uint size, byte[] header);
    [DllImport("gdi32.dll")] internal static extern bool PlayEnhMetaFile(IntPtr hdc, IntPtr handle, ref Rect rect);
    [DllImport("gdi32.dll")] internal static extern bool DeleteEnhMetaFile(IntPtr handle);
}
