/* CPU benchmark for the interpreter: integer loops, memory, calls, branches, string ops, x87.
   Prints a checksum per part (must not change between Sharp86 versions) and the time per part.
   Usage: cpu_bench.exe [scale]   (default scale 1) */
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <windows.h>

static unsigned buf[65536];
static unsigned char bytes[1 << 18];

static unsigned __attribute__((noinline)) mix(unsigned a, unsigned b) { return (a ^ (b << 5)) + (b >> 3) - a * 7; }

static unsigned part_alu(int n)
{
    unsigned a = 1, b = 2, c = 3;
    for (int i = 0; i < n; i++)
    {
        a += b ^ i; b -= c | i; c = (c << 3) ^ (a >> 2);
        if ((int)a < (int)b) a ^= 0x5A5A5A5A; else b += 17;
        c = c * 2654435761u + (a > c);
    }
    return a ^ b ^ c;
}

static unsigned part_mem(int n)
{
    unsigned s = 0;
    for (int r = 0; r < n; r++)
    {
        for (int i = 0; i < 65536; i++) buf[i] = buf[i] + i + s;
        for (int i = 0; i < 65536; i += 7) s += buf[i];
    }
    return s;
}

static unsigned part_calls(int n)
{
    unsigned s = 0;
    for (int i = 0; i < n; i++) s = mix(s, i);
    return s;
}

static int cmp(const void *a, const void *b) { unsigned x = *(const unsigned *)a, y = *(const unsigned *)b; return x < y ? -1 : x > y; }

static unsigned part_sort(int n)
{
    unsigned s = 0, seed = 12345;
    for (int r = 0; r < n; r++)
    {
        for (int i = 0; i < 20000; i++) { seed = seed * 1103515245 + 12345; buf[i] = seed >> 8; }
        qsort(buf, 20000, sizeof(unsigned), cmp);
        s += buf[0] + buf[10000] + buf[19999];
    }
    return s;
}

static unsigned part_bytes(int n)
{
    unsigned s = 0;
    for (int r = 0; r < n; r++)
    {
        memset(bytes, r, sizeof bytes / 2);
        memcpy(bytes + sizeof bytes / 2, bytes, sizeof bytes / 2);
        for (int i = 0; i < (int)sizeof bytes; i += 3) { bytes[i] = (unsigned char)(bytes[i] * 3 + i); s += bytes[i]; }
        s += (unsigned)strlen((char *)bytes + 1000);
    }
    return s;
}

static unsigned part_fpu(int n)
{
    double x = 0.5, y = 1.0;
    for (int i = 0; i < n; i++) { x = x * 1.000001 + y / (i + 1); if (x > 1000.0) x -= 999.0; y = y * 0.99999 + 0.00001; }
    return (unsigned)(x * 1000000.0);
}

int main(int argc, char **argv)
{
    int scale = argc > 1 ? atoi(argv[1]) : 1;
    if (scale <= 0) scale = 1;
    struct { const char *name; unsigned (*fn)(int); int n; } parts[] = {
        { "alu", part_alu, 3000000 }, { "mem", part_mem, 20 }, { "calls", part_calls, 2000000 },
        { "sort", part_sort, 3 }, { "bytes", part_bytes, 10 }, { "fpu", part_fpu, 1000000 },
    };
    DWORD total = 0;
    unsigned all = 0;
    for (int i = 0; i < 6; i++)
    {
        DWORD t = GetTickCount();
        unsigned r = parts[i].fn(parts[i].n * scale);
        t = GetTickCount() - t; total += t; all = all * 31 + r;
        printf("%-6s %08X %6lu ms\n", parts[i].name, r, (unsigned long)t);
    }
    printf("total  %08X %6lu ms\n", all, (unsigned long)total);
    return 0;
}
