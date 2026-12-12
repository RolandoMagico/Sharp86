#include <stdarg.h>
#include <stddef.h>
int __stdcall WriteFile(void*, const void*, unsigned, unsigned*, void*);
void* __stdcall GetStdHandle(unsigned);
__declspec(noreturn) void __stdcall ExitProcess(unsigned);
int __stdio_common_vsprintf(unsigned long long, char*, size_t, const char*, void*, va_list);
unsigned __security_cookie = 0xBB40E64E;
static void print(const char* fmt, ...) {
    char buf[256]; va_list ap; va_start(ap, fmt);
    int n = __stdio_common_vsprintf(2, buf, sizeof buf, fmt, 0, ap);
    va_end(ap); unsigned w; WriteFile(GetStdHandle((unsigned)-11), buf, n, &w, 0);
}
static int filter(unsigned code) { print("  Filter sieht Code 0x%08X\n", code); return code == 0xC0000005 ? 1 : 0; }
__declspec(noinline) static void write_null(void) { *(volatile int*)0 = 5; }
__declspec(noinline) static int divide_impl(int a, int b) { return a / b; }
static int (*volatile divide)(int, int) = divide_impl;
__declspec(noinline) static void crash(void) { __try { write_null(); } __finally { print("  __finally in crash()\n"); } }
void mainCRTStartup(void) {
    __try { crash(); print("FEHLER: nicht erreicht\n"); }
    __except (filter(_exception_code())) { print("__except: Zugriffsverletzung abgefangen\n"); }
    volatile int zero = 0; int r = 0;
    __try { __try { r = divide(10, zero); } __finally { print("  inneres __finally\n"); } }
    __except (1) { print("__except: Division durch 0 abgefangen\n"); }
    ExitProcess(r);
}
