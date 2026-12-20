using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>dsound.dll: state of a sound buffer.</content>
public static partial class Dsound
{
    public static float DbToGain(int hundredthsDb) => hundredthsDb <= DSBVOLUME_MIN ? 0 : MathF.Pow(10, hundredthsDb / 2000f);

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
        public List<(uint Offset, uint Ev)> Notifications = [];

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

        /// <summary>True for duplicates created with DuplicateSoundBuffer (they share the memory of the original).</summary>
        public bool SharedMemory;

        public bool IsPrimary => (this.Flags & DSBCAPS_PRIMARYBUFFER) != 0;

        public uint Frames => this.Size / (uint)Math.Max(this.Format.BlockAlign, 1);

        /// <summary>Gets the byte offset of the mixer's read position (= DirectSound's write cursor).</summary>
        public uint WriteCursor => (uint)(((long)this.Position * this.Format.BlockAlign) % Math.Max(this.Size, 1));

        /// <summary>Gets the byte offset of the audible position: the read position minus what is still queued at the host.</summary>
        public uint PlayCursor
        {
            get
            {
                if (!this.Playing)
                {
                    return this.WriteCursor;
                }

                if (this.Draining)
                {
                    return this.Size == 0 ? 0 : (uint)Math.Max(0, (long)this.Size - ((long)(Mixer.Instance.QueuedSeconds * this.Frequency) * this.Format.BlockAlign)) % this.Size;
                }

                double queuedSeconds = Mixer.Instance.QueuedSeconds;
                long back = (long)(queuedSeconds * this.Frequency) * this.Format.BlockAlign;
                long play = ((long)this.Position * this.Format.BlockAlign) - back;
                if (play < 0)
                {
                    play = this.Looping ? ((play % this.Size) + this.Size) % this.Size : 0;
                }

                return (uint)(play % Math.Max(this.Size, 1));
            }
        }

        public override string? InterfaceFor(Guid iid)
        {
            if (iid == IDirectSoundBuffer.Iid)
            {
                return "IDirectSoundBuffer";
            }

            if (iid == IDirectSoundBuffer8.Iid && this.Device.Is8 && !this.IsPrimary)
            {
                return "IDirectSoundBuffer8";
            }

            if (iid == IDirectSoundNotify.Iid && (this.Flags & DSBCAPS_CTRLPOSITIONNOTIFY) != 0)
            {
                return "IDirectSoundNotify";
            }

            if (iid == IDirectSound3DListener.Iid && this.IsPrimary && (this.Flags & DSBCAPS_CTRL3D) != 0)
            {
                return "IDirectSound3DListener";
            }

            if (iid == IDirectSound3DBuffer.Iid && !this.IsPrimary && (this.Flags & DSBCAPS_CTRL3D) != 0)
            {
                return "IDirectSound3DBuffer";
            }

            return null;
        }

        public override void OnFinalRelease()
        {
            this.Playing = false;
            Mixer.Instance.Remove(this);
            if (this.IsPrimary)
            {
                this.Device.Primary = null;
            }
            else if (!this.SharedMemory)
            {
                E.ProcessHeap.Free(this.Memory);
            }
        }

        public void Stop()
        {
            this.Generation++;
            this.Draining = false;
            if (!this.Playing)
            {
                return;
            }

            this.Playing = false;
            this.Signal(DSBPN_OFFSETSTOP);
        }

        public void Signal(uint offset)
        {
            foreach (var (o, ev) in this.Notifications)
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
            if (this.Notifications.Count == 0)
            {
                return;
            }

            foreach (var (o, ev) in this.Notifications)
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

                long distance = o >= from ? o - from : this.Size - from + o;
                int gen = this.Generation;
                Mixer.Instance.Schedule(baseDelay + (distance / bytesPerSecond), () =>
                {
                    if (gen == this.Generation && E.Handles.Get(ev) is EventObject e)
                    {
                        e.Signaled = true;
                    }
                });
            }
        }

        /// <summary>Reads one frame (left/right as -1…1) at the given frame index.</summary>
        public (float L, float R) ReadFrame(uint frame)
        {
            uint p = this.Memory + (frame * (uint)this.Format.BlockAlign);
            float Sample(uint a) => this.Format.IsFloat
                ? BitConverter.UInt32BitsToSingle(M.Read32(a))
                : this.Format.BitsPerSample == 8 ? (M.Read8(a) - 128) / 128f : (short)M.Read16(a) / 32768f;
            if (this.Format.Channels == 1)
            {
                float v = Sample(p);
                return (v, v);
            }

            int bytes = this.Format.BitsPerSample / 8;
            return (Sample(p), Sample(p + (uint)bytes));
        }
    }
}
