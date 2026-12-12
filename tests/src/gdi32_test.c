/* gdi32.dll: DCs, DIBSections, BitBlt/ROP3, pens/brushes/shapes, regions/clipping, fonts/text, paths, transforms */
#include <windows.h>
#include <stdio.h>
#include <string.h>

static int CALLBACK enum_font_cb(const LOGFONTA *lf, const TEXTMETRICA *tm, DWORD type, LPARAM lp) {
    int *count = (int *)lp;
    if (lf->lfFaceName[0]) (*count)++;
    return 1;
}

int main(void) {
    HDC screen = GetDC(NULL);
    HDC dc = CreateCompatibleDC(screen);
    printf("dc=%d devcaps=%dx%dx%d\n", dc != NULL,
           GetDeviceCaps(screen, HORZRES), GetDeviceCaps(screen, VERTRES), GetDeviceCaps(screen, BITSPIXEL));

    /* --- DIBSection + direct guest memory + BitBlt --- */
    BITMAPINFO bmi; memset(&bmi, 0, sizeof bmi);
    bmi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bmi.bmiHeader.biWidth = 64;
    bmi.bmiHeader.biHeight = -64; /* top-down */
    bmi.bmiHeader.biPlanes = 1;
    bmi.bmiHeader.biBitCount = 32;
    bmi.bmiHeader.biCompression = BI_RGB;
    DWORD *bits = NULL;
    HBITMAP dib = CreateDIBSection(dc, &bmi, DIB_RGB_COLORS, (void **)&bits, NULL, 0);
    HBITMAP oldBmp = (HBITMAP)SelectObject(dc, dib);

    /* Clear white via PatBlt */
    PatBlt(dc, 0, 0, 64, 64, WHITENESS);
    printf("white_px=0x%08lX\n", (unsigned long)bits[0]);

    /* Draw red rectangle [10..30, 10..30) */
    HBRUSH redBr = CreateSolidBrush(RGB(255, 0, 0));
    HPEN bluePen = CreatePen(PS_SOLID, 1, RGB(0, 0, 255));
    HBRUSH oldBr = (HBRUSH)SelectObject(dc, redBr);
    HPEN oldPen = (HPEN)SelectObject(dc, bluePen);
    Rectangle(dc, 10, 10, 30, 30);
    printf("rect_edge=0x%06lX rect_fill=0x%06lX\n",
           (unsigned long)GetPixel(dc, 10, 10), (unsigned long)GetPixel(dc, 20, 20));

    /* Regions + clipping */
    HRGN rgn1 = CreateRectRgn(0, 0, 40, 40);
    HRGN rgn2 = CreateRectRgn(20, 20, 50, 50);
    HRGN rgnOut = CreateRectRgn(0, 0, 1, 1);
    int ctype = CombineRgn(rgnOut, rgn1, rgn2, RGN_AND);
    RECT box; GetRgnBox(rgnOut, &box);
    printf("rgn_and=%d box=%ld,%ld,%ld,%ld in=%d\n",
           ctype, box.left, box.top, box.right, box.bottom, PtInRegion(rgnOut, 25, 25));

    SelectClipRgn(dc, rgnOut);
    SetPixel(dc, 5, 5, RGB(0, 255, 0));   /* clipped out */
    SetPixel(dc, 25, 25, RGB(0, 255, 0)); /* inside clip */
    printf("clip_out=0x%06lX clip_in=0x%06lX\n",
           (unsigned long)GetPixel(dc, 5, 5), (unsigned long)GetPixel(dc, 25, 25));
    SelectClipRgn(dc, NULL);

    /* Fonts + TextOut + EnumFontFamiliesEx */
    HFONT font = CreateFontA(16, 0, 0, 0, FW_NORMAL, 0, 0, 0, ANSI_CHARSET, 0, 0, 0, 0, "Courier New");
    HFONT oldFont = (HFONT)SelectObject(dc, font);
    SetTextColor(dc, RGB(0, 0, 0));
    SetBkMode(dc, TRANSPARENT);
    SIZE sz; GetTextExtentPoint32A(dc, "Hi", 2, &sz);
    TextOutA(dc, 2, 40, "Hi", 2);
    int fontCount = 0;
    LOGFONTA lf; memset(&lf, 0, sizeof lf);
    EnumFontFamiliesExA(dc, &lf, enum_font_cb, (LPARAM)&fontCount, 0);
    printf("text=%ldx%ld fonts=%d\n", sz.cx, sz.cy, fontCount);

    /* Paths + SaveDC/RestoreDC */
    int saved = SaveDC(dc);
    BeginPath(dc);
    MoveToEx(dc, 40, 10, NULL);
    LineTo(dc, 55, 10);
    LineTo(dc, 55, 25);
    CloseFigure(dc);
    EndPath(dc);
    int npts = GetPath(dc, NULL, NULL, 0);
    FillPath(dc);
    RestoreDC(dc, saved);
    printf("path_pts=%d\n", npts);

    /* Cleanup */
    SelectObject(dc, oldFont);
    SelectObject(dc, oldPen);
    SelectObject(dc, oldBr);
    SelectObject(dc, oldBmp);
    DeleteObject(font);
    DeleteObject(bluePen);
    DeleteObject(redBr);
    DeleteObject(rgn1);
    DeleteObject(rgn2);
    DeleteObject(rgnOut);
    DeleteObject(dib);
    DeleteDC(dc);
    ReleaseDC(NULL, screen);
    return 0;
}
