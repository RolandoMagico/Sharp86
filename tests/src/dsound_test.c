/* DirectSound: device, primary/secondary buffers, Lock/Play, notifications, cursors, 3D, duplicates */
#include <windows.h>
#include <dsound.h>
#include <math.h>
#include <stdio.h>

static BOOL CALLBACK enum_cb(LPGUID guid, LPCSTR desc, LPCSTR module, LPVOID ctx) {
    printf("  device: %s%s\n", desc, guid ? "" : " (default)");
    (*(int*)ctx)++;
    return TRUE;
}

int main(void) {
    int n = 0;
    DirectSoundEnumerateA(enum_cb, &n);
    LPDIRECTSOUND ds;
    HRESULT hr = DirectSoundCreate(NULL, &ds, NULL);
    printf("devices=%d create=0x%lX coop=0x%lX\n", n, hr, IDirectSound_SetCooperativeLevel(ds, GetDesktopWindow(), DSSCL_PRIORITY));
    DSCAPS caps = { sizeof caps }; IDirectSound_GetCaps(ds, &caps);
    printf("caps: flags=0x%lX rates=%lu..%lu\n", caps.dwFlags, caps.dwMinSecondarySampleRate, caps.dwMaxSecondarySampleRate);

    /* primary buffer, format, 3D listener */
    DSBUFFERDESC pd = { sizeof pd, DSBCAPS_PRIMARYBUFFER | DSBCAPS_CTRL3D | DSBCAPS_CTRLVOLUME };
    LPDIRECTSOUNDBUFFER prim; hr = IDirectSound_CreateSoundBuffer(ds, &pd, &prim, NULL);
    WAVEFORMATEX wf = { WAVE_FORMAT_PCM, 2, 22050, 88200, 4, 16, 0 };
    LPDIRECTSOUND3DLISTENER lis; HRESULT qi = IDirectSoundBuffer_QueryInterface(prim, &IID_IDirectSound3DListener, (void**)&lis);
    IDirectSound3DListener_SetPosition(lis, 1.5f, 2.0f, -3.0f, DS3D_IMMEDIATE);
    D3DVECTOR pos; IDirectSound3DListener_GetPosition(lis, &pos);
    printf("primary=0x%lX setformat=0x%lX listener=0x%lX pos=%.1f,%.1f,%.1f\n", hr, IDirectSoundBuffer_SetFormat(prim, &wf), qi, pos.x, pos.y, pos.z);

    /* one-shot secondary buffer: 0.5 s mono 22050 Hz with notifications at the middle and at stop */
    WAVEFORMATEX mono = { WAVE_FORMAT_PCM, 1, 22050, 44100, 2, 16, 0 };
    DSBUFFERDESC bd = { sizeof bd, DSBCAPS_CTRLPOSITIONNOTIFY | DSBCAPS_CTRLVOLUME | DSBCAPS_GETCURRENTPOSITION2, 22050, 0, &mono };
    LPDIRECTSOUNDBUFFER buf; hr = IDirectSound_CreateSoundBuffer(ds, &bd, &buf, NULL);
    void *p1, *p2; DWORD l1, l2;
    IDirectSoundBuffer_Lock(buf, 0, 0, &p1, &l1, &p2, &l2, DSBLOCK_ENTIREBUFFER);
    short *s = p1; for (DWORD i = 0; i < l1 / 2; i++) s[i] = (short)(8000 * sin(i * 2 * 3.14159 * 440 / 22050));
    IDirectSoundBuffer_Unlock(buf, p1, l1, p2, l2);
    LPDIRECTSOUNDNOTIFY notify; IDirectSoundBuffer_QueryInterface(buf, &IID_IDirectSoundNotify, (void**)&notify);
    HANDLE ev[2] = { CreateEventA(NULL, FALSE, FALSE, NULL), CreateEventA(NULL, FALSE, FALSE, NULL) };
    DSBPOSITIONNOTIFY pn[2] = { { 11024, ev[0] }, { DSBPN_OFFSETSTOP, ev[1] } };
    printf("secondary=0x%lX lock=%lu+%lu notify=0x%lX volume=0x%lX pan(no ctrl)=0x%lX\n", hr, l1, l2,
           IDirectSoundNotify_SetNotificationPositions(notify, 2, pn), IDirectSoundBuffer_SetVolume(buf, -600),
           IDirectSoundBuffer_SetPan(buf, 100));
    DWORD t0 = GetTickCount();
    IDirectSoundBuffer_Play(buf, 0, 0, 0);
    DWORD st; IDirectSoundBuffer_GetStatus(buf, &st);
    DWORD w1 = WaitForMultipleObjects(2, ev, FALSE, 2000), half = GetTickCount() - t0;
    DWORD w2 = WaitForSingleObject(ev[1], 2000), full = GetTickCount() - t0;
    DWORD st2; IDirectSoundBuffer_GetStatus(buf, &st2);
    printf("play: status=%lu first_event=%lu half_ok=%d stop_event=%lu full_ok=%d status_after=%lu\n",
           st, w1, half >= 200 && half < 450, w2, full >= 450 && full < 800, st2);

    /* replay after the end: must play again and stop again */
    IDirectSoundBuffer_Play(buf, 0, 0, 0);
    DWORD st3; IDirectSoundBuffer_GetStatus(buf, &st3);
    DWORD w3 = WaitForSingleObject(ev[1], 2000);
    printf("replay: status=%lu stop_event=%lu\n", st3, w3);

    /* looping streaming buffer: cursors must advance and play <= write */
    DSBUFFERDESC sd = { sizeof sd, DSBCAPS_GETCURRENTPOSITION2 | DSBCAPS_CTRLFREQUENCY, 44100 * 4, 0, &wf };
    LPDIRECTSOUNDBUFFER stream; IDirectSound_CreateSoundBuffer(ds, &sd, &stream, NULL);
    IDirectSoundBuffer_SetFrequency(stream, 44100);   /* double speed */
    IDirectSoundBuffer_Play(stream, 0, 0, DSBPLAY_LOOPING);
    DWORD play[3], write[3];
    for (int i = 0; i < 3; i++) { Sleep(100); IDirectSoundBuffer_GetCurrentPosition(stream, &play[i], &write[i]); }
    int advancing = play[1] > play[0] && play[2] > play[1], ordered = 1;
    for (int i = 0; i < 3; i++) if (write[i] < play[i]) ordered = 0;
    /* 100 ms at 44100 Hz (double speed) * 4 bytes = ~17640 bytes per step */
    long step = (long)play[2] - (long)play[1];
    printf("stream: advancing=%d play<=write=%d step_ok=%d\n", advancing, ordered, step > 12000 && step < 24000);
    IDirectSoundBuffer_Stop(stream);

    /* duplicate shares the data, reference counting */
    LPDIRECTSOUNDBUFFER dup; hr = IDirectSound_DuplicateSoundBuffer(ds, buf, &dup);
    void *d1; DWORD dl1; IDirectSoundBuffer_Lock(dup, 0, 4, &d1, &dl1, NULL, NULL, 0);
    printf("duplicate=0x%lX shares_data=%d\n", hr, d1 == p1);
    ULONG r1 = IDirectSoundNotify_Release(notify), r2 = IDirectSoundBuffer_Release(buf);
    printf("refcounts: notify->%lu buffer->%lu dup->%lu stream->%lu listener->%lu prim->%lu ds->%lu\n", r1, r2,
           IDirectSoundBuffer_Release(dup), IDirectSoundBuffer_Release(stream), IDirectSound3DListener_Release(lis),
           IDirectSoundBuffer_Release(prim), IDirectSound_Release(ds));
    return 0;
}
