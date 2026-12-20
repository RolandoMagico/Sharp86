using System.Runtime.InteropServices;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Direct access to OpenAL Soft (the library MonoGame's sound is built on) with a context of its own. MonoGame's
/// DynamicSoundEffectInstance is not thread-safe: the window thread recycles its buffers while the emulator thread
/// submits new ones, and closing the window disposes it. The context here is only active on the calling thread and
/// only during a call (<see cref="Enter"/>), so it does not disturb MonoGame.
/// </summary>
internal static unsafe class OpenAl
{
    /// <summary>AL_POSITION: position of a source (three floats).</summary>
    public const int Position = 0x1004;

    /// <summary>AL_BUFFER: the buffer attached to a source; 0 detaches all.</summary>
    public const int Buffer = 0x1009;

    /// <summary>AL_GAIN: volume of a source.</summary>
    public const int Gain = 0x100A;

    /// <summary>AL_SOURCE_STATE: state of a source.</summary>
    public const int SourceState = 0x1010;

    /// <summary>AL_PLAYING: state of a source that is playing.</summary>
    public const int Playing = 0x1012;

    /// <summary>AL_BUFFERS_PROCESSED: number of queued buffers that have been played.</summary>
    public const int BuffersProcessed = 0x1016;

    /// <summary>AL_FORMAT_MONO16: 16-bit PCM with one channel.</summary>
    public const int FormatMono16 = 0x1101;

    /// <summary>AL_FORMAT_STEREO16: 16-bit PCM with two channels.</summary>
    public const int FormatStereo16 = 0x1103;

    private static readonly object Lock = new();

    private static bool initialized;
    private static nint context;

    private static delegate* unmanaged<nint, byte> alcSetThreadContext;
    private static delegate* unmanaged<int> alGetError;
    private static delegate* unmanaged<int, uint*, void> alGenSources;
    private static delegate* unmanaged<int, uint*, void> alDeleteSources;
    private static delegate* unmanaged<int, uint*, void> alGenBuffers;
    private static delegate* unmanaged<int, uint*, void> alDeleteBuffers;
    private static delegate* unmanaged<uint, int, void*, int, int, void> alBufferData;
    private static delegate* unmanaged<uint, int, uint*, void> alSourceQueueBuffers;
    private static delegate* unmanaged<uint, int, uint*, void> alSourceUnqueueBuffers;
    private static delegate* unmanaged<uint, int, int, void> alSourcei;
    private static delegate* unmanaged<uint, int, float, void> alSourcef;
    private static delegate* unmanaged<uint, int, float, float, float, void> alSource3f;
    private static delegate* unmanaged<uint, int, int*, void> alGetSourcei;
    private static delegate* unmanaged<uint, void> alSourcePlay;
    private static delegate* unmanaged<uint, void> alSourcePause;
    private static delegate* unmanaged<uint, void> alSourceStop;

    /// <summary>Opens the default output device when called for the first time.</summary>
    /// <returns>True if sound can be played.</returns>
    public static bool Initialize()
    {
        lock (Lock)
        {
            if (!initialized)
            {
                initialized = true;
                try
                {
                    Open();
                }
                catch (Exception)
                {
                    // library or function missing: sound stays silent
                    context = 0;
                }
            }

            return context != 0;
        }
    }

    /// <summary>Activates the context on the calling thread; all other functions need it.</summary>
    /// <returns>Object that deactivates the context again when it is disposed.</returns>
    public static Scope Enter()
    {
        alcSetThreadContext(context);
        return default;
    }

    /// <summary>Creates a source.</summary>
    /// <returns>The source, or 0 if it cannot be created.</returns>
    public static uint CreateSource()
    {
        uint id = 0;
        alGetError();
        alGenSources(1, &id);
        return alGetError() == 0 ? id : 0;
    }

    /// <summary>Deletes a source.</summary>
    /// <param name="source">The source.</param>
    public static void DeleteSource(uint source) => alDeleteSources(1, &source);

    /// <summary>Creates an empty buffer.</summary>
    /// <returns>The buffer, or 0 if it cannot be created.</returns>
    public static uint CreateBuffer()
    {
        uint id = 0;
        alGetError();
        alGenBuffers(1, &id);
        return alGetError() == 0 ? id : 0;
    }

    /// <summary>Deletes a buffer that is not queued.</summary>
    /// <param name="buffer">The buffer.</param>
    public static void DeleteBuffer(uint buffer) => alDeleteBuffers(1, &buffer);

    /// <summary>Fills a buffer and appends it to the queue of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="buffer">The buffer; it must not be queued.</param>
    /// <param name="format">Sample format, e.g. <see cref="FormatStereo16"/>.</param>
    /// <param name="data">The samples.</param>
    /// <param name="sampleRate">Frames per second.</param>
    /// <returns>True if the buffer was queued.</returns>
    public static bool Queue(uint source, uint buffer, int format, ReadOnlySpan<byte> data, int sampleRate)
    {
        alGetError();
        fixed (byte* p = data)
        {
            alBufferData(buffer, format, p, data.Length, sampleRate);
        }

        alSourceQueueBuffers(source, 1, &buffer);
        return alGetError() == 0;
    }

    /// <summary>Takes the oldest played buffer out of the queue of a source.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The buffer, or 0 if none has been played.</returns>
    public static uint Unqueue(uint source)
    {
        uint buffer = 0;
        if (Get(source, BuffersProcessed) > 0)
        {
            alSourceUnqueueBuffers(source, 1, &buffer);
        }

        return buffer;
    }

    /// <summary>Reads an integer property of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="property">The property, e.g. <see cref="SourceState"/>.</param>
    /// <returns>The value.</returns>
    public static int Get(uint source, int property)
    {
        int value = 0;
        alGetSourcei(source, property, &value);
        return value;
    }

    /// <summary>Sets an integer property of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="property">The property, e.g. <see cref="Buffer"/>.</param>
    /// <param name="value">The new value.</param>
    public static void Set(uint source, int property, int value) => alSourcei(source, property, value);

    /// <summary>Sets a float property of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="property">The property, e.g. <see cref="Gain"/>.</param>
    /// <param name="value">The new value.</param>
    public static void Set(uint source, int property, float value) => alSourcef(source, property, value);

    /// <summary>Sets a vector property of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="property">The property, e.g. <see cref="Position"/>.</param>
    /// <param name="x">First component.</param>
    /// <param name="y">Second component.</param>
    /// <param name="z">Third component.</param>
    public static void Set(uint source, int property, float x, float y, float z) => alSource3f(source, property, x, y, z);

    /// <summary>Starts or continues a source.</summary>
    /// <param name="source">The source.</param>
    public static void Play(uint source) => alSourcePlay(source);

    /// <summary>Pauses a source.</summary>
    /// <param name="source">The source.</param>
    public static void Pause(uint source) => alSourcePause(source);

    /// <summary>Stops a source.</summary>
    /// <param name="source">The source.</param>
    public static void Stop(uint source) => alSourceStop(source);

    private static void Open()
    {
        if (!TryLoadLibrary(out nint lib))
        {
            return;
        }

        alcSetThreadContext = (delegate* unmanaged<nint, byte>)NativeLibrary.GetExport(lib, "alcSetThreadContext");
        alGetError = (delegate* unmanaged<int>)NativeLibrary.GetExport(lib, "alGetError");
        alGenSources = (delegate* unmanaged<int, uint*, void>)NativeLibrary.GetExport(lib, "alGenSources");
        alDeleteSources = (delegate* unmanaged<int, uint*, void>)NativeLibrary.GetExport(lib, "alDeleteSources");
        alGenBuffers = (delegate* unmanaged<int, uint*, void>)NativeLibrary.GetExport(lib, "alGenBuffers");
        alDeleteBuffers = (delegate* unmanaged<int, uint*, void>)NativeLibrary.GetExport(lib, "alDeleteBuffers");
        alBufferData = (delegate* unmanaged<uint, int, void*, int, int, void>)NativeLibrary.GetExport(lib, "alBufferData");
        alSourceQueueBuffers = (delegate* unmanaged<uint, int, uint*, void>)NativeLibrary.GetExport(lib, "alSourceQueueBuffers");
        alSourceUnqueueBuffers = (delegate* unmanaged<uint, int, uint*, void>)NativeLibrary.GetExport(lib, "alSourceUnqueueBuffers");
        alSourcei = (delegate* unmanaged<uint, int, int, void>)NativeLibrary.GetExport(lib, "alSourcei");
        alSourcef = (delegate* unmanaged<uint, int, float, void>)NativeLibrary.GetExport(lib, "alSourcef");
        alSource3f = (delegate* unmanaged<uint, int, float, float, float, void>)NativeLibrary.GetExport(lib, "alSource3f");
        alGetSourcei = (delegate* unmanaged<uint, int, int*, void>)NativeLibrary.GetExport(lib, "alGetSourcei");
        alSourcePlay = (delegate* unmanaged<uint, void>)NativeLibrary.GetExport(lib, "alSourcePlay");
        alSourcePause = (delegate* unmanaged<uint, void>)NativeLibrary.GetExport(lib, "alSourcePause");
        alSourceStop = (delegate* unmanaged<uint, void>)NativeLibrary.GetExport(lib, "alSourceStop");

        var openDevice = (delegate* unmanaged<byte*, nint>)NativeLibrary.GetExport(lib, "alcOpenDevice");
        var createContext = (delegate* unmanaged<nint, int*, nint>)NativeLibrary.GetExport(lib, "alcCreateContext");
        nint device = openDevice(null);
        if (device != 0)
        {
            context = createContext(device, null);
        }
    }

    private static bool TryLoadLibrary(out nint lib)
    {
        string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        var candidates = OperatingSystem.IsMacOS()
            ? new[] { "runtimes/osx/native/libopenal.dylib", "libopenal.dylib" }
            : OperatingSystem.IsWindows()
                ? [$"runtimes/win-{arch}/native/openal.dll", "openal.dll"]
                : [$"runtimes/linux-{arch}/native/libopenal.so", "libopenal.so", "libopenal.so.1"];
        foreach (var c in candidates)
        {
            string path = Path.Combine(AppContext.BaseDirectory, c);
            if ((File.Exists(path) && NativeLibrary.TryLoad(path, out lib)) || NativeLibrary.TryLoad(c, out lib))
            {
                return true;
            }
        }

        lib = 0;
        return false;
    }

    /// <summary>Deactivates the context on the calling thread when disposed.</summary>
    public readonly ref struct Scope
    {
        /// <summary>Deactivates the context, so that MonoGame's own context is used again.</summary>
        public void Dispose() => alcSetThreadContext(0);
    }
}
