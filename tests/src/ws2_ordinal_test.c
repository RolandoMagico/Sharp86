/* ws2_32 imported by ordinal only: 10/11/12 are ioctlsocket/inet_addr/inet_ntoa (differs from wsock32) */
#include <stdarg.h>
#include <stddef.h>
typedef struct { unsigned short v, hv; char desc[257], status[129]; unsigned short ms, mu; char* vi; } WSADATA;
int __stdcall WSAStartup(unsigned short, WSADATA*);
int __stdcall WSACleanup(void);
int __stdcall WSAGetLastError(void);
int __stdcall ioctlsocket(unsigned, long, unsigned long*);
unsigned long __stdcall inet_addr(const char*);
char* __stdcall inet_ntoa(unsigned long);
int __stdcall WriteFile(void*, const void*, unsigned, unsigned*, void*);
void* __stdcall GetStdHandle(unsigned);
__declspec(noreturn) void __stdcall ExitProcess(unsigned);
int __stdio_common_vsprintf(unsigned long long, char*, size_t, const char*, void*, va_list);
static void print(const char* fmt, ...) { char b[256]; va_list ap; va_start(ap, fmt); int n = __stdio_common_vsprintf(2, b, sizeof b, fmt, 0, ap); va_end(ap); unsigned w; WriteFile(GetStdHandle((unsigned)-11), b, n, &w, 0); }
void mainCRTStartup(void) {
    WSADATA d;
    int r = WSAStartup(0x0202, &d);
    unsigned long arg = 1;
    int io = ioctlsocket(5, 0x8004667E, &arg);
    int err = WSAGetLastError();
    char* ntoa = inet_ntoa(inet_addr("192.168.0.7"));
    print("ws2 ordinals: WSAStartup=%d ioctlsocket=%d err=%d ntoa=%s cleanup=%d\n", r, io, err, ntoa, WSACleanup());
    ExitProcess(0);
}
