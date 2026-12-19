namespace Sharp86.Dlls;

/// <summary>gdi32.dll: device context state.</summary>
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
            var c = (GdiDcState)MemberwiseClone();
            c.ClipRegion = ClipRegion?.Clone();
            return c;
        }
    }

    public sealed class GdiDc : GdiObject
    {
        public bool IsMemory;
        public bool IsScreen;
        public bool IsMeta;
        public bool IsEnhMeta;
        public override uint ObjectType => IsMemory ? OBJ_MEMDC : IsEnhMeta ? OBJ_ENHMETADC : IsMeta ? OBJ_METADC : OBJ_DC;
        public GdiDcState S = new();
        public readonly Stack<GdiDcState> Saved = new();
        public int PixelFormat;

        // Path recording
        public bool PathOpen;
        public bool PathReady;
        public readonly List<PathPoint> PathPoints = [];

        // Bounds accumulation
        public GdiRect BoundsRect;
        public uint BoundsFlags;

        // Metafile recording backing
        public string? MetaFilePath;
        public GdiRect MetaBounds;

        public GdiBitmap Surface => S.Bitmap;

        public GdiPoint LpToDp(int lx, int ly)
        {
            double wx = lx, wy = ly;
            if (S.GraphicsMode == GM_ADVANCED)
            {
                double nx = wx * S.M11 + wy * S.M21 + S.Dx;
                double ny = wx * S.M12 + wy * S.M22 + S.Dy;
                wx = nx;
                wy = ny;
            }
            int dx = S.WinExtX != 0
                ? (int)Math.Round((wx - S.WinOrgX) * S.VpExtX / S.WinExtX + S.VpOrgX)
                : (int)Math.Round(wx - S.WinOrgX + S.VpOrgX);
            int dy = S.WinExtY != 0
                ? (int)Math.Round((wy - S.WinOrgY) * S.VpExtY / S.WinExtY + S.VpOrgY)
                : (int)Math.Round(wy - S.WinOrgY + S.VpOrgY);
            if ((S.Layout & 1) != 0) // LAYOUT_RTL
            {
                dx = Surface.Width - 1 - dx;
            }

            return new(dx, dy);
        }

        public GdiPoint DpToLp(int dx, int dy)
        {
            if ((S.Layout & 1) != 0)
            {
                dx = Surface.Width - 1 - dx;
            }

            double wx = S.VpExtX != 0 ? (double)(dx - S.VpOrgX) * S.WinExtX / S.VpExtX + S.WinOrgX : dx;
            double wy = S.VpExtY != 0 ? (double)(dy - S.VpOrgY) * S.WinExtY / S.VpExtY + S.WinOrgY : dy;
            if (S.GraphicsMode == GM_ADVANCED)
            {
                double det = (double)S.M11 * S.M22 - (double)S.M12 * S.M21;
                if (Math.Abs(det) > 1e-9)
                {
                    double tx = wx - S.Dx, ty = wy - S.Dy;
                    double lx = (tx * S.M22 - ty * S.M21) / det;
                    double ly = (ty * S.M11 - tx * S.M12) / det;
                    return new((int)Math.Round(lx), (int)Math.Round(ly));
                }
            }
            return new((int)Math.Round(wx), (int)Math.Round(wy));
        }

        public uint ResolveBrushColor() => S.Brush.Handle == State.Stock[DC_BRUSH] ? S.DcBrushColor : S.Brush.Color;
        public uint ResolvePenColor() => S.Pen.Handle == State.Stock[DC_PEN] ? S.DcPenColor : S.Pen.Color;
    }
}
