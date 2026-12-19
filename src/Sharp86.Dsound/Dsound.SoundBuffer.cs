using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: state of a sound buffer.</summary>
public static partial class Dsound
{
    /// <summary>A sound buffer. The audio data lives in guest memory, so Lock simply returns pointers into it.</summary>
    public sealed class SoundBuffer : ComObject
    {
        public required SoundDevice Device;
        public uint Flags;
        public uint Memory;              // guest address of the data
        public uint Size;                // in bytes
        public AudioFormat Format;
        public uint Frequency;           // current sample rate
        public int Volume;
        public int Pan;
        public bool Playing;
        public bool Looping;
        /// <summary>All data has been mixed, but the end is not audible yet (still Playing until then).</summary>
        public bool Draining;
        /// <summary>Incremented by Play/Stop so that scheduled events of an earlier run are ignored.</summary>
        public int Generation;
        public double Position;          // read position in frames (fractional while resampling)
        public List<(uint offset, uint ev)> Notifications = [];
        public bool IsPrimary => (Flags & DSBCAPS_PRIMARYBUFFER) != 0;
        public uint Frames => Size / (uint)Math.Max(Format.BlockAlign, 1);

        // 3D parameters (stored and returned, not used for mixing)
        public float[] Position3D = [0, 0, 0];
        public float[] Velocity3D = [0, 0, 0];
        public float[] ConeOrientation = [0, 0, 1];
        public float MinDistance = 1;
        public float MaxDistance = 1e9f;
        public uint InsideCone = 360;
        public uint OutsideCone = 360;
        public uint Mode;
        public int ConeOutsideVolume;
        // listener (primary buffer only)
        public float[] Front = [0, 0, 1];
        public float[] Top = [0, 1, 0];
        public float DistanceFactor = 1;
        public float DopplerFactor = 1;
        public float RolloffFactor = 1;

        public override string? InterfaceFor(Guid iid)
        {
            if (iid == IDirectSoundBuffer.Iid)
            {
                return "IDirectSoundBuffer";
            }

            if (iid == IDirectSoundBuffer8.Iid && Device.Is8 && !IsPrimary)
            {
                return "IDirectSoundBuffer8";
            }

            if (iid == IDirectSoundNotify.Iid && (Flags & DSBCAPS_CTRLPOSITIONNOTIFY) != 0)
            {
                return "IDirectSoundNotify";
            }

            if (iid == IDirectSound3DListener.Iid && IsPrimary && (Flags & DSBCAPS_CTRL3D) != 0)
            {
                return "IDirectSound3DListener";
            }

            if (iid == IDirectSound3DBuffer.Iid && !IsPrimary && (Flags & DSBCAPS_CTRL3D) != 0)
            {
                return "IDirectSound3DBuffer";
            }

            return null;
        }

        public override void OnFinalRelease()
        {
            Playing = false;
            Mixer.Instance.Remove(this);
            if (IsPrimary)
            {
                Device.Primary = null;
            }
            else if (!SharedMemory)
            {
                E.ProcessHeap.Free(Memory);
            }
        }

        /// <summary>True for duplicates created with DuplicateSoundBuffer (they share the memory of the original).</summary>
        public bool SharedMemory;

        /// <summary>Byte offset of the mixer's read position (= DirectSound's write cursor).</summary>
        public uint WriteCursor => (uint)((long)Position * Format.BlockAlign % Math.Max(Size, 1));

        /// <summary>Byte offset of the audible position: the read position minus what is still queued at the host.</summary>
        public uint PlayCursor
        {
            get
            {
                if (!Playing)
                {
                    return WriteCursor;
                }

                if (Draining)
                {
                    return Size == 0 ? 0 : (uint)Math.Max(0, (long)Size - (long)(Mixer.Instance.QueuedSeconds * Frequency) * Format.BlockAlign) % Size;
                }

                double queuedSeconds = Mixer.Instance.QueuedSeconds;
                long back = (long)(queuedSeconds * Frequency) * Format.BlockAlign;
                long play = (long)Position * Format.BlockAlign - back;
                if (play < 0)
                {
                    play = Looping ? (play % Size + Size) % Size : 0;
                }

                return (uint)(play % Math.Max(Size, 1));
            }
        }

        public void Stop()
        {
            Generation++;
            Draining = false;
            if (!Playing)
            {
                return;
            }

            Playing = false;
            Signal(DSBPN_OFFSETSTOP);
        }

        public void Signal(uint offset)
        {
            foreach (var (o, ev) in Notifications)
                if (o == offset && E.Handles.Get(ev) is EventObject e)
                {
                    e.Signaled = true;
                }
        }

        /// <summary>
        /// Schedules the notification events for offsets in the byte range (from, to] (wrapping around the
        /// buffer end). They fire when that part becomes audible, i.e. after the audio queued at the host.
        /// </summary>
        public void SignalRange(long from, long to, double baseDelay, double bytesPerSecond)
        {
            if (Notifications.Count == 0)
            {
                return;
            }

            foreach (var (o, ev) in Notifications)
            {
                if (o == DSBPN_OFFSETSTOP)
                {
                    continue;
                }

                bool hit = from <= to ? o > from && o <= to : o > from || o <= to;
                if (!hit)
                {
                    continue;
                }

                long distance = o >= from ? o - from : Size - from + o;
                int gen = Generation;
                Mixer.Instance.Schedule(baseDelay + distance / bytesPerSecond, () =>
                {
                    if (gen == Generation && E.Handles.Get(ev) is EventObject e)
                    {
                        e.Signaled = true;
                    }
                });
            }
        }

        /// <summary>Reads one frame (left/right as -1…1) at the given frame index.</summary>
        public (float l, float r) ReadFrame(uint frame)
        {
            uint p = Memory + frame * (uint)Format.BlockAlign;
            float Sample(uint a) => Format.IsFloat ? BitConverter.UInt32BitsToSingle(M.Read32(a))
                : Format.BitsPerSample == 8 ? (M.Read8(a) - 128) / 128f : (short)M.Read16(a) / 32768f;
            if (Format.Channels == 1)
            {
                float v = Sample(p);
                return (v, v);
            }
            int bytes = Format.BitsPerSample / 8;
            return (Sample(p), Sample(p + (uint)bytes));
        }
    }

    public static float DbToGain(int hundredthsDb) => hundredthsDb <= DSBVOLUME_MIN ? 0 : MathF.Pow(10, hundredthsDb / 2000f);
}
