/* Classic Win32 GUI program: window class, main window with menu, child controls, timer, painting, message loop */
#include <windows.h>
#include <stdio.h>

#define IDM_MAIN 100
#define IDM_EXIT 1001
#define IDS_TITLE 1
#define IDS_GREETING 2
#define IDA_MAIN 200
#define ID_BUTTON 10
#define ID_LIST 11
#define ID_EDIT 12

static HINSTANCE inst;
static int paints, ticks, clicks;
static char greeting[64];

static BOOL CALLBACK CountChild(HWND h, LPARAM lp) { (*(int*)lp)++; return TRUE; }

static LRESULT CALLBACK WndProc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_CREATE: {
        CREATESTRUCTA *cs = (CREATESTRUCTA*)lp;
        printf("WM_CREATE: name=\"%s\" param=%d\n", cs->lpszName, (int)(INT_PTR)cs->lpCreateParams);
        CreateWindowA("BUTTON", "&Click me", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 20, 60, 120, 30, hwnd, (HMENU)ID_BUTTON, inst, NULL);
        HWND list = CreateWindowExA(WS_EX_CLIENTEDGE, "LISTBOX", "", WS_CHILD | WS_VISIBLE | LBS_SORT, 160, 60, 200, 100, hwnd, (HMENU)ID_LIST, inst, NULL);
        SendMessageA(list, LB_ADDSTRING, 0, (LPARAM)"Cherry");
        SendMessageA(list, LB_ADDSTRING, 0, (LPARAM)"Apple");
        SendMessageW(list, LB_ADDSTRING, 0, (LPARAM)L"Banana");
        SendMessageA(list, LB_SETCURSEL, 1, 0);
        CreateWindowExA(WS_EX_CLIENTEDGE, "EDIT", "edit me", WS_CHILD | WS_VISIBLE | ES_AUTOHSCROLL, 20, 110, 120, 24, hwnd, (HMENU)ID_EDIT, inst, NULL);
        CreateWindowA("STATIC", "Static text", WS_CHILD | WS_VISIBLE | SS_LEFT, 20, 180, 200, 20, hwnd, NULL, inst, NULL);
        SetTimer(hwnd, 1, 30, NULL);
        return 0;
    }
    case WM_SIZE:
        if (paints == 0) printf("WM_SIZE: %dx%d\n", LOWORD(lp), HIWORD(lp));
        return 0;
    case WM_TIMER:
        if (++ticks == 3) {
            KillTimer(hwnd, 1);
            printf("WM_TIMER: 3 ticks\n");
            InvalidateRect(hwnd, NULL, TRUE);
        }
        return 0;
    case WM_COMMAND:
        if (LOWORD(wp) == ID_BUTTON && HIWORD(wp) == BN_CLICKED) { clicks++; printf("WM_COMMAND: button clicked\n"); }
        return 0;
    case WM_USER + 1:
        printf("WM_USER+1: wParam=%d lParam=%d\n", (int)wp, (int)lp);
        return 0;
    case WM_PAINT: {
        PAINTSTRUCT ps;
        HDC dc = BeginPaint(hwnd, &ps);
        SetBkMode(dc, TRANSPARENT);
        TextOutA(dc, 20, 20, greeting, lstrlenA(greeting));
        HBRUSH b = CreateSolidBrush(RGB(255, 200, 0));
        HGDIOBJ old = SelectObject(dc, b);
        Ellipse(dc, 400, 40, 520, 160);
        SelectObject(dc, old);
        DeleteObject(b);
        RECT r = {380, 180, 560, 240};
        DrawTextA(dc, "Centered by DrawText", -1, &r, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
        EndPaint(hwnd, &ps);
        if (++paints == 1) printf("WM_PAINT: first paint, fErase=%d\n", ps.fErase);
        return 0;
    }
    case WM_CLOSE:
        printf("WM_CLOSE\n");
        break; /* DefWindowProc destroys the window */
    case WM_DESTROY:
        printf("WM_DESTROY: paints>=1:%d ticks=%d clicks=%d\n", paints >= 1, ticks, clicks);
        PostQuitMessage(42);
        return 0;
    }
    return DefWindowProcA(hwnd, msg, wp, lp);
}

