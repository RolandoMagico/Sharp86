/* Persistent registry: values imported with --reg and values written by the program survive a restart */
#include <windows.h>
#include <stdio.h>
int main(void) {
    HKEY k;
    DWORD type, v = 0, size = sizeof v, runs = 0;
    char name[64]; DWORD nsize = sizeof name;
    RegCreateKeyExA(HKEY_CURRENT_USER, "Software\\Team17SoftwareLTD\\WormsArmageddon\\Options", 0, NULL, 0, KEY_ALL_ACCESS, NULL, &k, NULL);
    LONG r1 = RegQueryValueExA(k, "Renderer", NULL, &type, (BYTE*)&v, &size);
    LONG r2 = RegQueryValueExA(k, "Name", NULL, NULL, (BYTE*)name, &nsize);
    size = sizeof runs;
    RegQueryValueExA(k, "Runs", NULL, NULL, (BYTE*)&runs, &size);
    runs++;
    RegSetValueExA(k, "Runs", 0, REG_DWORD, (BYTE*)&runs, sizeof runs);
    RegCloseKey(k);
    printf("renderer=%ld/%lu type=%lu name=%ld \"%s\" runs=%lu\n", r1, v, type, r2, r2 == 0 ? name : "", runs);
    return 0;
}
