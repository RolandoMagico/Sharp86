#include <windows.h>
void __stdcall start(void) {
    HANDLE out = GetStdHandle(STD_OUTPUT_HANDLE);
    const char msg[] = "Hallo aus einer echten Windows-EXE (ohne C-Runtime)!\n";
    DWORD written;
    WriteFile(out, msg, sizeof(msg) - 1, &written, NULL);
    ExitProcess(42);
}
