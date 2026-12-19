namespace Sharp86.Dlls;

/// <content>gdi32.dll: device context state.</content>
public static partial class Gdi32
{
    public sealed class GdiDcState
    {
        public GdiPen Pen = null!;
        public GdiBrush Brush = null!;
        public GdiFont Font = null!;
        public GdiBitmap Bitmap = null!;
        public GdiPalette Palette = null!;
        public GdiRegion? ClipRegion;

        public uint TextColor = 0x000000;
        public uint BkColor = 0xFFFFFF;
        public int BkMode = OPAQUE;
        public uint DcBrushColor = 0xFFFFFF;
        public uint DcPenColor = 0x000000;
        public int Rop2 = R2_COPYPEN;
        public int PolyFillMode = ALTERNATE;
        public int StretchBltMode = BLACKONWHITE;
        public int MapMode = MM_TEXT;
        public uint TextAlign = TA_LEFT | TA_TOP;
        public int TextCharExtra;
        public int TextBreakExtra;
        public int TextBreakCount;
        public int GraphicsMode = GM_COMPATIBLE;
        public int ArcDirection = AD_COUNTERCLOCKWISE;
        public uint Layout;
        public float MiterLimit = 10f;

        public int CurX;
        public int CurY;
        public int WinOrgX;
        public int WinOrgY;
        public int WinExtX = 1;
        public int WinExtY = 1;
        public int VpOrgX;
        public int VpOrgY;
        public int VpExtX = 1;
        public int VpExtY = 1;
        public int BrushOrgX;
        public int BrushOrgY;
        public float M11 = 1f;
        public float M12;
        public float M21;
        public float M22 = 1f;
        public float Dx;
        public float Dy;

        public GdiDcState Clone()
        {
            var c = (GdiDcState)this.MemberwiseClone();
            c.ClipRegion = this.ClipRegion?.Clone();
            return c;
        }
    }

    public sealed class GdiDc : GdiObject
    {
        public readonly Stack<GdiDcState> Saved = new();

        public readonly List<PathPoint> PathPoints = [];

        public bool IsMemory;
        public bool IsScreen;
        public bool IsMeta;
        public bool IsEnhMeta;

        public GdiDcState S = new();

        public int PixelFormat;

        // Path recording
        public bool PathOpen;
        public bool PathReady;

        // Bounds accumulation
        public GdiRect BoundsRect;
        public uint BoundsFlags;

        // Metafile recording backing
        public string? MetaFilePath;
        public GdiRect MetaBounds;

        public override uint ObjectType => this.IsMemory ? OBJ_MEMDC : this.IsEnhMeta ? OBJ_ENHMETADC : this.IsMeta ? OBJ_METADC : OBJ_DC;

        public GdiBitmap Surface => this.S.Bitmap;

        public GdiPoint LpToDp(int lx, int ly)
        {
            double wx = lx, wy = ly;
            if (this.S.GraphicsMode == GM_ADVANCED)
            {
                double nx = (wx * this.S.M11) + (wy * this.S.M21) + this.S.Dx;
                double ny = (wx * this.S.M12) + (wy * this.S.M22) + this.S.Dy;
                wx = nx;
                wy = ny;
            }

            int dx = this.S.WinExtX != 0
                ? (int)Math.Round(((wx - this.S.WinOrgX) * this.S.VpExtX / this.S.WinExtX) + this.S.VpOrgX)
                : (int)Math.Round(wx - this.S.WinOrgX + this.S.VpOrgX);
            int dy = this.S.WinExtY != 0
                ? (int)Math.Round(((wy - this.S.WinOrgY) * this.S.VpExtY / this.S.WinExtY) + this.S.VpOrgY)
                : (int)Math.Round(wy - this.S.WinOrgY + this.S.VpOrgY);
            if ((this.S.Layout & 1) != 0)
            {
                // LAYOUT_RTL
                dx = this.Surface.Width - 1 - dx;
            }

            return new(dx, dy);
        }

        public GdiPoint DpToLp(int dx, int dy)
        {
            if ((this.S.Layout & 1) != 0)
            {
                dx = this.Surface.Width - 1 - dx;
            }

            double wx = this.S.VpExtX != 0 ? ((double)(dx - this.S.VpOrgX) * this.S.WinExtX / this.S.VpExtX) + this.S.WinOrgX : dx;
            double wy = this.S.VpExtY != 0 ? ((double)(dy - this.S.VpOrgY) * this.S.WinExtY / this.S.VpExtY) + this.S.WinOrgY : dy;
            if (this.S.GraphicsMode == GM_ADVANCED)
            {
                double det = ((double)this.S.M11 * this.S.M22) - ((double)this.S.M12 * this.S.M21);
                if (Math.Abs(det) > 1e-9)
                {
                    double tx = wx - this.S.Dx, ty = wy - this.S.Dy;
                    double lx = ((tx * this.S.M22) - (ty * this.S.M21)) / det;
                    double ly = ((ty * this.S.M11) - (tx * this.S.M12)) / det;
                    return new((int)Math.Round(lx), (int)Math.Round(ly));
                }
            }

            return new((int)Math.Round(wx), (int)Math.Round(wy));
        }

        public uint ResolveBrushColor() => this.S.Brush.Handle == State.Stock[DC_BRUSH] ? this.S.DcBrushColor : this.S.Brush.Color;

        public uint ResolvePenColor() => this.S.Pen.Handle == State.Stock[DC_PEN] ? this.S.DcPenColor : this.S.Pen.Color;
    }
}
