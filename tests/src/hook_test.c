/* Windows hooks as MFC uses them: WH_CBT subclasses windows in HCBT_CREATEWND; plus WH_CALLWNDPROC, WH_GETMESSAGE, WH_MSGFILTER */
#include <windows.h>
#include <stdio.h>

static HHOOK cbt1, cbt2, callwnd, getmsg, filter;
static int cbtCreate1, cbtCreate2, cbtDestroy, cbtActivate, sawCreateInCallWnd, getMsgCount, filterCount, subclassed;
static WNDPROC original;

static LRESULT CALLBACK Subclass(HWND h, UINT m, WPARAM w, LPARAM l) {
    if (m == WM_NCCREATE || m == WM_CREATE) subclassed++;
    if (m == WM_USER) { printf("subclass saw WM_USER %d\n", (int)w); DestroyWindow(h); return 0; }
    return CallWindowProcA(original, h, m, w, l);
}

static LRESULT CALLBACK Cbt1(int code, WPARAM w, LPARAM l) {   /* installed first, called second */
    if (code == HCBT_CREATEWND) cbtCreate1++;
    return CallNextHookEx(cbt1, code, w, l);
}

static LRESULT CALLBACK Cbt2(int code, WPARAM w, LPARAM l) {   /* installed last, called first: subclasses like MFC */
    if (code == HCBT_CREATEWND) {
        cbtCreate2++;
        original = (WNDPROC)SetWindowLongA((HWND)w, GWL_WNDPROC, (LONG)(LONG_PTR)Subclass);
    }
    if (code == HCBT_DESTROYWND) cbtDestroy++;
    if (code == HCBT_ACTIVATE) cbtActivate++;
    return CallNextHookEx(cbt2, code, w, l);
}

static LRESULT CALLBACK CallWnd(int code, WPARAM w, LPARAM l) {
    CWPSTRUCT *c = (CWPSTRUCT*)l;
    if (c->message == WM_CREATE) sawCreateInCallWnd++;
    return CallNextHookEx(callwnd, code, w, l);
}

static LRESULT CALLBACK GetMsg(int code, WPARAM w, LPARAM l) {
    MSG *m = (MSG*)l;
    if (m->message == WM_USER) { getMsgCount++; m->wParam = 99; }   /* hooks may modify the message */
    return CallNextHookEx(getmsg, code, w, l);
}

static LRESULT CALLBACK Filter(int code, WPARAM w, LPARAM l) { filterCount++; return CallNextHookEx(filter, code, w, l); }

int main(void) {
    DWORD tid = GetCurrentThreadId();
    cbt1 = SetWindowsHookExA(WH_CBT, Cbt1, NULL, tid);
    cbt2 = SetWindowsHookExA(WH_CBT, Cbt2, NULL, tid);
    callwnd = SetWindowsHookExA(WH_CALLWNDPROC, CallWnd, NULL, tid);
    getmsg = SetWindowsHookExA(WH_GETMESSAGE, GetMsg, NULL, tid);
    filter = SetWindowsHookExA(WH_MSGFILTER, Filter, NULL, tid);
    printf("hooks installed: %d\n", cbt1 && cbt2 && callwnd && getmsg && filter);

    WNDCLASSA wc = {0};
    wc.lpfnWndProc = DefWindowProcA;
    wc.hInstance = GetModuleHandleA(NULL);
    wc.lpszClassName = "HookTest";
    RegisterClassA(&wc);
    HWND hwnd = CreateWindowA("HookTest", "hooked", WS_OVERLAPPEDWINDOW | WS_VISIBLE, 0, 0, 300, 200, NULL, NULL, wc.hInstance, NULL);
    printf("cbt create: first=%d second=%d subclassed msgs=%d callwnd WM_CREATE=%d activate=%d\n",
           cbtCreate2, cbtCreate1, subclassed, sawCreateInCallWnd, cbtActivate > 0);

    MSG msg = {0};
    msg.message = WM_USER;
    BOOL filtered = CallMsgFilterA(&msg, 0);
    printf("CallMsgFilter=%d filterCount=%d\n", filtered, filterCount);

    PostMessageA(hwnd, WM_USER, 1, 0);
    while (IsWindow(hwnd) && GetMessageA(&msg, NULL, 0, 0) > 0) DispatchMessageA(&msg);
    printf("getmsg hook=%d destroy=%d\n", getMsgCount, cbtDestroy);

    BOOL unhooked = UnhookWindowsHookEx(cbt2) && UnhookWindowsHookEx(cbt1) && UnhookWindowsHookEx(callwnd)
                    && UnhookWindowsHookEx(getmsg) && UnhookWindowsHookEx(filter);
    BOOL again = UnhookWindowsHookEx(cbt1);
    printf("unhook=%d again=%d\n", unhooked, again);
    CreateWindowA("HookTest", "plain", WS_OVERLAPPEDWINDOW, 0, 0, 100, 100, NULL, NULL, wc.hInstance, NULL);
    printf("after unhook: cbt calls=%d\n", cbtCreate1 + cbtCreate2);
    return 0;
}
