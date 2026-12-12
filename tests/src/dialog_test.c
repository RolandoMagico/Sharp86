/* Dialog boxes from resources: modal (DIALOGEX and DIALOG templates), modeless, DefDlgProc behaviour */
#include <windows.h>
#include <stdio.h>
#define IDD_ABOUT 101
#define IDD_AUTO 102
#define IDD_MODELESS 103
#define IDC_NAME 1001
#define IDC_CHECK 1002

static INT_PTR CALLBACK AboutProc(HWND dlg, UINT msg, WPARAM wp, LPARAM lp) {
    switch (msg) {
    case WM_INITDIALOG: {
        SetDlgItemTextA(dlg, IDC_NAME, "Sharp86 user");
        CheckDlgButton(dlg, IDC_CHECK, BST_CHECKED);
        char name[32]; GetDlgItemTextA(dlg, IDC_NAME, name, sizeof name);
        char title[32]; GetWindowTextA(dlg, title, sizeof title);
        RECT rc; GetClientRect(dlg, &rc);
        printf("about: init lParam=%d title=\"%s\" name=\"%s\" checked=%d controls=%s client=%ldx%ld\n", (int)lp, title, name,
               IsDlgButtonChecked(dlg, IDC_CHECK), GetDlgItem(dlg, IDOK) && GetDlgItem(dlg, IDCANCEL) ? "ok" : "missing", rc.right, rc.bottom);
        return TRUE;
    }
    case WM_COMMAND:
        if (LOWORD(wp) == IDOK || LOWORD(wp) == IDCANCEL) {
            printf("about: WM_COMMAND %s\n", LOWORD(wp) == IDOK ? "IDOK" : "IDCANCEL");
            EndDialog(dlg, LOWORD(wp));
            return TRUE;
        }
        break;
    }
    return FALSE;
}

static INT_PTR CALLBACK AutoProc(HWND dlg, UINT msg, WPARAM wp, LPARAM lp) {
    if (msg == WM_INITDIALOG) { PostMessageA(dlg, WM_COMMAND, IDOK, 0); return TRUE; }
    if (msg == WM_COMMAND && LOWORD(wp) == IDOK) { EndDialog(dlg, 77); return TRUE; }
    return FALSE;
}

static INT_PTR CALLBACK ModelessProc(HWND dlg, UINT msg, WPARAM wp, LPARAM lp) { return msg == WM_INITDIALOG; }

int main(void) {
    HINSTANCE inst = GetModuleHandleA(NULL);
    INT_PTR r1 = DialogBoxParamA(inst, MAKEINTRESOURCEA(IDD_AUTO), NULL, AutoProc, 0);
    printf("auto dialog returned %d\n", (int)r1);

    HWND ml = CreateDialogParamA(inst, MAKEINTRESOURCEA(IDD_MODELESS), NULL, ModelessProc, 0);
    char text[32]; GetWindowTextA(GetWindow(ml, GW_CHILD), text, sizeof text);
    printf("modeless: visible=%d text=\"%s\"\n", IsWindowVisible(ml), text);
    DestroyWindow(ml);
    printf("modeless destroyed: IsWindow=%d\n", IsWindow(ml));

    INT_PTR r2 = DialogBoxParamA(inst, MAKEINTRESOURCEA(IDD_ABOUT), NULL, AboutProc, 1234);
    printf("about dialog returned %d\n", (int)r2);
    INT_PTR r3 = DialogBoxParamA(inst, MAKEINTRESOURCEA(999), NULL, AboutProc, 0);
    printf("missing dialog returned %d error=%lu\n", (int)r3, GetLastError());
    return 0;
}
