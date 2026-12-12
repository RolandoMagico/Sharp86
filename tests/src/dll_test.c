#include <stdio.h>
#include <windows.h>
__declspec(dllimport) int __stdcall Addiere(int, int);
__declspec(dllimport) int Aufrufe(void);
typedef int (__stdcall *AddFn)(int, int);
int main(void) {
    printf("Addiere(2,3)=%d, Aufrufe=%d\n", Addiere(2, 3), Aufrufe());
    HMODULE m = LoadLibraryA("mathlib.dll");
    AddFn f = (AddFn)GetProcAddress(m, "Addiere@8");
    if (!f) f = (AddFn)GetProcAddress(m, "Addiere");
    printf("per GetProcAddress: %d, Aufrufe=%d\n", f ? f(40, 2) : -1, Aufrufe());
    printf("GetProcAddress(kernel32, \"GetTickCount\") %s\n", GetProcAddress(GetModuleHandleA("kernel32.dll"), "GetTickCount") ? "ok" : "FEHLER");
    return 0;
}
