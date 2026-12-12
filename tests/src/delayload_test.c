/* MSVC-style delay-load imports (lld-link /delayload) with a minimal __delayLoadHelper2 that behaves like delayimp.lib:
   LoadLibrary + GetProcAddress at the first call, RaiseException(0xC06D007F) with a DelayLoadInfo if the function is missing. */
#include <stdarg.h>
#include <stddef.h>
typedef struct { unsigned grAttrs, rvaDLLName, rvaHmod, rvaIAT, rvaINT, rvaBoundIAT, rvaUnloadIAT, dwTimeStamp; } ImgDelayDescr;
typedef struct { unsigned cb; const ImgDelayDescr *pidd; void **ppfn; const char *szDll; struct { int fImportByName; const char *szProcName; } dlp;
                 void *hmodCur; void *pfnCur; unsigned dwLastError; } DelayLoadInfo;
extern char __ImageBase;
void* __stdcall LoadLibraryA(const char*);
void* __stdcall GetProcAddress(void*, const char*);
void __stdcall RaiseException(unsigned, unsigned, unsigned, const void*);
int __stdcall WriteFile(void*, const void*, unsigned, unsigned*, void*);
void* __stdcall GetStdHandle(unsigned);
__declspec(noreturn) void __stdcall ExitProcess(unsigned);
int __stdcall MessageBeep(unsigned);
int __stdcall DdeInitializeA(unsigned*, void*, unsigned, unsigned);
int __stdio_common_vsprintf(unsigned long long, char*, size_t, const char*, void*, va_list);

static void print(const char* fmt, ...) { char b[256]; va_list ap; va_start(ap, fmt); int n = __stdio_common_vsprintf(2, b, sizeof b, fmt, 0, ap); va_end(ap); unsigned w; WriteFile(GetStdHandle((unsigned)-11), b, n, &w, 0); }

void* __stdcall __delayLoadHelper2(const ImgDelayDescr *d, void **ppfn) {
    char *base = &__ImageBase;
    const char *dll = base + d->rvaDLLName;
    void **hmod = (void**)(base + d->rvaHmod);
    if (!*hmod) *hmod = LoadLibraryA(dll);
    unsigned index = (unsigned)(ppfn - (void**)(base + d->rvaIAT));
    unsigned entry = ((unsigned*)(base + d->rvaINT))[index];
    const char *name = (entry & 0x80000000) ? (const char*)(entry & 0xFFFF) : base + entry + 2;
    void *f = *hmod ? GetProcAddress(*hmod, name) : 0;
    if (!f) {
        DelayLoadInfo dli = { sizeof dli, d, ppfn, dll, { !(entry & 0x80000000), name }, *hmod, 0, 127 };
        const void *arg = &dli;
        RaiseException(*hmod ? 0xC06D007F : 0xC06D007E, 0, 1, &arg);
    }
    *ppfn = f;
    return f;
}

void mainCRTStartup(void) {
    print("delay-loaded MessageBeep=%d\n", MessageBeep(0));
    unsigned inst = 0;
    DdeInitializeA(&inst, 0, 0, 0);   /* delay-loaded and missing: 0xC06D007F */
    ExitProcess(0);
}
