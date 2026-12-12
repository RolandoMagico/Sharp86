/* DirectDraw: exclusive 8-bit fullscreen with flipping chain, palette, colour keys, Blt/BltFast, GetDC;
   then windowed 32-bit with IDirectDraw7, clipper and a blit to the primary surface. */
#define DIRECTDRAW_VERSION 0x0700
#include <windows.h>
#include <ddraw.h>
#include <stdio.h>
#include <string.h>

static LRESULT CALLBACK Proc(HWND h, UINT m, WPARAM w, LPARAM l) {
    if (m == WM_DESTROY) { PostQuitMessage(0); return 0; }
    return DefWindowProcA(h, m, w, l);
}
static HRESULT WINAPI CountMode(LPDDSURFACEDESC d, LPVOID ctx) { (*(int*)ctx)++; return DDENUMRET_OK; }

int main(int argc, char **argv) {
    WNDCLASSA wc = {0};
    wc.lpfnWndProc = Proc; wc.hInstance = GetModuleHandleA(NULL); wc.lpszClassName = "DDTest";
    RegisterClassA(&wc);
    HWND hwnd = CreateWindowA("DDTest", "DirectDraw test", WS_POPUP | WS_VISIBLE, 0, 0, 100, 100, NULL, NULL, wc.hInstance, NULL);

    /* ---- exclusive 8-bit fullscreen, the way older games (and WA's DirectDraw renderer) do it */
    LPDIRECTDRAW dd1; LPDIRECTDRAW2 dd;
    HRESULT hr = DirectDrawCreate(NULL, &dd1, NULL);
    hr |= IDirectDraw_QueryInterface(dd1, &IID_IDirectDraw2, (void**)&dd);
    IDirectDraw_Release(dd1);
    hr |= IDirectDraw2_SetCooperativeLevel(dd, hwnd, DDSCL_EXCLUSIVE | DDSCL_FULLSCREEN);
    hr |= IDirectDraw2_SetDisplayMode(dd, 640, 480, 8, 0, 0);
    int modes = 0;
    IDirectDraw2_EnumDisplayModes(dd, 0, NULL, &modes, CountMode);
    RECT wr; GetWindowRect(hwnd, &wr);
    printf("ddraw: create=0x%lx modes=%d screen=%dx%d window=%ldx%ld\n", hr, modes, GetSystemMetrics(SM_CXSCREEN), GetSystemMetrics(SM_CYSCREEN),
           wr.right - wr.left, wr.bottom - wr.top);

    DDSURFACEDESC sd = { sizeof sd };
    sd.dwFlags = DDSD_CAPS | DDSD_BACKBUFFERCOUNT;
    sd.ddsCaps.dwCaps = DDSCAPS_PRIMARYSURFACE | DDSCAPS_FLIP | DDSCAPS_COMPLEX;
    sd.dwBackBufferCount = 1;
    LPDIRECTDRAWSURFACE front, back, sprite;
    hr = IDirectDraw2_CreateSurface(dd, &sd, &front, NULL);
    DDSCAPS caps = { DDSCAPS_BACKBUFFER };
    hr |= IDirectDrawSurface_GetAttachedSurface(front, &caps, &back);

    PALETTEENTRY pe[256];
    for (int i = 0; i < 256; i++) { pe[i].peRed = i; pe[i].peGreen = 0; pe[i].peBlue = 255 - i; pe[i].peFlags = 0; }
    pe[1].peRed = 255; pe[1].peGreen = 255; pe[1].peBlue = 0;      /* yellow */
    pe[2].peRed = 0; pe[2].peGreen = 200; pe[2].peBlue = 0;        /* green */
    LPDIRECTDRAWPALETTE pal;
    hr |= IDirectDraw2_CreatePalette(dd, DDPCAPS_8BIT | DDPCAPS_ALLOW256, pe, &pal, NULL);
    hr |= IDirectDrawSurface_SetPalette(front, pal);

    /* gradient into the back buffer through Lock */
    DDSURFACEDESC ld = { sizeof ld };
    hr |= IDirectDrawSurface_Lock(back, NULL, &ld, DDLOCK_WAIT, NULL);
    for (DWORD y = 0; y < ld.dwHeight; y++)
        for (DWORD x = 0; x < ld.dwWidth; x++) ((BYTE*)ld.lpSurface)[y * ld.lPitch + x] = (BYTE)(x * 256 / ld.dwWidth);
    IDirectDrawSurface_Unlock(back, NULL);
    printf("lock: %lux%lu pitch=%ld bpp=%lu backbuffer=%s\n", ld.dwWidth, ld.dwHeight, ld.lPitch, ld.ddpfPixelFormat.dwRGBBitCount, hr == 0 ? "ok" : "failed");

    /* a 64x64 sprite: colour-filled green, a transparent (key 0) hole, blitted with the source colour key */
    DDSURFACEDESC od = { sizeof od };
    od.dwFlags = DDSD_CAPS | DDSD_WIDTH | DDSD_HEIGHT;
    od.ddsCaps.dwCaps = DDSCAPS_OFFSCREENPLAIN;
    od.dwWidth = 64; od.dwHeight = 64;
    hr = IDirectDraw2_CreateSurface(dd, &od, &sprite, NULL);
    DDBLTFX fx = { sizeof fx };
    fx.dwFillColor = 2;
    hr |= IDirectDrawSurface_Blt(sprite, NULL, NULL, NULL, DDBLT_COLORFILL | DDBLT_WAIT, &fx);
    RECT hole = {16, 16, 48, 48};
    fx.dwFillColor = 0;
    hr |= IDirectDrawSurface_Blt(sprite, &hole, NULL, NULL, DDBLT_COLORFILL | DDBLT_WAIT, &fx);
    DDCOLORKEY key = {0, 0};
    hr |= IDirectDrawSurface_SetColorKey(sprite, DDCKEY_SRCBLT, &key);
    hr |= IDirectDrawSurface_BltFast(back, 100, 100, sprite, NULL, DDBLTFAST_SRCCOLORKEY | DDBLTFAST_WAIT);
    RECT big = {300, 100, 428, 228};
    hr |= IDirectDrawSurface_Blt(back, &big, sprite, NULL, DDBLT_KEYSRC | DDBLT_WAIT, NULL);   /* stretched 2x */

    HDC dc;
    hr |= IDirectDrawSurface_GetDC(back, &dc);
    SetBkMode(dc, TRANSPARENT);
    SetTextColor(dc, RGB(255, 255, 0));
    TextOutA(dc, 20, 20, "DirectDraw 8-bit", 16);
    IDirectDrawSurface_ReleaseDC(back, dc);
    hr |= IDirectDrawSurface_Flip(front, NULL, DDFLIP_WAIT);

    /* read back from the (now visible) front buffer */
    hr |= IDirectDrawSurface_Lock(front, NULL, &ld, DDLOCK_WAIT, NULL);
    BYTE *p = ld.lpSurface;
    printf("pixels: sprite=%d hole=%d stretched=%d hole2=%d gradient=%d text=%d result=0x%lx\n",
           p[110 * ld.lPitch + 110], p[130 * ld.lPitch + 130], p[110 * ld.lPitch + 310], p[164 * ld.lPitch + 364],
           p[300 * ld.lPitch + 320], p[26 * ld.lPitch + 21] == 1 || p[28 * ld.lPitch + 22] == 1 || p[30 * ld.lPitch + 21] == 1, hr);
    IDirectDrawSurface_Unlock(front, NULL);
    if (argc > 1 && strcmp(argv[1], "8bit") == 0) {        /* stay in fullscreen mode, e.g. for --screenshot */
        MSG m;
        while (GetMessageA(&m, NULL, 0, 0) > 0) DispatchMessageA(&m);
        return 0;
    }

    /* ---- windowed 32-bit with IDirectDraw7 and a clipper (in the same window, now as a normal window) */
    IDirectDraw2_RestoreDisplayMode(dd);
    IDirectDrawSurface_Release(sprite);
    IDirectDrawSurface_Release(back);
    IDirectDrawSurface_Release(front);
    IDirectDraw2_Release(dd);
    LPDIRECTDRAW7 dd7;
    hr = DirectDrawCreateEx(NULL, (void**)&dd7, &IID_IDirectDraw7, NULL);
    HWND win = CreateWindowA("DDTest", "Windowed", WS_OVERLAPPEDWINDOW | WS_VISIBLE, 200, 150, 340, 260, NULL, NULL, wc.hInstance, NULL);
    hr |= IDirectDraw7_SetCooperativeLevel(dd7, win, DDSCL_NORMAL);
    DDSURFACEDESC2 sd2 = { sizeof sd2 };
    sd2.dwFlags = DDSD_CAPS;
    sd2.ddsCaps.dwCaps = DDSCAPS_PRIMARYSURFACE;
    LPDIRECTDRAWSURFACE7 prim, off;
    hr |= IDirectDraw7_CreateSurface(dd7, &sd2, &prim, NULL);
    LPDIRECTDRAWCLIPPER clip;
    hr |= IDirectDraw7_CreateClipper(dd7, 0, &clip, NULL);
    hr |= IDirectDrawClipper_SetHWnd(clip, 0, win);
    hr |= IDirectDrawSurface7_SetClipper(prim, clip);
    DDSURFACEDESC2 od2 = { sizeof od2 };
    od2.dwFlags = DDSD_CAPS | DDSD_WIDTH | DDSD_HEIGHT;
    od2.ddsCaps.dwCaps = DDSCAPS_OFFSCREENPLAIN;
    od2.dwWidth = 320; od2.dwHeight = 200;
    hr |= IDirectDraw7_CreateSurface(dd7, &od2, &off, NULL);
    DDBLTFX fx2 = { sizeof fx2 };
    fx2.dwFillColor = 0x3366CC;
    IDirectDrawSurface7_Blt(off, NULL, NULL, NULL, DDBLT_COLORFILL | DDBLT_WAIT, &fx2);
    HDC dc2; IDirectDrawSurface7_GetDC(off, &dc2);
    SetBkMode(dc2, TRANSPARENT); SetTextColor(dc2, RGB(255, 255, 255));
    TextOutA(dc2, 10, 10, "DirectDraw 32-bit", 17);
    IDirectDrawSurface7_ReleaseDC(off, dc2);
    POINT pt = {0, 0}; ClientToScreen(win, &pt);
    RECT client; GetClientRect(win, &client);
    RECT dst = { pt.x, pt.y, pt.x + client.right, pt.y + client.bottom };
    hr |= IDirectDrawSurface7_Blt(prim, &dst, off, NULL, DDBLT_WAIT, NULL);
    DDSURFACEDESC2 pd = { sizeof pd };
    IDirectDrawSurface7_Lock(prim, NULL, &pd, DDLOCK_WAIT, NULL);
    DWORD inside = *(DWORD*)((BYTE*)pd.lpSurface + (pt.y + 100) * pd.lPitch + (pt.x + 100) * 4);
    DWORD outside = *(DWORD*)((BYTE*)pd.lpSurface + (pt.y - 5) * pd.lPitch + (pt.x + 100) * 4);
    IDirectDrawSurface7_Unlock(prim, NULL);
    printf("windowed: primary=%lux%lux%lu inside=0x%06lx clipped=%d result=0x%lx\n", pd.dwWidth, pd.dwHeight, pd.ddpfPixelFormat.dwRGBBitCount,
           inside & 0xFFFFFF, (outside & 0xFFFFFF) != 0x3366CC, hr);
    MSG msg;
    while (GetMessageA(&msg, NULL, 0, 0) > 0) DispatchMessageA(&msg);
    return 0;
}
