using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>dsound.dll: software mixer.</summary>
public static partial class Dsound
{
    /// <summary>Format of the mixed output that goes to the host.</summary>
    public static readonly AudioFormat MixFormat = new(44100, 2, 16);

    // ------------------------------------------------------------------ software mixer

    /// <summary>
    /// Mixes all playing secondary buffers (resampling, volume, pan) into one 44.1 kHz 16-bit stereo host
    /// stream and keeps about 60 ms queued. It runs as an async source of the emulator.
    /// </summary>
    public sealed class Mixer : IAsyncSource
    {
        public static readonly Mixer Instance = new();
        const double TargetLatency = 0.06;   // seconds queued at the host
        const int ChunkFrames = 441;          // 10 ms per mixing step

        IAudioStream? _out;
        readonly List<SoundBuffer> _buffers = [];
        public int MasterVolume;              // volume of the primary buffer
        public int MasterPan;

        public bool Open()
        {
            if (this._out != null)
            {
                return true;
            }

            this._out = E.Host.Audio.OpenStream(MixFormat);
            return this._out != null;
        }

        public void Add(SoundBuffer b)
        {
            if (!this._buffers.Contains(b))
            {
                this._buffers.Add(b);
            }

            E.Async.Register(this);
        }
        public void Remove(SoundBuffer b) => this._buffers.Remove(b);
        public void StopAll()
        {
            foreach (var b in this._buffers)
            {
                b.Playing = false;
            }

            this._buffers.Clear();
        }

        public double QueuedSeconds => this._out == null ? 0 : (this._out.SubmittedBytes - this._out.PlayedBytes) / (double)MixFormat.BytesPerSecond;

        // Events that must happen when audio becomes audible (notifications, end of a one-shot buffer)
        readonly List<(long due, Action action)> _scheduled = [];
        static long NowMs => Environment.TickCount64;

        public void Schedule(double delaySeconds, Action action) =>
            this._scheduled.Add((NowMs + (long)Math.Round(delaySeconds * 1000), action));

        bool Mixing => this._buffers.Any(b => b.Playing && !b.Draining);

        public bool HasDueWork =>
            this._out != null && ((this.Mixing && this.QueuedSeconds < TargetLatency) || this._scheduled.Any(s => s.due <= NowMs));

        public void Poll()
        {
            if (this._out == null)
            {
                return;
            }

            int guard = 0;
            while (this.QueuedSeconds < TargetLatency && this.Mixing && guard++ < 50)
            {
                this.MixChunk();
            }

            long now = NowMs;
            var due = this._scheduled.Where(s => s.due <= now).OrderBy(s => s.due).ToList();
            this._scheduled.RemoveAll(s => s.due <= now);
            foreach (var (_, action) in due) action();
        }

        void MixChunk()
        {
            var left = new float[ChunkFrames];
            var right = new float[ChunkFrames];
            float masterGain = DbToGain(this.MasterVolume);
            double queued = this.QueuedSeconds;
            foreach (var b in this._buffers.ToArray())
            {
                if (!b.Playing || b.Draining || b.IsPrimary || b.Frames == 0)
                {
                    continue;
                }

                float gain = DbToGain(b.Volume) * masterGain;
                float gl = gain * (b.Pan > 0 ? DbToGain(-b.Pan) : 1), gr = gain * (b.Pan < 0 ? DbToGain(b.Pan) : 1);
                double step = b.Frequency / (double)MixFormat.SampleRate;
                long startByte = (long)b.Position * b.Format.BlockAlign;
                bool ended = false;
                for (int i = 0; i < ChunkFrames; i++)
                {
                    uint frame = (uint)b.Position;
                    if (frame >= b.Frames)
                    {
                        if (b.Looping)
                        {
                            b.Position -= b.Frames;
                            frame = (uint)b.Position;
                        }
                        else
                        {
                            ended = true;
                            break;
                        }
                    }
                    var (l, r) = b.ReadFrame(frame);
                    left[i] += l * gl;
                    right[i] += r * gr;
                    b.Position += step;
                }
                if (b.Looping && b.Position >= b.Frames)
                {
                    b.Position -= b.Frames;
                }

                double bytesPerSecond = b.Frequency * (double)b.Format.BlockAlign;
                long endByte = ended ? b.Size : (long)b.Position * b.Format.BlockAlign;
                b.SignalRange(startByte, endByte, queued, bytesPerSecond);
                if (ended)
                {
                    // The buffer stays "playing" until its last sample is audible
                    b.Draining = true;
                    int gen = b.Generation;
                    this.Schedule(queued + (b.Size - startByte) / bytesPerSecond, () =>
                    {
                        if (gen != b.Generation)
                        {
                            return;
                        }

                        b.Position = 0;
                        b.Stop();
                    });
                }
            }
            var pcm = new byte[ChunkFrames * 4];
            for (int i = 0; i < ChunkFrames; i++)
            {
                BitConverter.TryWriteBytes(pcm.AsSpan(i * 4), (short)Math.Clamp(left[i] * 32767f, -32768f, 32767f));
                BitConverter.TryWriteBytes(pcm.AsSpan(i * 4 + 2), (short)Math.Clamp(right[i] * 32767f, -32768f, 32767f));
            }
            this._out!.Submit(pcm);
        }
    }
}
