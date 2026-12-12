#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <setjmp.h>
#include <time.h>
#include <windows.h>

static jmp_buf jb;
static void deep(int n) { if (n == 0) longjmp(jb, 99); deep(n - 1); }

static DWORD WINAPI worker(LPVOID p) { int *x = (int*)p; for (int i = 0; i < 1000; i++) *x += i; return 123; }

static volatile double sink;
int main(void) {
    /* Files */
    FILE *f = fopen("test_out.txt", "w");
    fprintf(f, "Zeile 1\nZeile 2 mit Zahl %d\n", 4711);
    fclose(f);
    f = fopen("test_out.txt", "r");
    char line[100]; int n = 0;
    while (fgets(line, sizeof line, f)) printf("gelesen[%d]: %s", ++n, line);
    fseek(f, 0, SEEK_END); printf("Dateigroesse: %ld\n", ftell(f));
    fclose(f);
    HANDLE h = CreateFileA("test_out.txt", GENERIC_READ, 0, NULL, OPEN_EXISTING, 0, NULL);
    printf("CreateFile: %s, Groesse %lu\n", h != INVALID_HANDLE_VALUE ? "ok" : "FEHLER", GetFileSize(h, NULL));
    CloseHandle(h);
    remove("test_out.txt");
    printf("nach remove: fopen=%p\n", (void*)fopen("test_out.txt", "r"));

    /* setjmp/longjmp */
    int r = setjmp(jb);
    if (r == 0) { deep(5); printf("FEHLER\n"); }
    else printf("longjmp zurueck mit %d\n", r);

    /* Thread */
    int acc = 0; DWORD tid;
    HANDLE th = CreateThread(NULL, 0, worker, &acc, 0, &tid);
    WaitForSingleObject(th, INFINITE);
    DWORD code; GetExitCodeThread(th, &code);
    printf("Thread fertig: summe=%d exitcode=%lu\n", acc, code);

    /* Environment, time */
    SetEnvironmentVariableA("MEINVAR", "wert123");
    char env[64]; GetEnvironmentVariableA("MEINVAR", env, 64);
    printf("Umgebungsvariable: %s, getenv(OS)=%s\n", env, getenv("OS"));
    time_t t = time(NULL); struct tm *tm = localtime(&t);
    char tb[64]; strftime(tb, sizeof tb, "%Y-%m-%d", tm); printf("Datum ok: %d\n", (int)strlen(tb) == 10);

    /* Heap APIs */
    HANDLE heap = HeapCreate(0, 0, 0);
    char *p = HeapAlloc(heap, HEAP_ZERO_MEMORY, 1000);
    p = HeapReAlloc(heap, 0, p, 5000);
    printf("HeapSize: %lu\n", (unsigned long)HeapSize(heap, 0, p));
    HeapFree(heap, 0, p);
    void *v = VirtualAlloc(NULL, 1 << 20, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
    memset(v, 0xAB, 1 << 20);
    MEMORY_BASIC_INFORMATION mbi; VirtualQuery(v, &mbi, sizeof mbi);
    printf("VirtualAlloc: RegionSize=0x%lx State=0x%lx\n", (unsigned long)mbi.RegionSize, mbi.State);
    VirtualFree(v, 0, MEM_RELEASE);

    /* Code pages */
    wchar_t wbuf[32]; MultiByteToWideChar(CP_ACP, 0, "Gr\xFC\xDF" "e", -1, wbuf, 32);
    char back[32]; WideCharToMultiByte(CP_UTF8, 0, wbuf, -1, back, 32, NULL, NULL);
    printf("UTF-8 ueber Win-API: %s (wcslen %u)\n", back, (unsigned)wcslen(wbuf));

    /* Benchmark: prime numbers */
    DWORD t0 = GetTickCount();
    int count = 0;
    for (int i = 2; i < 200000; i++) { int prim = 1; for (int d = 2; d * d <= i; d++) if (i % d == 0) { prim = 0; break; } count += prim; }
    double x = 0; for (int i = 1; i < 200000; i++) x += 1.0 / ((double)i * i);
    printf("Primzahlen < 200000: %d, Basel-Summe: %.9f (%lu ms)\n", count, x, GetTickCount() - t0);
    return 0;
}
