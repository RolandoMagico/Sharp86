using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: painting of the system control classes.</content>
public static partial class User32
{
    private const int ListItemHeight = 16;

    /// <summary>The button its parent is drawing at the moment (WM_DRAWITEM).</summary>
    private static Window? ownerDrawn;

    /// <summary>
    /// As on Windows, a list box shows its vertical scroll bar only while the items do not fit
    /// (LBS_DISABLENOSCROLL keeps it); hiding it removes WS_VSCROLL and widens the client area.
    /// </summary>
    private static void UpdateListScrollBar(Window w, ControlData d)
    {
        if (!d.WantsVScroll)
        {
            return;
        }

        int height = w.Height - w.Insets.T - w.Insets.B;
        bool show = (w.Style & 0x1000) != 0 || d.Items.Count * ListItemHeight > height;
        uint style = show ? w.Style | WS_VSCROLL : w.Style & ~WS_VSCROLL;
        if (style == w.Style)
        {
            return;
        }

        w.Style = style;
        EnsureSurface(w);
    }

    private static void PaintControl(Window w, string cls, uint hdc, ControlData d)
    {
        var dc = Gdi32.GetDc(hdc)!;
        var r = ClientRect(w);
        uint type = w.Style & 0xF;
        bool disabled = (w.Style & WS_DISABLED) != 0;
        dc.S.BkMode = Gdi32.TRANSPARENT;
        dc.S.TextColor = SysColors[disabled ? COLOR_GRAYTEXT : COLOR_BTNTEXT];
        string text = w.Text;

        // let the parent choose the background brush (WM_CTLCOLOR*), as on Windows
        uint ctlMsg = cls switch { "EDIT" => WM_CTLCOLOREDIT, "LISTBOX" or "COMBOLBOX" => WM_CTLCOLORLISTBOX, "STATIC" => WM_CTLCOLORSTATIC, _ => WM_CTLCOLORBTN };
        if (cls == "EDIT" && (w.Style & 0x800) != 0)
        {
            ctlMsg = WM_CTLCOLORSTATIC; // ES_READONLY
        }

        uint brush = w.Parent != null ? Send(w.Parent, ctlMsg, hdc, w.Handle) : 0;
        if (brush == 0 || ResolveBrush(brush) == null)
        {
            brush = SysColorBrush(ctlMsg is WM_CTLCOLOREDIT or WM_CTLCOLORLISTBOX ? COLOR_WINDOW : COLOR_BTNFACE);
        }

        dc.S.BkMode = Gdi32.TRANSPARENT;

        switch (cls)
        {
            case "STATIC":
                {
                    FillRectCore(hdc, r, brush);
                    uint ss = w.Style & 0x1F;
                    if (ss is 4 or 5 or 6)
                    {
                        FillColor(hdc, r, ss == 4 ? COLOR_WINDOWTEXT : ss == 5 ? COLOR_BTNSHADOW : COLOR_WINDOW);
                        break;
                    } // SS_BLACKRECT…

                    if (ss is 7 or 8 or 9)
                    {
                        Frame3D(hdc, r, ss == 7 ? COLOR_WINDOWTEXT : COLOR_BTNSHADOW, ss == 7 ? COLOR_WINDOWTEXT : COLOR_BTNSHADOW);
                        break;
                    }

                    uint fmt = (ss == 1 ? DT_CENTER : ss == 2 ? DT_RIGHT : 0) | DT_WORDBREAK | ((w.Style & 0x80) != 0 ? DT_NOPREFIX : 0);
                    DrawTextIn(hdc, text, r, fmt);
                    break;
                }

            case "BUTTON":
                if (type == 11)
                {
                    DrawOwnerDrawButton(w, hdc, r, d); // BS_OWNERDRAW
                }
                else if (type == 7)
                {
                    // BS_GROUPBOX
                    FillRectCore(hdc, r, brush);
                    Frame3D(hdc, new(r.Left, r.Top + 8, r.Right, r.Bottom), COLOR_BTNSHADOW, COLOR_BTNHIGHLIGHT);
                    var (tw, _) = Gdi32.MeasureText(dc, StripPrefix(text));
                    FillRectCore(hdc, new(8, 0, 12 + tw, 16), brush);
                    DrawTextIn(hdc, text, new(10, 0, r.Right, 16), DT_SINGLELINE);
                }
                else if (type is 2 or 3 or 4 or 5 or 6 or 9)
                {
                    // check boxes and radio buttons
                    FillRectCore(hdc, r, brush);
                    int top = (r.Height - 13) / 2;
                    var box = new Gdi32.GdiRect(0, top, 13, top + 13);
                    FillColor(hdc, box, COLOR_WINDOW);
                    Frame3D(hdc, box, COLOR_BTNSHADOW, COLOR_BTNSHADOW);
                    if (d.Check != 0)
                    {
                        FillColor(hdc, new(3, top + 3, 10, top + 10), d.Check == 2 ? COLOR_GRAYTEXT : COLOR_WINDOWTEXT);
                    }

                    DrawTextIn(hdc, text, new(17, 0, r.Right, r.Bottom), DT_SINGLELINE | DT_VCENTER);
                }
                else
                {
                    // push buttons
                    FillColor(hdc, r, COLOR_BTNFACE);
                    Frame3D(hdc, r, COLOR_BTNHIGHLIGHT, COLOR_3DDKSHADOW);
                    Frame3D(hdc, new(r.Left + 1, r.Top + 1, r.Right - 1, r.Bottom - 1), COLOR_BTNFACE, COLOR_BTNSHADOW);
                    if (type == 1)
                    {
                        Frame3D(hdc, new(r.Left - 1, r.Top - 1, r.Right + 1, r.Bottom + 1), COLOR_WINDOWTEXT, COLOR_WINDOWTEXT);
                    }

                    DrawTextIn(hdc, text, r, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
                }

                break;
            case "EDIT":
                FillRectCore(hdc, r, brush);
                dc.S.TextColor = SysColors[disabled ? COLOR_GRAYTEXT : COLOR_WINDOWTEXT];
                if ((w.Style & 0x20) != 0)
                {
                    text = new string('●', text.Length); // ES_PASSWORD
                }

                DrawTextIn(
                    hdc,
                    text,
                    new(r.Left + 2, r.Top + 1, r.Right - 2, r.Bottom),
                    ((w.Style & 0x4) != 0 ? DT_WORDBREAK : DT_SINGLELINE) | DT_NOPREFIX | ((w.Style & 3) == 1 ? DT_CENTER : (w.Style & 3) == 2 ? DT_RIGHT : 0));
                break;
            case "LISTBOX" or "COMBOLBOX":
                {
                    FillRectCore(hdc, r, brush);
                    int y = 0;
                    for (int i = 0; i < d.Items.Count && y < r.Bottom; i++, y += ListItemHeight)
                    {
                        bool sel = i == d.Selected;
                        if (sel)
                        {
                            FillColor(hdc, new(0, y, r.Right, y + 16), COLOR_HIGHLIGHT);
                        }

                        dc.S.TextColor = SysColors[sel ? COLOR_HIGHLIGHTTEXT : COLOR_WINDOWTEXT];
                        DrawTextIn(hdc, d.Items[i].Text, new(2, y, r.Right, y + 16), DT_SINGLELINE | DT_NOPREFIX);
                    }

                    break;
                }

            case "COMBOBOX":
                {
                    FillColor(hdc, r, COLOR_WINDOW);
                    Frame3D(hdc, r, COLOR_BTNSHADOW, COLOR_BTNHIGHLIGHT);
                    int h = Math.Min(r.Height, 24);
                    var arrow = new Gdi32.GdiRect(r.Right - 18, 1, r.Right - 1, h - 1);
                    FillColor(hdc, arrow, COLOR_BTNFACE);
                    dc.S.TextColor = SysColors[COLOR_WINDOWTEXT];
                    DrawTextIn(hdc, text, new(3, 0, r.Right - 20, h), DT_SINGLELINE | DT_VCENTER | DT_NOPREFIX);
                    DrawTextIn(hdc, "v", arrow, DT_SINGLELINE | DT_VCENTER | DT_CENTER);
                    break;
                }

            default:
                FillRectCore(hdc, r, brush);
                break;
        }
    }

    /// <summary>
    /// Lets the parent draw a button (WM_DRAWITEM). Windows does not erase it, so what the parent has drawn below
    /// stays visible where the program draws nothing.
    /// </summary>
    private static void DrawOwnerDrawButton(Window w, uint hdc, Gdi32.GdiRect r, ControlData d)
    {
        const uint ODT_BUTTON = 4, ODA_DRAWENTIRE = 1, ODS_SELECTED = 0x1, ODS_DISABLED = 0x4, ODS_FOCUS = 0x10;
        if (w.Parent == null)
        {
            return;
        }

        CopyFromParent(w);

        // DRAWITEMSTRUCT: CtlType, CtlID, itemID, itemAction, itemState, hwndItem, hDC, rcItem, itemData
        uint item = E.ProcessHeap.Alloc(48, true);
        M.Write32(item, ODT_BUTTON);
        M.Write32(item + 4, w.Id);
        M.Write32(item + 12, ODA_DRAWENTIRE);
        M.Write32(item + 16, (d.Highlighted ? ODS_SELECTED : 0) | ((w.Style & WS_DISABLED) != 0 ? ODS_DISABLED : 0) | (Ui.Focus == w.Handle ? ODS_FOCUS : 0));
        M.Write32(item + 20, w.Handle);
        M.Write32(item + 24, hdc);
        Gdi32.WriteRect(item + 28, r);
        ownerDrawn = w;
        Send(w.Parent, WM_DRAWITEM, w.Id, item);
        ownerDrawn = null;
        E.ProcessHeap.Free(item);
    }

    /// <summary>Copies what the parent shows below a child window into the child.</summary>
    private static void CopyFromParent(Window w)
    {
        uint hdc = GetWindowDcHandle(w), parentDc = GetWindowDcHandle(w.Parent!);
        Gdi32.BitBlt(hdc, 0, 0, w.ClientWidth, w.ClientHeight, parentDc, w.X + w.Insets.L, w.Y + w.Insets.T, Gdi32.SRCCOPY);
        ReleaseDcCore(hdc);
        ReleaseDcCore(parentDc);
    }

    private static void DrawTextIn(uint hdc, string text, Gdi32.GdiRect r, uint fmt)
    {
        uint p = E.ProcessHeap.Alloc(16);
        Gdi32.WriteRect(p, r);
        DrawTextCore(hdc, text, p, fmt);
        E.ProcessHeap.Free(p);
    }
}
