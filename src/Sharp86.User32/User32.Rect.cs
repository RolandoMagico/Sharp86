using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>user32.dll: rectangles.</summary>
public static partial class User32
{
    /// <summary>Copies a rectangle.</summary>
    [Export]
    public static bool CopyRect(uint dst, uint src)
    {
        if (dst == 0 || src == 0)
        {
            return false;
        }

        Gdi32.WriteRect(dst, Gdi32.ReadRect(src));
        return true;
    }

    /// <summary>Compares two rectangles.</summary>
    [Export]
    public static bool EqualRect(uint a, uint b) => a != 0 && b != 0 && Gdi32.ReadRect(a) == Gdi32.ReadRect(b);

    /// <summary>Grows (or shrinks) a rectangle on all sides.</summary>
    [Export]
    public static bool InflateRect(uint rect, int dx, int dy)
    {
        if (rect == 0)
        {
            return false;
        }

        var r = Gdi32.ReadRect(rect);
        Gdi32.WriteRect(rect, new(r.Left - dx, r.Top - dy, r.Right + dx, r.Bottom + dy));
        return true;
    }

    /// <summary>Computes the intersection of two rectangles.</summary>
    [Export]
    public static bool IntersectRect(uint dst, uint a, uint b)
    {
        var r = Gdi32.ReadRect(a).Intersect(Gdi32.ReadRect(b));
        if (r.IsEmpty)
        {
            Gdi32.WriteRect(dst, default);
            return false;
        }

        Gdi32.WriteRect(dst, r);
        return true;
    }

    /// <summary>Checks whether a rectangle has no area.</summary>
    [Export]
    public static bool IsRectEmpty(uint rect) => rect == 0 || Gdi32.ReadRect(rect).IsEmpty;

    /// <summary>Moves a rectangle.</summary>
    [Export]
    public static bool OffsetRect(uint rect, int dx, int dy)
    {
        if (rect == 0)
        {
            return false;
        }

        Gdi32.WriteRect(rect, Gdi32.ReadRect(rect).Offset(dx, dy));
        return true;
    }

    /// <summary>Checks whether a point lies in a rectangle.</summary>
    [Export]
    public static bool PtInRect(uint rect, int x, int y) => rect != 0 && Gdi32.ReadRect(rect).Contains(x, y);

    /// <summary>Sets the coordinates of a rectangle.</summary>
    [Export]
    public static bool SetRect(uint rect, int left, int top, int right, int bottom)
    {
        if (rect == 0)
        {
            return false;
        }

        Gdi32.WriteRect(rect, new(left, top, right, bottom));
        return true;
    }

    /// <summary>Sets a rectangle to all zeros.</summary>
    [Export]
    public static bool SetRectEmpty(uint rect)
    {
        if (rect == 0)
        {
            return false;
        }

        Gdi32.WriteRect(rect, default);
        return true;
    }

    /// <summary>Subtracts a rectangle from another where the result is still a rectangle.</summary>
    [Export]
    public static bool SubtractRect(uint dst, uint a, uint b)
    {
        var ra = Gdi32.ReadRect(a);
        var rb = Gdi32.ReadRect(b);
        var i = ra.Intersect(rb);
        if (!i.IsEmpty)
        {
            if (i.Top == ra.Top && i.Bottom == ra.Bottom)
            {
                if (i.Left == ra.Left)
                {
                    ra = ra with { Left = i.Right };
                }
                else if (i.Right == ra.Right)
                {
                    ra = ra with { Right = i.Left };
                }
            }
            else if (i.Left == ra.Left && i.Right == ra.Right)
            {
                if (i.Top == ra.Top)
                {
                    ra = ra with { Top = i.Bottom };
                }
                else if (i.Bottom == ra.Bottom)
                {
                    ra = ra with { Bottom = i.Top };
                }
            }
        }

        Gdi32.WriteRect(dst, ra.IsEmpty ? default : ra);
        return !ra.IsEmpty;
    }

    /// <summary>Computes the bounding rectangle of two rectangles.</summary>
    [Export]
    public static bool UnionRect(uint dst, uint a, uint b)
    {
        var ra = Gdi32.ReadRect(a);
        var rb = Gdi32.ReadRect(b);
        if (ra.IsEmpty)
        {
            ra = rb;
        }
        else if (!rb.IsEmpty)
        {
            ra = new(Math.Min(ra.Left, rb.Left), Math.Min(ra.Top, rb.Top), Math.Max(ra.Right, rb.Right), Math.Max(ra.Bottom, rb.Bottom));
        }

        Gdi32.WriteRect(dst, ra.IsEmpty ? default : ra);
        return !ra.IsEmpty;
    }
}
