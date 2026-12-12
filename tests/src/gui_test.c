#include <windows.h>
#include <stdio.h>
int main(void) {
    int r = MessageBoxA(NULL, "Hallo vom emulierten Windows-Programm!\nGeht es dir gut?", "win32emu", MB_YESNO | MB_ICONQUESTION);
    printf("MessageBox-Ergebnis: %s\n", r == IDYES ? "Ja" : r == IDNO ? "Nein" : "?");
    WritePrivateProfileStringA("Einstellungen", "Farbe", "blau", "test.ini");
    char v[32]; GetPrivateProfileStringA("Einstellungen", "Farbe", "?", v, 32, "test.ini");
    printf("INI: Farbe=%s, Zahl=%u\n", v, GetPrivateProfileIntA("Einstellungen", "Fehlt", 77, "test.ini"));
    wprintf(L"wprintf: %ls %d\n", L"Unicode", 5);
    HANDLE o = GetStdHandle(STD_OUTPUT_HANDLE);
    SetConsoleTextAttribute(o, FOREGROUND_GREEN | FOREGROUND_INTENSITY); printf("gruen"); fflush(stdout);
    SetConsoleTextAttribute(o, 7); printf("\n");
    return 0;
}
