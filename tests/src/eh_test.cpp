// MSVC ABI C++ exceptions (Clang in MSVC mode emits the same tables as cl.exe)
#include <stdarg.h>
#include <stddef.h>
extern "C" {
    int __stdcall WriteFile(void*, const void*, unsigned, unsigned*, void*);
    void* __stdcall GetStdHandle(unsigned);
    __declspec(noreturn) void __stdcall ExitProcess(unsigned);
    int __stdio_common_vsprintf(unsigned long long, char*, size_t, const char*, void*, va_list);
    void* malloc(size_t); void free(void*);
    int _fltused = 0x9875;
}
__asm__(".data\n.globl \"??_7type_info@@6B@\"\n\"??_7type_info@@6B@\": .long 0\n.text\n");
void* operator new(size_t n) { return malloc(n); }
void operator delete(void* p) noexcept { free(p); }
void operator delete(void* p, size_t) noexcept { free(p); }

static void print(const char* fmt, ...) {
    char buf[512]; va_list ap; va_start(ap, fmt);
    int n = __stdio_common_vsprintf(2, buf, sizeof buf, fmt, nullptr, ap);
    va_end(ap); unsigned w; WriteFile(GetStdHandle((unsigned)-11), buf, n, &w, nullptr);
}

static int live = 0;
struct Guard { const char* n; Guard(const char* n) : n(n) { live++; } ~Guard() { live--; print("  ~Guard(%s)\n", n); } };
struct Base { virtual ~Base() {} virtual const char* what() const { return "Base"; } };
struct Derived : Base { int code; Derived(int c) : code(c) {} Derived(const Derived& o) : Base(o), code(o.code) { print("  Copy-Ctor Derived(%d)\n", code); } const char* what() const override { return "Derived"; } };

__declspec(noinline) void thrower(int kind) {
    Guard g("thrower");
    if (kind == 1) throw 42;
    if (kind == 2) throw Derived(7);
    if (kind == 3) throw "C-String";
    if (kind == 4) throw 3.5;
}

__declspec(noinline) int level2(int kind) { Guard g("level2"); thrower(kind); return 0; }

int main() {
    for (int k = 1; k <= 4; k++) {
        try {
            Guard outer("main");
            level2(k);
        }
        catch (int v) { print("catch(int) = %d\n", v); }
        catch (const Base& b) { print("catch(Base&) -> %s\n", b.what()); }
        catch (const char* s) { print("catch(const char*) = %s\n", s); }
        catch (...) { print("catch(...)\n"); }
    }
    try {
        try { thrower(1); }
        catch (int v) { print("innen gefangen %d, werfe weiter\n", v); throw; }
    } catch (int v) { print("aussen erneut gefangen %d\n", v); }
    try { try { thrower(2); } catch (Derived d) { print("per Wert: code=%d\n", d.code); throw 99; } }
    catch (int v) { print("neue Ausnahme aus catch: %d\n", v); }
    print("Lebende Guards: %d (erwartet 0)\n", live);
    return 0;
}
extern "C" void mainCRTStartup() { ExitProcess(main()); }
