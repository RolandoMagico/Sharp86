#include <stdio.h>
#include <emmintrin.h>
#include <math.h>
int main(void) {
    double a[8], s = 0; float f[8];
    for (int i = 0; i < 8; i++) { a[i] = i * 1.5; f[i] = i * 0.25f; }
    for (int i = 0; i < 8; i++) s += sqrt(a[i]) * f[i];
    __m128i x = _mm_set_epi32(4, 3, 2, 1), y = _mm_set1_epi32(10);
    __m128i z = _mm_add_epi32(_mm_mullo_epi16(x, y), x);
    int out[4]; _mm_storeu_si128((__m128i*)out, z);
    __m128d d = _mm_div_pd(_mm_set_pd(9.0, 1.0), _mm_set_pd(3.0, 4.0));
    double dd[2]; _mm_storeu_pd(dd, d);
    printf("SSE2: s=%.6f ints=%d,%d,%d,%d pd=%.3f,%.3f (int)%d\n", s, out[0], out[1], out[2], out[3], dd[0], dd[1], (int)(s * 100));
    return 0;
}
