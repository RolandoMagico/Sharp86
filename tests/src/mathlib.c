#include <windows.h>
static int calls;
__declspec(dllexport) int __stdcall Addiere(int a, int b) { calls++; return a + b; }
__declspec(dllexport) int Aufrufe(void) { return calls; }
BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID r) { if (reason == DLL_PROCESS_ATTACH) calls = 100; return TRUE; }