int WINAPI WinMain(HINSTANCE hInst, HINSTANCE prev, LPSTR cmd, int show) {
    inst = hInst;
    char title[64];
    int n = LoadStringA(hInst, IDS_TITLE, title, sizeof title);
    LoadStringA(hInst, IDS_GREETING, greeting, sizeof greeting);
    printf("LoadString: %d \"%s\"\n", n, title);

    WNDCLASSEXA wc = { sizeof wc };
    wc.style = CS_HREDRAW | CS_VREDRAW;
    wc.lpfnWndProc = WndProc;
    wc.hInstance = hInst;
    wc.hIcon = LoadIcon(NULL, IDI_APPLICATION);
    wc.hCursor = LoadCursor(NULL, IDC_ARROW);
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1);
    wc.lpszMenuName = MAKEINTRESOURCEA(IDM_MAIN);
    wc.lpszClassName = "Sharp86TestClass";
    ATOM atom = RegisterClassExA(&wc);
    printf("RegisterClassEx: %s\n", atom ? "ok" : "failed");

    HWND hwnd = CreateWindowExA(0, "Sharp86TestClass", title, WS_OVERLAPPEDWINDOW,
                                CW_USEDEFAULT, CW_USEDEFAULT, 640, 300, NULL, NULL, hInst, (LPVOID)7);
    if (!hwnd) { printf("CreateWindow failed: %lu\n", GetLastError()); return 1; }
    ShowWindow(hwnd, show);
    UpdateWindow(hwnd);

    RECT rc; GetClientRect(hwnd, &rc);
    RECT adj = rc; AdjustWindowRect(&adj, WS_OVERLAPPEDWINDOW, TRUE);
    printf("client=%ldx%ld window=%ldx%ld\n", rc.right, rc.bottom, adj.right - adj.left, adj.bottom - adj.top);

    HMENU menu = GetMenu(hwnd);
    char item[32];
    GetMenuStringA(GetSubMenu(menu, 0), IDM_EXIT, item, sizeof item, MF_BYCOMMAND);
    printf("menu: %d top items, File has %d, exit=\"%s\"\n", GetMenuItemCount(menu), GetMenuItemCount(GetSubMenu(menu, 0)), item);

    SetWindowTextW(hwnd, L"Renamed \x00e4");
    char buf[64]; GetWindowTextA(hwnd, buf, sizeof buf);
    printf("title=\"%s\" len=%d\n", buf, GetWindowTextLengthA(hwnd));

    HWND list = GetDlgItem(hwnd, ID_LIST);
    char first[16]; SendMessageA(list, LB_GETTEXT, 0, (LPARAM)first);
    char sel[16]; SendMessageA(list, LB_GETTEXT, SendMessageA(list, LB_GETCURSEL, 0, 0), (LPARAM)sel);
    printf("listbox: count=%d first=%s selected=%s\n", (int)SendMessageA(list, LB_GETCOUNT, 0, 0), first, sel);
    GetDlgItemTextA(hwnd, ID_EDIT, buf, sizeof buf);
    int children = 0; EnumChildWindows(hwnd, CountChild, (LPARAM)&children);
    printf("edit=\"%s\" children=%d\n", buf, children);
    SendMessageA(GetDlgItem(hwnd, ID_BUTTON), BM_CLICK, 0, 0);
    PostMessageA(hwnd, WM_USER + 1, 5, 6);

    HACCEL acc = LoadAcceleratorsA(hInst, MAKEINTRESOURCEA(IDA_MAIN));
    MSG msg;
    while (GetMessageA(&msg, NULL, 0, 0) > 0) {
        if (!TranslateAcceleratorA(hwnd, acc, &msg)) {
            TranslateMessage(&msg);
            DispatchMessageA(&msg);
        }
    }
    printf("message loop ended: wParam=%d IsWindow=%d\n", (int)msg.wParam, IsWindow(hwnd));
    return (int)msg.wParam;
}
