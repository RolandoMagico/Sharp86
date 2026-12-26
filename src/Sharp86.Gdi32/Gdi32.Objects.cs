namespace Sharp86.Dlls;

/// <content>gdi32.dll: GDI objects: pens, brushes, fonts, palettes, regions, metafiles.</content>
public static partial class Gdi32
{
    public struct PathPoint
    {
        public int X;
        public int Y;
        public byte Type; // PT_MOVETO, PT_LINETO, PT_BEZIERTO, optionally | PT_CLOSEFIGURE
    }

    public abstract class GdiObject
    {
        public uint Handle;
        public bool IsStock;

        public abstract uint ObjectType { get; }

        public virtual void OnDelete()
        {
        }
    }

    public sealed class GdiPen : GdiObject
    {
        public uint Style;
        public int Width;
        public uint Color; // COLORREF
        public bool IsExt;
        public uint BrushStyle;
        public uint Hatch;

        public override uint ObjectType => this.IsExt ? OBJ_EXTPEN : OBJ_PEN;

        public bool IsNull => (this.Style & PS_STYLE_MASK) == PS_NULL;
    }

    public sealed class GdiBrush : GdiObject
    {
        public uint Style;
        public uint Color; // COLORREF
        public uint Hatch;
        public GdiBitmap? Pattern;

        public override uint ObjectType => OBJ_BRUSH;

        public bool IsNull => this.Style == BS_NULL;
    }

    public sealed class GdiFont : GdiObject
    {
        public int Height = 16;
        public int Width;
        public int Escapement;
        public int Orientation;
        public int Weight = 400;
        public byte Italic;
        public byte Underline;
        public byte StrikeOut;
        public byte CharSet = 1; // DEFAULT_CHARSET
        public byte OutPrecision;
        public byte ClipPrecision;
        public byte Quality;
        public byte PitchAndFamily = 0x30; // FF_MODERN
        public string FaceName = "System";

        private readonly Dictionary<char, Glyph> glyphs = [];

        public override uint ObjectType => OBJ_FONT;

        /// <summary>Gets the TrueType font; null = the built-in 8x16 font.</summary>
        public Typeface? Face => Typeface.Find(this.FaceName, this.PitchAndFamily, this.IsBold, this.Italic != 0);

        public int PixelHeight => this.Face is { } face ? this.Ascent + face.DescentAt(face.ScaleFor(this.Height)) : this.Height == 0 ? 16 : Math.Max(1, Math.Abs(this.Height));

        public int Ascent => this.Face is { } face ? face.AscentAt(face.ScaleFor(this.Height)) : Math.Max(1, (int)Math.Round(this.PixelHeight * 13.0 / 16.0));

        /// <summary>Gets the average width of the characters.</summary>
        public int CharWidth => Math.Max(1, this.Width != 0 ? Math.Abs(this.Width) : (int)Math.Round(this.Face is { } face ? face.AverageWidthAt(face.ScaleFor(this.Height)) : this.PixelHeight * 0.5));

        public bool IsBold => this.Weight >= 700;

        /// <summary>Gets a value indicating whether the characters have to be slanted, because the font has no italic ones.</summary>
        public bool IsSlanted => this.Italic != 0 && this.Face is not { Italic: true };

        /// <summary>Returns the picture of a character.</summary>
        public Glyph GlyphOf(char ch)
        {
            if (!this.glyphs.TryGetValue(ch, out var glyph))
            {
                this.glyphs[ch] = glyph = this.DrawGlyph(ch);
            }

            return glyph;
        }

        private Glyph DrawGlyph(char ch)
        {
            if (this.Face is { } face)
            {
                float scale = face.ScaleFor(this.Height);
                return face.Draw(ch, this.Width == 0 ? scale : scale * this.CharWidth / face.AverageWidthAt(scale), scale, this.IsBold && !face.Bold);
            }

            int w = this.CharWidth, h = this.PixelHeight;
            var alpha = new byte[w * h];
            var rows = GlyphRows(ch);
            for (int i = 0; i < alpha.Length; i++)
            {
                int bits = rows[i / w * 16 / h], x = i % w;
                bool on = (bits & (0x80 >> (x * 8 / w))) != 0 || (this.IsBold && x > 0 && (bits & (0x80 >> ((x - 1) * 8 / w))) != 0);
                alpha[i] = on ? (byte)255 : (byte)0;
            }

            return new Glyph(0, 0, w, h, w, alpha);
        }
    }

    public sealed class GdiPalette : GdiObject
    {
        public uint[] Entries = []; // COLORREF (0x00BBGGRR)

        public override uint ObjectType => OBJ_PAL;
    }

    public sealed class GdiRegion : GdiObject
    {
        public List<GdiRect> Rects = [];

        public GdiRegion()
        {
        }

        public GdiRegion(IEnumerable<GdiRect> rects) => this.Rects = rects.Where(r => !r.IsEmpty).ToList();

        public override uint ObjectType => OBJ_REGION;

        public int Complexity => this.Rects.Count switch { 0 => NULLREGION, 1 => SIMPLEREGION, _ => COMPLEXREGION };

        public GdiRect Bounds
        {
            get
            {
                if (this.Rects.Count == 0)
                {
                    return new(0, 0, 0, 0);
                }

                int l = int.MaxValue, t = int.MaxValue, r = int.MinValue, b = int.MinValue;
                foreach (var x in this.Rects)
                {
                    if (x.Left < l)
                    {
                        l = x.Left;
                    }

                    if (x.Top < t)
                    {
                        t = x.Top;
                    }

                    if (x.Right > r)
                    {
                        r = x.Right;
                    }

                    if (x.Bottom > b)
                    {
                        b = x.Bottom;
                    }
                }

                return new(l, t, r, b);
            }
        }

        public bool ContainsPoint(int x, int y)
        {
            for (int i = 0; i < this.Rects.Count; i++)
            {
                if (this.Rects[i].Contains(x, y))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IntersectsRect(GdiRect r)
        {
            for (int i = 0; i < this.Rects.Count; i++)
            {
                if (!this.Rects[i].Intersect(r).IsEmpty)
                {
                    return true;
                }
            }

            return false;
        }

        public GdiRegion Clone() => new(this.Rects);
    }

    public sealed class GdiEnhMetaFile : GdiObject
    {
        public GdiRect Bounds;
        public byte[] Data = [];

        public override uint ObjectType => OBJ_ENHMETAFILE;
    }

    public sealed class GdiMetaFile : GdiObject
    {
        public byte[] Data = [];

        public override uint ObjectType => OBJ_METAFILE;
    }
}
