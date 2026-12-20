using System.Drawing.Drawing2D;
using System.Reflection;

namespace Typelit;

static class Brand
{
    static readonly Dictionary<string, byte[]?> Files = new();
    static readonly Dictionary<(string, int), Bitmap?> Images = new();

    public const string AppName = "normal-typing";

    public static string? NameOf(Color c) =>
        c == Ui.Accent ? "transliteration" :
        c == Ui.Blue ? "normal-typing" :
        c == Ui.Orange ? "excluded" :
        c == Ui.Grey ? "off" : null;

    static Stream? Resource(string pattern) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream(string.Format(pattern, "Typelit"));

    static byte[]? File(string name)
    {
        if (Files.TryGetValue(name, out var data)) return data;
        using var s = Resource($"icons/{{0}}-{name}.ico");
        if (s != null)
        {
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            data = ms.ToArray();
        }
        Files[name] = data;
        return data;
    }

    public static Icon? Icon(string name, int size = 0)
    {
        if (File(name) is not { } data) return null;
        using var ms = new MemoryStream(data);
        return size > 0 ? new Icon(ms, new Size(size, size)) : new Icon(ms);
    }

    static readonly int[] TraySizes = Assembly.GetExecutingAssembly().GetManifestResourceNames()
        .Where(n => n.StartsWith("tray/"))
        .Select(n => int.TryParse(n.Split('/', '\\')[1], out var s) ? s : 0)
        .Where(s => s > 0)
        .Distinct()
        .Order()
        .ToArray();

    public static Icon? TrayIcon(string name, int size)
    {
        if (TraySizes.Length == 0) return Icon(name, size);
        int pick = TraySizes.FirstOrDefault(s => s >= size, TraySizes[^1]);
        using var s = Resource($"tray/{pick}/{{0}}-{name}.png") ?? Resource($"tray/{pick}\\{{0}}-{name}.png");
        if (s == null) return Icon(name, size);
        using var png = new MemoryStream();
        s.CopyTo(png);
        using var ico = new MemoryStream();
        using (var w = new BinaryWriter(ico, System.Text.Encoding.UTF8, true))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)1);
            w.Write((byte)(pick >= 256 ? 0 : pick)); w.Write((byte)(pick >= 256 ? 0 : pick));
            w.Write((byte)0); w.Write((byte)0);
            w.Write((short)1); w.Write((short)32);
            w.Write((int)png.Length); w.Write(22);
            w.Write(png.ToArray());
        }
        ico.Position = 0;
        return new Icon(ico, new Size(size, size));
    }

    public static Bitmap? Image(string name, int size)
    {
        if (Images.TryGetValue((name, size), out var bmp)) return bmp;
        if (File(name) is { } data)
        {
            using var ms = new MemoryStream(data);
            using var ico = new Icon(ms, new Size(256, 256));
            using var src = ico.ToBitmap();
            bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, size, size));
        }
        Images[(name, size)] = bmp;
        return bmp;
    }
}
