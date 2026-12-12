#include <stdio.h>
#include <string.h>
#include <windows.h>
int main(void) {
    char name[64]; int alter;
    printf("Wie heisst du? "); fflush(stdout);
    if (!fgets(name, sizeof name, stdin)) return 1;
    name[strcspn(name, "\r\n")] = 0;
    printf("Alter? ");
    if (scanf("%d", &alter) != 1) return 2;
    printf("Hallo %s, in 10 Jahren bist du %d.\n", name, alter + 10);
    DWORD inst = 0; DdeInitializeA(&inst, NULL, 0, 0);  /* DDE: not implemented */
    return 0;
}
