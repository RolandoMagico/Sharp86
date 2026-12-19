using System.Runtime.InteropServices;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Asks SDL (the library MonoGame's DesktopGL backend is built on) for the size of the main display, before MonoGame
/// creates its window. Must run on the main thread (macOS).
/// </summary>
internal static unsafe class SdlDisplay
{
    private const uint SDL_INIT_VIDEO = 0x20;

    [StructLayout(LayoutKind.Sequential)]
    private struct SDL_DisplayMode
    {
        public uint Format;
        public int W;
        public int H;
        public int RefreshRate;
        public nint DriverData;
    }

    /// <summary>Determines the size of the main display.</summary>
    /// <returns>Width and height in pixels, or null if the size cannot be determined.</returns>
    public static (int Width, int Height)? DesktopSize()
    {
        try
        {
            if (!TryLoadSdl(out nint lib))
            {
                return null;
            }

            var init = (delegate* unmanaged<uint, int>)NativeLibrary.GetExport(lib, "SDL_InitSubSystem");
            var getMode = (delegate* unmanaged<int, SDL_DisplayMode*, int>)NativeLibrary.GetExport(lib, "SDL_GetDesktopDisplayMode");
            var quit = (delegate* unmanaged<uint, void>)NativeLibrary.GetExport(lib, "SDL_QuitSubSystem");
            if (init(SDL_INIT_VIDEO) != 0)
            {
                return null;
            }

            SDL_DisplayMode mode;
            int r = getMode(0, &mode);
            quit(SDL_INIT_VIDEO);
            return r == 0 && mode.W >= 320 && mode.H >= 200 ? (mode.W, mode.H) : null;
        }
        catch (Exception)
        {
            // no SDL or no display: keep the default size
            return null;
        }
    }

    private static bool TryLoadSdl(out nint lib)
    {
        string arch = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        var candidates = OperatingSystem.IsMacOS()
            ? new[] { "runtimes/osx/native/libSDL2-2.0.0.dylib", "libSDL2-2.0.0.dylib" }
            : OperatingSystem.IsWindows()
                ? [$"runtimes/win-{arch}/native/SDL2.dll", "SDL2.dll"]
                : [$"runtimes/linux-{arch}/native/libSDL2-2.0.so.0", "libSDL2-2.0.so.0"];
        foreach (var c in candidates)
        {
            string path = Path.Combine(AppContext.BaseDirectory, c);
            if (File.Exists(path) && NativeLibrary.TryLoad(path, out lib))
            {
                return true;
            }

            if (NativeLibrary.TryLoad(c, out lib))
            {
                return true;
            }
        }

        lib = 0;
        return false;
    }
}
