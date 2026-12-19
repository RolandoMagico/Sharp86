using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: formats, vectors and creation of devices and buffers.</summary>
public static partial class Dsound
{
    public static SoundDevice? Device(uint self) => E.Com.Get<SoundDevice>(self);

    public static SoundBuffer? Buffer(uint self) => E.Com.Get<SoundBuffer>(self);

    /// <summary>Reads a WAVEFORMATEX for a sound buffer (8/16-bit PCM, 32-bit float; 1 or 2 channels).</summary>
    public static AudioFormat? ReadFormat(uint p)
    {
        if (p == 0)
        {
            return null;
        }

        ushort tag = M.Read16(p);
        int ch = M.Read16(p + 2), rate = (int)M.Read32(p + 4), bits = M.Read16(p + 14);
        bool isFloat = tag == 3 || (tag == 0xFFFE && M.Read16(p + 16) >= 22 && M.Read32(p + 24) == 3);
        if (tag != 1 && tag != 3 && tag != 0xFFFE)
        {
            return null;
        }

        if (ch is < 1 or > 2 || rate < DSBFREQUENCY_MIN || rate > DSBFREQUENCY_MAX)
        {
            return null;
        }

        if (isFloat ? bits != 32 : bits is not (8 or 16))
        {
            return null;
        }

        return new AudioFormat(rate, ch, bits, isFloat);
    }

    public static void WriteFormat(uint p, AudioFormat f)
    {
        M.Write16(p, (ushort)(f.IsFloat ? 3 : 1));
        M.Write16(p + 2, (ushort)f.Channels);
        M.Write32(p + 4, (uint)f.SampleRate);
        M.Write32(p + 8, (uint)f.BytesPerSecond);
        M.Write16(p + 12, (ushort)f.BlockAlign);
        M.Write16(p + 14, (ushort)f.BitsPerSample);
        M.Write16(p + 16, 0);
    }

    public static float ReadFloat(uint p) => BitConverter.UInt32BitsToSingle(M.Read32(p));

    public static void WriteFloat(uint p, float v) => M.Write32(p, BitConverter.SingleToUInt32Bits(v));

    public static void WriteVector(uint p, float[] v)
    {
        for (int i = 0; i < 3; i++)
        {
            WriteFloat(p + ((uint)i * 4), v[i]);
        }
    }

    /// <summary>Creates a buffer object as described by DSBUFFERDESC.</summary>
    public static uint CreateBuffer(SoundDevice dev, uint desc, uint ppBuffer)
    {
        uint size = M.Read32(desc);
        if (size < 20)
        {
            return DSERR_INVALIDPARAM;
        }

        uint flags = M.Read32(desc + 4), bytes = M.Read32(desc + 8), pwfx = M.Read32(desc + 16);
        if ((flags & DSBCAPS_PRIMARYBUFFER) != 0)
        {
            if (bytes != 0 || pwfx != 0)
            {
                return DSERR_INVALIDPARAM;
            }

            if (dev.Primary != null)
            {
                dev.Primary.RefCount++;
                M.Write32(ppBuffer, dev.Primary.Pointers["IDirectSoundBuffer"]);
                return DS_OK;
            }

            var prim = new SoundBuffer { Device = dev, Flags = flags | DSBCAPS_LOCSOFTWARE, Format = new AudioFormat(22050, 2, 8), Frequency = 22050 };
            prim.Size = 16384;
            prim.Memory = E.ProcessHeap.Alloc(prim.Size, true);
            dev.Primary = prim;
            M.Write32(ppBuffer, E.Com.Expose(prim, "IDirectSoundBuffer"));
            Trace("primary buffer created");
            return DS_OK;
        }

        var format = ReadFormat(pwfx);
        if (format == null)
        {
            return DSERR_BADFORMAT;
        }

        if (bytes < 4 || bytes > 0x0FFFFFFF)
        {
            return DSERR_INVALIDPARAM;
        }

        bytes -= bytes % (uint)format.Value.BlockAlign;
        var b = new SoundBuffer
        {
            Device = dev,
            Flags = flags | DSBCAPS_LOCSOFTWARE,
            Format = format.Value,
            Size = bytes,
            Frequency = (uint)format.Value.SampleRate,
            Memory = E.ProcessHeap.Alloc(bytes, true),
        };
        if (b.Memory == 0)
        {
            return DSERR_OUTOFMEMORY;
        }

        // silence: 8-bit PCM is unsigned
        if (format.Value.BitsPerSample == 8)
        {
            M.Fill(b.Memory, 0x80, bytes);
        }

        M.Write32(ppBuffer, E.Com.Expose(b, "IDirectSoundBuffer"));
        Trace($"buffer created: {bytes} bytes, {format.Value}, flags 0x{flags:X}");
        return DS_OK;
    }

    /// <summary>Common part of DirectSoundCreate and DirectSoundCreate8.</summary>
    public static uint CreateDevice(uint guid, uint ppDs, uint outer, bool is8)
    {
        if (ppDs == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        M.Write32(ppDs, 0);
        if (outer != 0)
        {
            return DSERR_NOAGGREGATION;
        }

        if (guid != 0)
        {
            var g = ComRegistry.ReadGuid(guid);

            // DSDEVID_DefaultPlayback / DefaultVoicePlayback, or our own device
            if (g != DeviceGuid && g != new Guid("DEF00000-9C6D-47ED-AAF1-4DDA8F2B5C03") && g != new Guid("DEF00002-9C6D-47ED-AAF1-4DDA8F2B5C03"))
            {
                return DSERR_NODRIVER;
            }
        }

        if (!E.Host.Audio.HasOutputDevice || !Mixer.Instance.Open())
        {
            return DSERR_NODRIVER;
        }

        DefineInterfaces();
        var dev = new SoundDevice { Is8 = is8 };
        M.Write32(ppDs, E.Com.Expose(dev, is8 ? "IDirectSound8" : "IDirectSound"));
        Trace($"device created ({E.Host.Name})");
        return DS_OK;
    }

    /// <summary>Calls a DSEnumCallback(A/W) for the primary driver and the single device.</summary>
    public static uint Enumerate(uint callback, uint context, bool wide)
    {
        if (callback == 0)
        {
            return DSERR_INVALIDPARAM;
        }

        if (!E.Host.Audio.HasOutputDevice)
        {
            return DS_OK;
        }

        uint guid = E.ProcessHeap.Alloc(16);
        ComRegistry.WriteGuid(guid, DeviceGuid);
        uint Str(string s) => wide ? E.AllocUtf16(s) : E.AllocAnsi(s);
        uint empty = Str(string.Empty);
        if (E.CallGuest(callback, 0, Str("Primary Sound Driver"), empty, context) == 0)
        {
            return DS_OK;
        }

        E.CallGuest(callback, guid, Str("Sharp86 Audio Output"), Str("sharp86.drv"), context);
        return DS_OK;
    }
}
