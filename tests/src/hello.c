#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <windows.h>

static int cmp(const void *a, const void *b) { return *(const int*)a - *(const int*)b; }

int main(int argc, char **argv) {
    printf("Hallo Welt aus Windows! argc=%d argv[0]=%s\n", argc, argv[0]);
    for (int i = 1; i < argc; i++) printf("  arg %d: '%s'\n", i, argv[i]);
    printf("Ganzzahlen: %d %5d|%-5d| %05d %x %X %o %u %lld\n", 42, 7, 7, 42, 255, 255, 8, 3000000000u, 1234567890123LL);
    printf("Gleitkomma: %f %.3f %e %g %g %10.2f\n", 3.14159265, 2.0/3.0, 12345.678, 0.0001, 1e20, -1.5);
    printf("sqrt(2)=%.10f sin(1)=%.6f pow(2,10)=%.0f\n", sqrt(2.0), sin(1.0), pow(2, 10));
    int arr[] = {5, 3, 9, 1, 7, 2};
    qsort(arr, 6, sizeof(int), cmp);
    printf("qsort: "); for (int i = 0; i < 6; i++) printf("%d ", arr[i]); printf("\n");
    char *s = malloc(64); strcpy(s, "Dynamischer"); strcat(s, " Speicher"); printf("%s (%u Bytes)\n", s, (unsigned)strlen(s)); free(s);
    char buf[100]; sprintf(buf, "%s-%04d", "ID", 17); printf("sprintf: %s\n", buf);
    int a, b; char w[20]; sscanf("10 20 wort", "%d %d %s", &a, &b, w); printf("sscanf: %d+%d=%d %s\n", a, b, a+b, w);
    char cwd[MAX_PATH]; GetCurrentDirectoryA(MAX_PATH, cwd); printf("Aktuelles Verzeichnis: %s\n", cwd);
    SYSTEMTIME st; GetLocalTime(&st); printf("Jahr laut GetLocalTime: %d\n", st.wYear);
    OSVERSIONINFOA vi = { sizeof(vi) }; GetVersionExA(&vi); printf("Windows-Version: %lu.%lu\n", vi.dwMajorVersion, vi.dwMinorVersion);
    return 7;
}
