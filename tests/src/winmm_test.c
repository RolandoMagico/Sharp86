/* winmm.dll: timers, waveOut (function and event callbacks), PlaySound, mmio, stubs */
#include <windows.h>
#include <mmsystem.h>
#include <stdio.h>
#include <string.h>

static volatile LONG ticks, done_count, opened, closed;

static void CALLBACK on_timer(UINT id, UINT msg, DWORD_PTR user, DWORD_PTR a, DWORD_PTR b) { InterlockedIncrement(&ticks); }

static void CALLBACK on_wave(HWAVEOUT h, UINT msg, DWORD_PTR inst, DWORD_PTR p1, DWORD_PTR p2) {
    if (msg == WOM_OPEN) opened++;
    if (msg == WOM_DONE) done_count++;
    if (msg == WOM_CLOSE) closed++;
}

int main(void) {
    /* --- time --- */
    TIMECAPS tc; timeGetDevCaps(&tc, sizeof tc);
    printf("timeBeginPeriod=%u caps=%u..%u\n", timeBeginPeriod(1), tc.wPeriodMin, tc.wPeriodMax);
    DWORD t0 = timeGetTime();
    UINT id = timeSetEvent(10, 1, on_timer, 0, TIME_PERIODIC);
    Sleep(120);
    timeKillEvent(id);
    LONG got = ticks;
    printf("periodic timer: id=%u ticks_ok=%d elapsed_ok=%d\n", id, got >= 8 && got <= 14, timeGetTime() - t0 >= 115);
    /* busy loop without Sleep: callbacks must still arrive */
    ticks = 0; id = timeSetEvent(5, 1, on_timer, 0, TIME_ONESHOT);
    DWORD start = timeGetTime(); while (ticks == 0 && timeGetTime() - start < 1000) { }
    printf("one-shot timer in busy loop: fired=%ld\n", ticks);

    /* --- waveOut with function callback --- */
    WAVEFORMATEX wf = { WAVE_FORMAT_PCM, 1, 22050, 44100, 2, 16, 0 };
    HWAVEOUT wo;
    printf("devices=%u query=%u\n", waveOutGetNumDevs(), waveOutOpen(NULL, WAVE_MAPPER, &wf, 0, 0, WAVE_FORMAT_QUERY));
    MMRESULT r = waveOutOpen(&wo, WAVE_MAPPER, &wf, (DWORD_PTR)on_wave, 0, CALLBACK_FUNCTION);
    static short pcm[2][2205];   /* 2 x 0.1 s */
    for (int i = 0; i < 2205; i++) pcm[0][i] = pcm[1][i] = (short)((i % 50) * 600 - 15000);
    WAVEHDR hdr[2]; memset(hdr, 0, sizeof hdr);
    t0 = timeGetTime();
    for (int i = 0; i < 2; i++) {
        hdr[i].lpData = (LPSTR)pcm[i]; hdr[i].dwBufferLength = sizeof pcm[i];
        waveOutPrepareHeader(wo, &hdr[i], sizeof(WAVEHDR));
        waveOutWrite(wo, &hdr[i], sizeof(WAVEHDR));
    }
    printf("close while playing=%u (33 expected)\n", waveOutClose(wo));
    while (!(hdr[1].dwFlags & WHDR_DONE)) Sleep(5);
    DWORD el = timeGetTime() - t0;
    MMTIME mt = { TIME_BYTES }; waveOutGetPosition(wo, &mt, sizeof mt);
    for (int i = 0; i < 2; i++) waveOutUnprepareHeader(wo, &hdr[i], sizeof(WAVEHDR));
    MMRESULT c = waveOutClose(wo);
    printf("waveOut: open=%u opened=%ld done=%ld duration_ok=%d position=%lu close=%u closed=%ld\n",
           r, opened, done_count, el >= 180 && el < 400, mt.u.cb, c, closed);

    /* --- waveOut with event callback --- */
    HANDLE ev = CreateEventA(NULL, FALSE, FALSE, NULL);
    waveOutOpen(&wo, 0, &wf, (DWORD_PTR)ev, 0, CALLBACK_EVENT);
    WaitForSingleObject(ev, 1000);   /* WOM_OPEN */
    hdr[0].dwFlags = 0; waveOutPrepareHeader(wo, &hdr[0], sizeof(WAVEHDR)); waveOutWrite(wo, &hdr[0], sizeof(WAVEHDR));
    DWORD w = WaitForSingleObject(ev, INFINITE);
    printf("event callback: wait=%lu done=%d\n", w, (hdr[0].dwFlags & WHDR_DONE) != 0);
    waveOutReset(wo); waveOutUnprepareHeader(wo, &hdr[0], sizeof(WAVEHDR)); waveOutClose(wo);
    WAVEFORMATEX bad = { 0x55, 2, 44100, 0, 0, 0, 0 };   /* MP3: not supported */
    printf("bad format=%u\n", waveOutOpen(&wo, 0, &bad, 0, 0, 0));

    /* --- mmio: write a WAV file, then read it back --- */
    HMMIO m = mmioOpenA("winmm_test.wav", NULL, MMIO_CREATE | MMIO_WRITE);
    MMCKINFO riff = {0}, ck = {0};
    riff.fccType = mmioFOURCC('W','A','V','E'); mmioCreateChunk(m, &riff, MMIO_CREATERIFF);
    ck.ckid = mmioFOURCC('f','m','t',' '); mmioCreateChunk(m, &ck, 0); mmioWrite(m, (char*)&wf, 16); mmioAscend(m, &ck, 0);
    ck.ckid = mmioFOURCC('d','a','t','a'); mmioCreateChunk(m, &ck, 0); mmioWrite(m, (char*)pcm[0], sizeof pcm[0]); mmioAscend(m, &ck, 0);
    mmioAscend(m, &riff, 0); mmioClose(m, 0);
    m = mmioOpenA("winmm_test.wav", NULL, MMIO_READ);
    MMCKINFO r1 = {0}, r2 = {0}; r1.fccType = mmioFOURCC('W','A','V','E');
    MMRESULT d1 = mmioDescend(m, &r1, NULL, MMIO_FINDRIFF);
    r2.ckid = mmioFOURCC('d','a','t','a');
    MMRESULT d2 = mmioDescend(m, &r2, &r1, MMIO_FINDCHUNK);
    short first[2]; mmioRead(m, (char*)first, 4); mmioClose(m, 0);
    printf("mmio: riff=%u size=%lu data=%u size=%lu first=%d,%d\n", d1, r1.cksize, d2, r2.cksize, first[0], first[1]);

    /* --- PlaySound (silent with --no-sound) --- */
    printf("PlaySound file=%d missing=%d\n", PlaySoundA("winmm_test.wav", NULL, SND_FILENAME | SND_ASYNC | SND_NODEFAULT),
           PlaySoundA("does_not_exist.wav", NULL, SND_FILENAME | SND_NODEFAULT));
    PlaySoundA(NULL, NULL, 0);
    DeleteFileA("winmm_test.wav");

    /* --- stubs --- */
    JOYINFO ji; char err[128];
    printf("joy=%u midi=%u mixer=%u mci=%u\n", joyGetPos(0, &ji), midiOutGetNumDevs(), mixerGetNumDevs(), mciSendStringA("play cdaudio", NULL, 0, NULL));
    mciGetErrorStringA(306, err, sizeof err);
    printf("mci error text: %s\ntimeEndPeriod=%u\n", err, timeEndPeriod(1));
    return 0;
}
