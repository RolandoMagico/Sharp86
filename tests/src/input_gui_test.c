/* Interactive input: keyboard and mouse messages, GetAsyncKeyState, a button and an edit control (used with a real window) */
#include <windows.h>
#include <stdio.h>

static HWND edit;

static LRESULT CALLBACK Proc(HWND h, UINT m, WPARAM w, LPARAM l) {
    switch (m) {
    case WM_KEYDOWN: printf("WM_KEYDOWN vk=0x%02X shift=%d\n", (int)w, (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0); fflush(stdout); return 0;
    case WM_LBUTTONDOWN: SetFocus(h); printf("WM_LBUTTONDOWN x=%d y=%d\n", (short)LOWORD(l), (short)HIWORD(l)); fflush(stdout); return 0;
    case WM_RBUTTONUP: printf("WM_RBUTTONUP\n"); fflush(stdout); return 0;
    case WM_COMMAND:
        if (LOWORD(w) == 1 && HIWORD(w) == BN_CLICKED) { printf("button clicked\n"); fflush(stdout); }
        return 0;
    case WM_CLOSE: {
        char text[64]; GetWindowTextA(edit, text, sizeof text);
        printf("edit text: \"%s\"\n", text); fflush(stdout);
        DestroyWindow(h); return 0;
    }
    case WM_DESTROY: PostQuitMessage(0); return 0;
    }
    return DefWindowProcA(h, m, w, l);
}

int main(void) {
    WNDCLASSA wc = {0};
    wc.lpfnWndProc = Proc; wc.hInstance = GetModuleHandleA(NULL); wc.lpszClassName = "InputTest";
    wc.hbrBackground = (HBRUSH)(COLOR_WINDOW + 1); wc.hCursor = LoadCursor(NULL, IDC_ARROW);
    RegisterClassA(&wc);
    HWND h = CreateWindowA("InputTest", "Input test", WS_POPUP | WS_VISIBLE, 0, 0, 400, 300, NULL, NULL, wc.hInstance, NULL);
    CreateWindowA("BUTTON", "Press", WS_CHILD | WS_VISIBLE | BS_PUSHBUTTON, 20, 20, 100, 30, h, (HMENU)1, wc.hInstance, NULL);
    edit = CreateWindowExA(WS_EX_CLIENTEDGE, "EDIT", "", WS_CHILD | WS_VISIBLE | WS_TABSTOP, 20, 70, 200, 24, h, (HMENU)2, wc.hInstance, NULL);
    printf("ready\n"); fflush(stdout);
    MSG msg;
    while (GetMessageA(&msg, NULL, 0, 0) > 0) { TranslateMessage(&msg); DispatchMessageA(&msg); }
    return 0;
}
