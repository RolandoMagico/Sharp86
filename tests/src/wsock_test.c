/* WinSock (wsock32.dll) stubs: start-up, conversions and failing network calls */
#include <winsock.h>
#include <stdio.h>
#include <string.h>
int main(void) {
    WSADATA wsa;
    int r = WSAStartup(MAKEWORD(1, 1), &wsa);
    printf("WSAStartup=%d version=%d.%d desc='%s'\n", r, LOBYTE(wsa.wVersion), HIBYTE(wsa.wVersion), wsa.szDescription);
    char host[256];
    int g = gethostname(host, sizeof host);
    printf("gethostname=%d len_ok=%d\n", g, (int)strlen(host) > 0);
    unsigned long a = inet_addr("192.168.1.20");
    struct in_addr in; in.s_addr = a;
    printf("inet_addr=0x%08lX inet_ntoa=%s htons(80)=0x%04X ntohl=0x%08lX bad=0x%08lX\n",
           a, inet_ntoa(in), htons(80), ntohl(a), inet_addr("300.1.1.1"));
    SOCKET s = socket(AF_INET, SOCK_STREAM, 0);
    printf("socket=%s error=%d\n", s == INVALID_SOCKET ? "INVALID_SOCKET" : "?", WSAGetLastError());
    struct hostent *h = gethostbyname("example.com");
    printf("gethostbyname=%s error=%d\n", h ? "?" : "NULL", WSAGetLastError());
    printf("WSACleanup=%d\n", WSACleanup());
    return 0;
}
