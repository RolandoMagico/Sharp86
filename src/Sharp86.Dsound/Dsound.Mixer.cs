using Sharp86.Host;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>dsound.dll: software mixer.</content>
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

        public int MasterVolume;              // volume of the primary buffer
        public int MasterPan;

        private const double TargetLatency = 0.06;   // seconds queued at the host
        private const int ChunkFrames = 441;          // 10 ms per mixing step

        private readonly List<SoundBuffer> buffers = [];

        // Events that must happen when audio becomes audible (notifications, end of a one-shot buffer)
        private readonly List<(long Due, Action Action)> scheduled = [];

        private IAudioStream? @out;

        public double QueuedSeconds => this.@out == null ? 0 : (this.@out.SubmittedBytes - this.@out.PlayedBytes) / (double)MixFormat.BytesPerSecond;

        public bool HasDueWork =>
            this.@out != null && ((this.Mixing && this.QueuedSeconds < TargetLatency) || this.scheduled.Any(s => s.Due <= NowMs));

        private static long NowMs => Environment.TickCount64;

        private bool Mixing => this.buffers.Any(b => b.Playing && !b.Draining);

        public bool Open()
        {
            if (this.@out != null)
            {
                return true;
            }

            this.@out = E.Host.Audio.OpenStream(MixFormat);
            return this.@out != null;
        }

        public void Add(SoundBuffer b)
        {
            if (!this.buffers.Contains(b))
            {
                this.buffers.Add(b);
            }

            E.Async.Register(this);
        }

        public void Remove(SoundBuffer b) => this.buffers.Remove(b);

        public void StopAll()
        {
            foreach (var b in this.buffers)
            {
                b.Playing = false;
            }

            this.buffers.Clear();
        }

        public void Schedule(double delaySeconds, Action action) =>
            this.scheduled.Add((NowMs + (long)Math.Round(delaySeconds * 1000), action));

        public void Poll()
        {
            if (this.@out == null)
            {
                return;
            }

            int guard = 0;
            while (this.QueuedSeconds < TargetLatency && this.Mixing && guard++ < 50)
            {
                this.MixChunk();
            }

            long now = NowMs;
            var due = this.scheduled.Where(s => s.Due <= now).OrderBy(s => s.Due).ToList();
            this.scheduled.RemoveAll(s => s.Due <= now);
            foreach (var (_, action) in due) action();
        }

        private void MixChunk()
        {
            var left = new float[ChunkFrames];
            var right = new float[ChunkFrames];
            float masterGain = DbToGain(this.MasterVolume);
            double queued = this.QueuedSeconds;
            foreach (var b in this.buffers.ToArray())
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
                    this.Schedule(queued + ((b.Size - startByte) / bytesPerSecond), () =>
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
                BitConverter.TryWriteBytes(pcm.AsSpan((i * 4) + 2), (short)Math.Clamp(right[i] * 32767f, -32768f, 32767f));
            }

            this.@out!.Submit(pcm);
        }
    }
}
