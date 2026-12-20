using System.Runtime.InteropServices;

namespace Sharp86.Host.MonoGame;

/// <summary>
/// Direct calls to SDL (the library MonoGame's DesktopGL backend is built on) for what MonoGame does not offer: the size
/// of the main display before the window exists, and the icon of the window. Must run on the main thread (macOS).
/// </summary>
internal static unsafe class SdlDisplay
{
    private const uint SDL_INIT_VIDEO = 0x20;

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

    /// <summary>Sets the icon of a window (on macOS: the icon in the Dock).</summary>
    /// <param name="window">The SDL window.</param>
    /// <param name="argb">The pixels (0xAARRGGBB), row by row from the top.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    public static void SetWindowIcon(nint window, uint[] argb, int width, int height)
    {
        if (!TryLoadSdl(out nint lib))
        {
            return;
        }

        var create = (delegate* unmanaged<uint*, int, int, int, int, uint, uint, uint, uint, nint>)NativeLibrary.GetExport(lib, "SDL_CreateRGBSurfaceFrom");
        var setIcon = (delegate* unmanaged<nint, nint, void>)NativeLibrary.GetExport(lib, "SDL_SetWindowIcon");
        var free = (delegate* unmanaged<nint, void>)NativeLibrary.GetExport(lib, "SDL_FreeSurface");
        fixed (uint* pixels = argb)
        {
            nint surface = create(pixels, width, height, 32, width * 4, 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000);
            setIcon(window, surface); // copies the pixels
            free(surface);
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

    [StructLayout(LayoutKind.Sequential)]
    private struct SDL_DisplayMode
    {
        public uint Format;
        public int W;
        public int H;
        public int RefreshRate;
        public nint DriverData;
    }
}
