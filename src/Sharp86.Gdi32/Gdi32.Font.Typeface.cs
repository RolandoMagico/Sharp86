using static StbTrueTypeSharp.StbTrueType;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: the TrueType fonts of macOS and the pictures of their characters.</content>
public static partial class Gdi32
{
    /// <summary>The picture of a character: its position in the character cell, the distance to the next character and the opacity of each pixel.</summary>
    public sealed record Glyph(int Left, int Top, int Width, int Height, int Advance, byte[] Alpha);

    /// <summary>A TrueType font file of macOS, found by the name that Windows programs use.</summary>
    public sealed unsafe class Typeface
    {
        private const string Folder = "/System/Library/Fonts/Supplemental";

        /// <summary>Windows names of fonts that macOS has under another name, and the number of the font in its file.</summary>
        private static readonly Dictionary<string, (string File, int Index)> OtherNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Copperplate Gothic Light"] = ("Copperplate.ttc", 1),
            ["Copperplate Gothic Bold"] = ("Copperplate.ttc", 2),
            ["Courier"] = ("Courier New", 0),
            ["Helv"] = ("Microsoft Sans Serif", 0),
            ["MS Sans Serif"] = ("Microsoft Sans Serif", 0),
            ["MS Shell Dlg"] = ("Microsoft Sans Serif", 0),
            ["MS Shell Dlg 2"] = ("Tahoma", 0),
            ["Tms Rmn"] = ("Times New Roman", 0),
        };

        private static readonly Dictionary<(string Name, int Family, bool Bold, bool Italic), Typeface?> Cache = [];

        private readonly stbtt_fontinfo info;
        private readonly int ascent;
        private readonly int descent;
        private readonly float averageWidth;

        private Typeface(string file, int index, bool bold, bool italic)
        {
            var data = File.ReadAllBytes(file);
            fixed (byte* p = data)
            {
                this.info = CreateFont(data, stbtt_GetFontOffsetForIndex(p, index)) ?? throw new InvalidDataException($"{file} is not a TrueType font");
            }

            int up, down, gap;
            stbtt_GetFontVMetrics(this.info, &up, &down, &gap);
            this.ascent = up;
            this.descent = -down;
            this.Bold = bold;
            this.Italic = italic;
            this.averageWidth = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".Sum(this.AdvanceOf) / 52f;
        }

        /// <summary>Gets a value indicating whether the file itself is bold; otherwise the characters are thickened.</summary>
        public bool Bold { get; }

        /// <summary>Gets a value indicating whether the file itself is italic; otherwise the characters are slanted.</summary>
        public bool Italic { get; }

        public bool IsFixedPitch => this.AdvanceOf('i') == this.AdvanceOf('W');

        /// <summary>Returns the font for a name, or a similar one; null = the built-in 8x16 font.</summary>
        public static Typeface? Find(string name, int family, bool bold, bool italic)
        {
            if (name.ToUpperInvariant() is "SYSTEM" or "FIXEDSYS" or "TERMINAL")
            {
                return null; // bitmap fonts in Windows, too
            }

            var key = (name, family, bold, italic);
            if (!Cache.TryGetValue(key, out var face))
            {
                string similar = (family & 0x03) == 1 || (family & 0xF0) == 0x30 ? "Courier New" : (family & 0xF0) == 0x10 ? "Times New Roman" : "Arial";
                Cache[key] = face = Load(name, bold, italic) ?? Load(similar, bold, italic);
            }

            return face;
        }

        /// <summary>Returns the size of a pixel in font units for the height of a LOGFONT: negative = height of the characters, positive = of the cell.</summary>
        public float ScaleFor(int height) => height < 0 ? stbtt_ScaleForMappingEmToPixels(this.info, -height) : (height == 0 ? 16f : height) / (this.ascent + this.descent);

        public int AscentAt(float scale) => Math.Max(1, (int)Math.Round(this.ascent * scale));

        public int DescentAt(float scale) => (int)Math.Round(this.descent * scale);

        public float AverageWidthAt(float scale) => this.averageWidth * scale;

        /// <summary>Draws a character.</summary>
        public Glyph Draw(char ch, float scaleX, float scaleY, bool thicken)
        {
            int glyph = stbtt_FindGlyphIndex(this.info, ch);
            int x0, y0, x1, y1;
            stbtt_GetGlyphBitmapBox(this.info, glyph, scaleX, scaleY, &x0, &y0, &x1, &y1);
            int extra = thicken ? 1 : 0, w = x1 - x0, h = y1 - y0;
            int advance = Math.Max(1, (int)Math.Round(this.AdvanceOf(ch) * scaleX)) + extra;
            if (w <= 0 || h <= 0)
            {
                return new Glyph(0, 0, 0, 0, advance, []);
            }

            int stride = w + extra;
            var alpha = new byte[stride * h];
            fixed (byte* p = alpha)
            {
                stbtt_MakeGlyphBitmap(this.info, p, w, h, stride, scaleX, scaleY, glyph);
            }

            for (int i = alpha.Length - 1; thicken && i > 0; i--)
            {
                alpha[i] = i % stride == 0 ? alpha[i] : Math.Max(alpha[i], alpha[i - 1]);
            }

            return new Glyph(x0, this.AscentAt(scaleY) + y0, stride, h, advance, alpha);
        }

        private static Typeface? Load(string name, bool bold, bool italic)
        {
            var (file, index) = OtherNames.GetValueOrDefault(name, (name, 0));
            if (file.EndsWith(".ttc"))
            {
                return Open(file, index, false, false);
            }

            return Open(file + (bold ? " Bold" : string.Empty) + (italic ? " Italic" : string.Empty) + ".ttf", 0, bold, italic)
                ?? (bold ? Open(file + " Bold.ttf", 0, true, false) : null)
                ?? Open(file + ".ttf", 0, false, false);
        }

        private static Typeface? Open(string file, int index, bool bold, bool italic)
        {
            string path = Path.Combine(Folder, Path.GetFileName(file));
            return File.Exists(path) ? new Typeface(path, index, bold, italic) : null;
        }

        private int AdvanceOf(char ch)
        {
            int advance, left;
            stbtt_GetGlyphHMetrics(this.info, stbtt_FindGlyphIndex(this.info, ch), &advance, &left);
            return advance;
        }
    }
}
