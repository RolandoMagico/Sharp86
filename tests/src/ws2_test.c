/* WinSock 2 (ws2_32.dll): name resolution without network, address conversion, events, failing sockets */
#include <winsock2.h>
#include <ws2tcpip.h>
#include <stdio.h>

int main(void) {
    WSADATA wsa;
    int r = WSAStartup(MAKEWORD(2, 2), &wsa);
    printf("WSAStartup=%d version=%d.%d\n", r, LOBYTE(wsa.wVersion), HIBYTE(wsa.wVersion));

    struct addrinfo hints = {0}, *res = NULL, *p;
    hints.ai_family = AF_INET; hints.ai_socktype = SOCK_STREAM;
    r = getaddrinfo("localhost", "http", &hints, &res);
    char ip[64]; int n = 0;
    for (p = res; p; p = p->ai_next) n++;
    struct sockaddr_in *sin = (struct sockaddr_in*)res->ai_addr;
    inet_ntop(AF_INET, &sin->sin_addr, ip, sizeof ip);
    printf("getaddrinfo(localhost,http)=%d entries=%d addr=%s port=%d\n", r, n, ip, ntohs(sin->sin_port));
    char host[64], serv[16];
    int g = getnameinfo(res->ai_addr, (int)res->ai_addrlen, host, sizeof host, serv, sizeof serv, 0);
    printf("getnameinfo=%d host=%s serv=%s\n", g, host, serv);
    freeaddrinfo(res);
    int e = getaddrinfo("example.com", "80", &hints, &res);
    printf("getaddrinfo(example.com)=%d\n", e);

    struct in6_addr a6; char buf6[64];
    int pt = inet_pton(AF_INET6, "fe80::1:2", &a6);
    printf("inet_pton v6=%d ntop=%s bad=%d\n", pt, inet_ntop(AF_INET6, &a6, buf6, sizeof buf6), inet_pton(AF_INET, "1.2.3", &a6));

    struct sockaddr_in sa; int salen = sizeof sa;
    int s2a = WSAStringToAddressA("10.1.2.3:8080", AF_INET, NULL, (struct sockaddr*)&sa, &salen);
    char text[64]; DWORD tlen = sizeof text;
    int a2s = WSAAddressToStringA((struct sockaddr*)&sa, salen, NULL, text, &tlen);
    printf("WSAStringToAddress=%d WSAAddressToString=%d text=%s\n", s2a, a2s, text);

    struct hostent *h = gethostbyname("localhost");
    struct servent *sv = getservbyname("https", "tcp");
    struct protoent *pe = getprotobyname("udp");
    printf("gethostbyname=%s getservbyname=%d getprotobyname=%d\n", h ? inet_ntoa(*(struct in_addr*)h->h_addr_list[0]) : "NULL",
           sv ? ntohs(sv->s_port) : -1, pe ? pe->p_proto : -1);

    SOCKET s = WSASocketA(AF_INET, SOCK_STREAM, IPPROTO_TCP, NULL, 0, 0);
    int err = WSAGetLastError();
    printf("WSASocket=%s error=%d\n", s == INVALID_SOCKET ? "INVALID_SOCKET" : "?", err);

    WSAEVENT ev[2] = { WSACreateEvent(), WSACreateEvent() };
    DWORD w1 = WSAWaitForMultipleEvents(2, ev, FALSE, 50, FALSE);
    WSASetEvent(ev[1]);
    DWORD w2 = WSAWaitForMultipleEvents(2, ev, FALSE, 50, FALSE);
    DWORD w3 = WSAWaitForMultipleEvents(2, ev, FALSE, 0, FALSE);   /* manual reset: still signaled */
    printf("events: timeout=%lu signaled=%lu still=%lu close=%d\n", w1, w2, w3, WSACloseEvent(ev[0]) && WSACloseEvent(ev[1]));

    WSAPOLLFD pfd = { 1234, POLLRDNORM, 0 };
    int pr = WSAPoll(&pfd, 1, 0);
    printf("WSAPoll=%d revents=0x%X cleanup=%d\n", pr, pfd.revents, WSACleanup());
    return 0;
}
