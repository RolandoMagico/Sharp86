/* Exercises the dynamic recompiler: flag-heavy integer loops (results must equal the interpreter's) and
   self-modifying code (a hot function is patched while it is compiled). */
#include <stdio.h>
#include <string.h>
#include <windows.h>
#include <emmintrin.h>

static unsigned __attribute__((noinline)) flags_loop(unsigned n)
{
    unsigned a = 0x12345678, b = 0x9ABCDEF0, c = 0, s = 0;
    for (unsigned i = 0; i < n; i++)
    {
        unsigned long long w = (unsigned long long)a + b + i;  /* ADD/ADC */
        a = (unsigned)w; c += (unsigned)(w >> 32);
        unsigned long long d = (unsigned long long)b - a - (i & 1); /* SUB/SBB */
        b = (unsigned)d ^ (unsigned)(d >> 32);
        if ((int)a < (int)b) s += 3; else s ^= a;               /* signed compare */
        if (a < b) s += 5;                                       /* unsigned compare */
        if ((signed char)a > (signed char)b) s += 7;             /* byte compare */
        s += (a >> (i & 31)) ^ (b << (i & 7)) ^ ((int)b >> 3);  /* shifts */
        s = s * 33 + (unsigned char)(a ^ b);
        if (!(s & 0x10)) s = ~s;
        s -= -(int)(i & 0xF);                                    /* NEG */
    }
    return s ^ c;
}

static int __attribute__((noinline)) byte_regs(int n)
{
    int r = 0;
    for (int i = 0; i < n; i++)
    {
        unsigned x = i * 0x01010101u;
        unsigned char lo = (unsigned char)x, hi = (unsigned char)(x >> 8);
        lo += hi; hi -= lo;
        r += lo * 3 + hi;
        if (lo == hi) r++;
    }
    return r;
}

/* 16-byte SSE moves (aligned and unaligned, memory and register forms), as in the C runtime's memcpy */
static unsigned __attribute__((noinline)) sse_copy(int rounds)
{
    static __attribute__((aligned(16))) unsigned char a[4096 + 64], b[4096 + 64];
    for (int i = 0; i < (int)sizeof a; i++) a[i] = (unsigned char)(i * 7 + 3);
    unsigned s = 0;
    for (int r = 0; r < rounds; r++)
    {
        for (int i = 0; i < 4096; i += 32)
        {
            __m128i x = _mm_load_si128((const __m128i *)(a + i));
            __m128i y = _mm_loadu_si128((const __m128i *)(a + i + 16 + (r & 7)));
            __m128i z = x; /* register move */
            _mm_store_si128((__m128i *)(b + i), y);
            _mm_storeu_si128((__m128i *)(b + i + 16 + (r & 3)), z);
        }
        for (int i = 0; i < 4096; i += 61) s = s * 31 + b[i];
        a[r & 4095] ^= (unsigned char)s;
    }
    return s;
}


/* EFLAGS after INC/DEC, shifts by constants, IMUL and ADC/SBB after different producers (read with PUSHF and
   SETcc): the recompiler computes these inline and must match the interpreter */
#define OP(init, insn) do { unsigned r = v, f; \
    __asm__ volatile (init "\n\t" insn "\n\tpushfl\n\tpopl %1" : "+r"(r), "=r"(f) : "r"(w) : "cc"); \
    s = s * 31 + (r ^ (f & 0x8D5)); } while (0)
#define OPB(init, insn) do { unsigned r = v, f; \
    __asm__ volatile (init "\n\t" insn "\n\tpushfl\n\tpopl %1" : "+q"(r), "=r"(f) : "r"(w) : "cc"); \
    s = s * 31 + (r ^ (f & 0x8D5)); } while (0)
#define SET(init, insn) do { unsigned r = v; unsigned char c1, c2, c3, c4, c5; \
    __asm__ volatile (init "\n\t" insn "\n\tsetc %1\n\tsetz %2\n\tsets %3\n\tsetbe %4\n\tseto %5" \
        : "+r"(r), "=qm"(c1), "=qm"(c2), "=qm"(c3), "=qm"(c4), "=qm"(c5) : "r"(w) : "cc"); \
    s = s * 31 + r + c1 + c2 * 2 + c3 * 4 + c4 * 8 + c5 * 16; } while (0)

static unsigned __attribute__((noinline)) flag_ops(unsigned n)
{
    unsigned s = 0;
    for (unsigned i = 0; i < n; i++)
    {
        unsigned v = i * 0x9E3779B9u ^ (i << 28), w = (i * 0x85EBCA6Bu) >> (i & 15);
        if ((i & 7) == 0) v = 0x7FFFFFFF + (i & 2);   /* INC/DEC overflow, sign change */
        if ((i & 7) == 1) v = (i & 2) ? 0 : 0xFFFFFFFF;
        OP("cmpl %2, %0", "incl %0");
        OP("cmpl %0, %2", "decl %0");
        OP("", "shll $1, %0");
        OP("", "shll $5, %0");
        OP("", "shrl $1, %0");
        OP("", "shrl $3, %0");
        OP("", "sarl $1, %0");
        OP("", "sarl $7, %0");
        OPB("", "shlb $3, %b0");
        OPB("", "sarb $2, %b0");
        OPB("", "shrb $1, %b0");
        OPB("cmpl %2, %0", "incb %b0");
        OPB("cmpl %0, %2", "decb %b0");
        OP("", "imull %2, %0");
        OP("", "imull $12345, %0, %0");
        OP("", "imull $-3, %0, %0");
        OP("", "addl %2, %0\n\tadcl $0, %0");
        OP("", "subl %2, %0\n\tsbbl %2, %0");
        OP("", "andl %2, %0\n\tsbbl $5, %0");
        OP("", "shll $3, %0\n\tadcl %2, %0");
        OP("", "sarl $1, %0\n\tsbbl $0, %0");
        OP("cmpl %2, %0", "incl %0\n\tadcl %2, %0");
        OP("cmpl %0, %2", "decl %0\n\tsbbl $1, %0");
        OP("", "imull %2, %0\n\tadcl $1, %0");
        SET("cmpl %6, %0", "incl %0");
        SET("cmpl %0, %6", "decl %0");
        SET("", "shll $4, %0");
        SET("", "shrl $1, %0");
        SET("", "sarl $9, %0");
        SET("", "imull %6, %0");
    }
    return s;
}

typedef int (*fn_t)(void);

int main(void)
{
    printf("flags %08X\n", flags_loop(200000));
    printf("bytes %d\n", byte_regs(100000));
    printf("sse %08X\n", sse_copy(3000));
    printf("flagops %08X\n", flag_ops(20000));

    /* Self-modifying code: mov eax, imm32 ; ret */
    unsigned char *code = VirtualAlloc(NULL, 4096, MEM_COMMIT | MEM_RESERVE, PAGE_EXECUTE_READWRITE);
    unsigned char tpl[] = { 0xB8, 1, 0, 0, 0, 0xC3 };
    memcpy(code, tpl, sizeof tpl);
    fn_t f = (fn_t)code;
    int sum = 0;
    for (int round = 1; round <= 5; round++)
    {
        for (int i = 0; i < 1000; i++) sum += f();
        *(int *)(code + 1) = round + 1; /* patch the immediate of the compiled function */
    }
    printf("smc %d\n", sum); /* 1000 * (1+2+3+4+5) = 15000 */
    return sum == 15000 ? 0 : 1;
}
