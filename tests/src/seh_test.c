#include <stdio.h>
#include <windows.h>
static DWORD recover;
static EXCEPTION_DISPOSITION __cdecl handler(EXCEPTION_RECORD *rec, void *frame, CONTEXT *ctx, void *disp) {
    printf("SEH-Handler: Code 0x%08lX bei %p, Info[1]=0x%lx\n", rec->ExceptionCode, rec->ExceptionAddress,
           rec->NumberParameters > 1 ? (unsigned long)rec->ExceptionInformation[1] : 0ul);
    if (rec->ExceptionCode == EXCEPTION_ACCESS_VIOLATION) ctx->Eip = recover; /* jump past the faulting instruction */
    return ExceptionContinueExecution;
}
static LONG WINAPI toplevel(EXCEPTION_POINTERS *p) {
    printf("Unhandled-Filter: 0x%08lX -> beende\n", p->ExceptionRecord->ExceptionCode);
    ExitProcess(5);
    return EXCEPTION_EXECUTE_HANDLER;
}
int main(void) {
    struct { void *next; void *h; } reg;
    __asm__ volatile ("movl $1f, %0" : "=m"(recover));
    reg.h = (void*)handler;
    __asm__ volatile ("movl %%fs:0, %%eax; movl %%eax, %0; leal %0, %%eax; movl %%eax, %%fs:0" : "=m"(reg.next) : : "eax");
    *(volatile int*)0 = 1;               /* access violation */
    __asm__ volatile ("1:");
    printf("Weiter nach der Zugriffsverletzung.\n");
    RaiseException(0xE0001234, 0, 0, NULL);
    printf("Weiter nach RaiseException.\n");
    __asm__ volatile ("movl %0, %%eax; movl %%eax, %%fs:0" : : "m"(reg.next) : "eax");
    SetUnhandledExceptionFilter(toplevel);
    volatile int zero = 0;
    printf("%d\n", 10 / zero);
    return 0;
}
