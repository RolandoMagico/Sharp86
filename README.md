# Sharp86 – Run 32-bit Windows EXEs on macOS (.NET 10)

Sharp86 loads a Windows x86 executable (PE32), runs its machine code in an x86 interpreter
and intercepts **every** Windows API call: all imports (kernel32, msvcrt/UCRT, user32, …) point
to thunks backed by a C# implementation. No Wine, no Windows and no native DLLs are required.
Sharp86 is pure managed code, so it runs on Apple Silicon (arm64) as well as on Intel Macs and Linux.

> **Scope:** Sharp86 has only been used to run **Worms Armageddon** (3.8.1, GOG version) on macOS.
> No other programs or games have been tried. The Windows API is implemented as far as Worms Armageddon
> needs it, so other programs may fail because of missing or incomplete APIs.

```
cd src
dotnet build -c Release
dotnet Sharp86/bin/Release/net10.0/Sharp86.dll program.exe arg1 arg2
```

## Requirements and usage

* .NET 10 SDK (`brew install --cask dotnet-sdk` or from dot.net)
* Build: `dotnet build src/Sharp86.slnx -c Release`
* Run: `dotnet src/Sharp86/bin/Release/net10.0/Sharp86.dll [options] program.exe [arguments]`
* Optionally as a single macOS binary:
  `dotnet publish src/Sharp86/Sharp86.csproj -c Release -r osx-arm64 --self-contained -p:PublishSingleFile=true`

| Option | Effect |
|---|---|
| `--trace` | log every API call with arguments and return value to stderr |
| `--imports` | list the EXE's imports, including delay-load imports: ✓ implemented, ✗ missing, ? external DLL |
| `--no-gui` | headless: no window (windows are drawn off-screen only), `MessageBox` on the console |
| `--no-sound` | do not play sounds (`PlaySound`) |
| `--c-drive <dir>` | directory for drive `C:\` (default `~/.sharp86/drive_c`) |
| `--stats` | print instruction/API counters, MIPS and recompiler statistics at the end |
| `--no-jit` | interpret all x86 code (no dynamic recompiler; also `SHARP86_JIT=0`) |
| `--lang <name>` | language and region reported to the program, e.g. `de-DE`, `en-GB`, `fr` (default: the Mac's setting) |
| `--winver <ver>` | Windows version reported to the program: `10` (default), `8.1`, `8`, `7`, `vista`, `xp` |
| `--windowed` | stay in a window when the program switches to fullscreen (Alt+Enter toggles anyway) |
| `--screen <WxH>` | size of the virtual monitor (default: size of the Mac's display, headless 1920x1080); it is the native, largest mode programs can choose |
| `--screenshot <file.bmp>` | save the main window (or dialog) as a BMP when the program first waits for input |
| `--reg <file.reg>` | import a `.reg` file into the registry before starting (can be repeated), e.g. a game's tweak files |
| `--close-after <ms>` | close the main window (`WM_CLOSE`) after this many milliseconds, e.g. for programs with their own timer or game loop (ended 5 s later if they ignore it) |

**Registry:** it is kept in `C:\windows\sharp86-registry.reg` (a normal "Windows Registry Editor 5.00" file in
`~/.sharp86/drive_c`), so settings that programs save survive between runs. `--reg` imports `.reg` files
(REGEDIT4 or version 5.00), just like double-clicking them on Windows.

**Drives** (as in Wine): `Z:\` is the Mac's root `/`, `C:\` lives in `~/.sharp86/drive_c`
(with `windows\`, `windows\temp\` etc.). Relative paths are resolved against the current
directory. File names are case-insensitive, as on Windows.

## Language

Sharp86 reports the Mac's language to the program, as Wine does: the environment variables `LC_ALL`,
`LC_MESSAGES` and `LANG` (set by Terminal), otherwise the macOS region setting (`defaults read -g AppleLocale`).
`--lang de-DE` overrides it. `GetSystemDefaultLCID`, `GetUserDefaultUILanguage`, `GetLocaleInfo`
(names, separators, date and time formats, day and month names), `GetDateFormat` and `GetTimeFormat` follow
this locale. Worms Armageddon picks its default language and the speech of the worms from it
(`DATA\User\Speech\German` for German). Only languages that use the ANSI code page 1252 are supported
(English, German, French, Italian, Spanish, Dutch, Portuguese, Swedish, Danish, Norwegian, Finnish);
others fall back to en-US.

## Solution layout

```
src/
  Sharp86.slnx               solution (.NET 10)
  Directory.Build.props      shared settings (net10.0, nullable, …)
  Sharp86/                   main program (command line), references all other projects
  Sharp86.Core/              core without any Windows API
    Core/Memory.cs             flat 4 GB address space (host reservation + 4 KB page table)
    Core/AddressSpace.cs       VirtualAlloc regions
    Core/Heap.cs               heap for HeapAlloc, malloc, …
    Core/HostVm.cs             host virtual memory (mmap/mprotect, VirtualAlloc)
    Loader/PeImage.cs          PE32 parser: sections, relocations, imports/exports, TLS
    Cpu/                       x86 interpreter: integer (i686), x87 FPU, SSE/SSE2; Fast.cs = fast paths
    Cpu/Jit/                   dynamic recompiler: Decoder (lengths/operands), BlockCompiler (x86 → IL), BlockJit (dispatch, cache, SMC)
    Runtime/                   process (TEB/PEB, stack, DLL loading, callbacks, SEH dispatcher),
                               API registry/thunks, COM objects/vtables, async scheduler, handles,
                               console, path mapping
    Host/                      host interface (audio) and the dependency-free HeadlessHost
    Api/W.cs, Api/CFormat.cs   helpers for API implementations, printf/scanf engine
  Sharp86.Host.MonoGame/     window, keyboard/mouse and sound via MonoGame (DesktopGL)
  Sharp86.Kernel32/          kernel32.dll (+ kernelbase, api-ms-win-core-*)          522 APIs
  Sharp86.Msvcrt/            msvcrt.dll (+ ucrtbase, api-ms-win-crt-*, vcruntime140, msvcr*)  800 APIs
  Sharp86.User32/            user32.dll (headless windows, messages, dialogs, hooks)  430 APIs
  Sharp86.Advapi32/          advapi32.dll (registry, saved between runs)              45 APIs
  Sharp86.Ntdll/             ntdll.dll                                                  22 APIs
  Sharp86.Shell32/           shell32.dll                                                 7 APIs
  Sharp86.Shlwapi/           shlwapi.dll                                                51 APIs
  Sharp86.Ws2_32/            ws2_32.dll (WinSock 2: name resolution, addresses, events) 100 APIs
  Sharp86.Wsock32/           wsock32.dll (WinSock 1.1, forwards to ws2_32)             75 APIs
  Sharp86.Winmm/             winmm.dll (timers, waveOut, PlaySound, mmio; MIDI/MCI/joystick stubs)  158 APIs
  Sharp86.Dsound/            dsound.dll (DirectSound: COM objects, software mixer)     76 APIs
  Sharp86.Gdi32/             gdi32.dll (DCs, bitmaps/DIBs, Blt/ROP3, shapes, regions, fonts, paths)  283 APIs
  Sharp86.Version/           version.dll (file version resources)                       6 APIs
  Sharp86.Lz32/              lz32.dll (files compressed with COMPRESS.EXE)             12 APIs
  Sharp86.Dplayx/            dplayx.dll (DirectPlay, multiplayer games: no connections available)  5 APIs
  Sharp86.Imm32/             imm32.dll (input methods for Asian languages: none)     5 APIs
  Sharp86.Msvfw32/           msvfw32.dll (Video for Windows: no codecs, no playback)  3 APIs
  Sharp86.Comctl32/          comctl32.dll (control classes, image lists)               31 APIs
  Sharp86.Comdlg32/          comdlg32.dll (common dialogs: cancelled headless)         19 APIs
  Sharp86.Winspool/          winspool.drv (printing: no printers)                       9 APIs
  Sharp86.Ole32/             ole32.dll (COM runtime, no registered servers)            28 APIs
  Sharp86.Oleaut32/          oleaut32.dll (BSTR, VARIANT)                              14 APIs
  Sharp86.Oledlg/            oledlg.dll (OLE dialogs: cancelled headless)              12 APIs
  Sharp86.Wininet/           wininet.dll (HTTP client: offline)                        19 APIs
  Sharp86.Oleacc/            oleacc.dll (accessibility stubs)                           3 APIs
  Sharp86.Ddraw/             ddraw.dll (DirectDraw 1-7: surfaces, blits, palettes)     93 APIs
  Sharp86.Opengl32/          opengl32.dll (placeholder: no GL context)                 32 APIs
tests/
  src/  bin/                 source code and prebuilt Windows test EXEs
  build-tests.sh             rebuild the test EXEs (MinGW-w64, clang/lld)
  run-tests.sh               run all tests in the emulator
```

Dependencies: every DLL project references `Sharp86.Core`. `Msvcrt`, `Advapi32`, `Ntdll`,
`Shlwapi` and `Lz32` additionally reference `Sharp86.Kernel32`, just as the real DLLs import kernel32.

### One class per DLL

Every simulated DLL is one static class in the namespace `Sharp86.Dlls`, e.g. `Kernel32`. Its exported functions are
public static methods marked with `[Export]` and named after the export. Larger DLLs are split into partial classes,
one file per topic (`Kernel32.File.cs`, `Kernel32.Sync.cs`, `Kernel32.Locale.Info.cs` …):

```csharp
namespace Sharp86.Dlls;

/// <summary>kernel32.dll: opening, reading and writing files and pipes.</summary>
public static partial class Kernel32
{
    [Export]
    public static bool WriteFile(uint h, uint buf, uint n, uint pWritten, uint overlapped) { ... }
}
```

* `<Dll>.cs` is the main file. It carries the attribute `[Dll("kernel32.dll")]` (stdcall is the default).
* State and helpers (C runtime handles, FILE table, SEH helpers …) are members of the same class without `[Export]`.
  They are in the file of the topic that uses them, above the exported functions.
* An API calls another API of the same DLL directly (`Sleep(ms)`), one of another DLL through its class
  (`Kernel32.SetCurrentDirectoryA(p)`).
* File length: aim for 200 to 400 lines and split a file by topic before it passes about 500. Small DLLs stay in one file.
* Static fields whose initializers depend on each other must be in the same file, because C# does not define the
  initialization order across the parts of a partial class.

### Host interface and asynchronous callbacks

Everything that needs the real machine (so far: audio) goes through `Sharp86.Host.IHost`
(`src/Sharp86.Core/Host/IHost.cs`). The DLL projects only use this interface, so the backend can be
replaced without touching them:

* `MonoGameHost` (default, `Sharp86.Host.MonoGame`): window, input and sound. Streams map to
  `DynamicSoundEffectInstance` (converted to 16 bit), `PlayWave` to `SoundEffect`.
* `HeadlessHost` (`--no-gui`, no dependencies): no display; audio streams are consumed in real time but are
  silent, so programs that wait for finished buffers keep their timing. `PlaySound` uses the macOS tool
  `afplay` (disabled with `--no-sound`).

On Windows, multimedia timers and audio notifications run on other threads. Sharp86 has a single CPU,
so the `AsyncScheduler` (`src/Sharp86.Core/Runtime/AsyncScheduler.cs`) delivers them every 4096
instructions, before every API call and while the guest is in `Sleep`/`WaitFor…`. The interrupted
context (registers, flags, last error) is saved and restored around the callbacks, like a thread switch.
Sources implement `IAsyncSource` and register with `Emulator.Async`.

### COM interfaces (DirectSound and later DirectX)

Many DirectX DLLs export only a few functions (e.g. `DirectSoundCreate`); everything else is called
through COM vtables (`ds->lpVtbl->CreateSoundBuffer(ds, …)`). `ComRegistry`
(`src/Sharp86.Core/Runtime/ComRegistry.cs`) creates guest objects whose vtables point to thunks:

* An interface is defined once with its methods in vtable order:
  `new ComInterface("IDirectSoundBuffer", "dsound.dll", iid, ["QueryInterface", "AddRef", "Release", "GetCaps", …])`.
* Each COM method is a method of the DLL class with `[ComMethod("IDirectSoundBuffer", "Play")]`; it gets the
  interface pointer (`self`) as first argument. One method can serve several interfaces
  (`IDirectSoundBuffer` and `IDirectSoundBuffer8`).
* The .NET state derives from `ComObject`. One object can be exposed through several interfaces
  (a buffer as `IDirectSoundBuffer`, `IDirectSoundNotify`, `IDirectSound3DBuffer`); they share the
  reference count. `QueryInterface`, `AddRef` and `Release` are implemented generically.
* A vtable slot without an implementation reports the missing method by name when it is called
  (e.g. `dsound.dll!IDirectSoundBuffer8::SetFX`).

DirectSound keeps the buffer data in guest memory, so `Lock` returns pointers straight into it.
A software mixer (an async source) mixes all playing buffers – with resampling, volume and pan – into
one 44.1 kHz stereo host stream and keeps about 60 ms queued. Play/write cursors, position
notifications and the end of one-shot buffers are timed to when the audio is actually audible.

### Display and input (MonoGame)

By default Sharp86 uses `Sharp86.Host.MonoGame`: as soon as the program shows a window (or DirectDraw takes the
screen), a MonoGame window opens. The emulator runs on a worker thread, the window on the main thread (as macOS
requires); console programs never get a window. User32 composes the visible windows – frame, caption, menu bar,
child controls, dialogs, or the DirectDraw picture – into one frame and presents it at up to 60 frames per second;
MonoGame scales it to the window keeping the aspect ratio (integer scale at start, freely resizable): integer factors
with sharp pixels, other enlargements "sharp bilinear" (enlarged by the next integer factor, then shrunk linearly), and frames larger
than the window (a 1920x1080 game in fullscreen on a smaller display) with linear filtering, so no rows are dropped. Keyboard and mouse
events become `WM_KEYDOWN`/`WM_CHAR`/`WM_LBUTTONDOWN`/`WM_MOUSEMOVE`/`WM_MOUSEWHEEL`…, `GetAsyncKeyState`,
`GetKeyState` and `GetCursorPos`; buttons, edit fields and list boxes react to clicks and typing, dialogs to
Enter/Escape/Tab, and accelerators work. Closing the window sends `WM_CLOSE` (the program is ended 5 s later if it
ignores it). Sound streams (waveOut, DirectSound) and `PlaySound` play through MonoGame/OpenAL.
**Icon:** the window gets the icon of the EXE – the largest bitmap of its first icon group, as in Windows Explorer. On
macOS it appears in the Dock and the app switcher while the program runs. Without an icon in the EXE, the default
icon stays; later changes by the program (`WM_SETICON`) are not followed.
**Virtual monitor:** its native resolution is the size of the Mac's display (asked from SDL before the window opens)
or `--screen`. Display mode lists (`EnumDisplayModes`, `EnumDisplaySettings`) offer the standard sizes up to it plus the
native size, so a game's resolution option can pick the native resolution (as on Windows or under Wine); standard
sizes above it are accepted too, so a saved setting keeps working on a smaller display.
**Fullscreen:** when a program takes the screen with DirectDraw (exclusive mode), the window becomes a borderless
fullscreen window (no change of the Mac's display mode; the picture is scaled with black bars). Alt+Enter switches
between window and fullscreen; `--windowed` keeps the window.
**List box scroll bar:** as on Windows, a list box shows its vertical scroll bar only while its items do not
fit (or with `LBS_DISABLENOSCROLL`); otherwise `WS_VSCROLL` is removed and the client area gets the full width. WA
draws its lists and scroll bars itself and relies on this.
**Z-order:** `SetParent` puts the window on top of its new siblings (WA's message boxes are moved onto the main
window this way and then get the clicks); `SetWindowPos` and `BringWindowToTop` change the order as on Windows.
**Hit testing as on Windows:** mouse messages and `WindowFromPoint` go to the deepest visible window under the cursor
whose `WM_NCHITTEST` is not `HTTRANSPARENT`; group boxes and static controls without `SS_NOTIFY` are transparent, so
clicks reach the buttons, check boxes and lists inside a group box.
**Mouse capture as on Windows:** `SetCapture`/`ReleaseCapture` send `WM_CAPTURECHANGED` to the window that loses the
capture and queue a synthetic `WM_MOUSEMOVE`; a `BUTTON` clicks on button-up only if it was pressed and kept the
capture (a stray button-up after a long action – e.g. a Worms match started from a button – no longer clicks again).
**Relative mouse:** games that hide the cursor and put it back to the center with `SetCursorPos` after every move
(Worms Armageddon in a match) get the mouse *movements*: the host hides its cursor, keeps it inside the window and
adds the movement to the cursor position, so `GetCursorPos`/`WM_MOUSEMOVE` minus the center is the real movement.
Mouse clicks go to the deepest visible child window under the cursor, also over a DirectDraw full-screen picture
(Worms Armageddon's menu tiles are such child buttons). The mouse is tracked whenever it is over the window, even
if the window does not have the focus. Set `SHARP86_INPUTLOG=1` to log every input message and its target window.
Use the Release build (`dotnet run -c Release --project src/Sharp86`); a Debug build is many times slower (see
*CPU performance*).
With `--no-gui` everything stays headless, as described next.

### CPU performance: interpreter and dynamic recompiler

Hot x86 code is compiled to native code (`src/Sharp86.Core/Cpu/Jit`); everything else is interpreted.

* **Dispatcher** (`BlockJit`): counts how often an address is reached by a jump. After 16 jumps the code there is
  compiled into a *block*; later visits run the block. Blocks are found through a direct-mapped cache.
* **Compiler** (`BlockCompiler`): decodes up to 128 instructions (`Decoder`) and emits one .NET method per block
  with `DynamicMethod`; the .NET JIT makes native code (x64 or ARM64) out of it. Conditional jumps do not end a
  block, and jumps back into the block become real loops (they return to the dispatcher every 20000 instructions,
  so timers and audio callbacks still run).
  * The 8 registers live in locals and are stored back to `X86Cpu.R` when the block exits. No register local is
    live across a call: calls into the CPU (slow memory path, rare helpers) store the registers before and reload
    them after. Values live across calls would need callee-saved host registers, of which there are too few, and the
    .NET JIT would spill the registers to the stack in the hot path as well.
  * Memory accesses check the page table inline and read/write host memory directly. Only the slow path (unmapped
    page, page boundary, page with compiled code) calls the CPU, which raises faults exactly like the interpreter
    (registers stored, EIP at the faulting instruction).
  * Flags use the interpreter's lazy record. A `Jcc`/`SETcc`/`CMOVcc` after `CMP`/`TEST`/`SUB`/`ADD`/… in the same
    block compares the operands kept in locals, and a liveness analysis over the block (loops included) writes the
    record only where another path can still read it (e.g. in a `SUB ECX,1 / JNZ` loop it is written only when the
    block is left). INC/DEC, SHL/SHR/SAR by a constant and IMUL compute their flags inline too, and ADC/SBB/INC/DEC
    take CF from the previous producer's locals, so typical integer loops make no calls at all.
  * Translated: ALU (8/32 bit), MOV, MOVZX/MOVSX, LEA, PUSH/POP, INC/DEC, TEST/NOT/NEG, shifts, IMUL, CDQ/CWDE,
    XCHG, SETcc, CMOVcc, LEAVE, Jcc/JMP/CALL/RET (direct and indirect), and the 16-byte SSE moves
    (MOVDQA/MOVDQU/MOVAPS/MOVUPS, used by the C runtime's memcpy). All other instructions (x87, other SSE,
    16-bit operands, string instructions, MUL/DIV, …) are executed by the interpreter from inside the block.
* **Self-modifying code:** pages with compiled code are marked in the page table (`Memory.MarkCode`). A write to
  such a page (by guest code or by an API) drops its blocks; a block that writes its own code leaves right after
  the instruction. Pages that are rewritten more than 32 times are only interpreted. Unmapping drops blocks too.
* `SHARP86_JIT_THRESHOLD=1` compiles everything at the first jump (to test the compiler with the test suite),
  `SHARP86_JITLOG=1` reports blocks that cannot be compiled.

The interpreter itself is tuned as well: flat memory (one host reservation, a guest address is an offset from a
base pointer, `HostVm`), instruction fetch straight from host memory, lazy flags and fast paths for frequent 32-bit
instructions (`Fast.cs`).

`tests/bin/cpu_bench.exe [scale]` measures integer, memory, call, sort, byte and x87 work and prints a checksum per
part (it must not change); `tests/bin/jit_test.exe` checks flag-heavy loops and self-modifying code. Results on the
development VM (Release build):

| | interpreter (`--no-jit`) | with recompiler |
|---|---|---|
| cpu_bench 5: `alu` / `mem` / `calls` / `fpu` | 2172 / 228 / 1084 / 664 ms | 86 / 28 / 270 / 690 ms |
| Worms Armageddon main menu, 30 s | 138 MIPS, CPU-bound | ≈ 260 MIPS, CPU ≈ 30 % (waits for the next frame) |

(Before the interpreter optimizations WA's menu ran at 75 MIPS; `alu` took 430 ms before INC/DEC, shifts and IMUL
were translated inline.) WA's hottest loops (8→32-bit conversion, sprite blits) already run completely translated at
about 8 host cycles per pixel; the inline page checks of the memory accesses are most of that. For Worms Armageddon the renderer "DirectDraw (8-bit)"
(registry `Renderer`=0) is the fastest choice (WA offers it only up to Windows 7: choose it once with `--winver 7`, the
setting is kept): WA then skips its own 8→32-bit conversion of every frame and Sharp86
converts with the palette when presenting (in a match at 1600x1000 about 15 % less CPU time than "DirectDraw (32-bit)").
x87/SSE code is still interpreted; blocks that would be mostly interpreted are not compiled. A Debug build disables JIT optimizations and is several times
slower.

### Windows, messages and dialogs (headless)

`Sharp86.User32` contains a complete window manager without a screen (`User32.cs` and the `User32.Window*.cs`, `User32.Message*.cs` files):
window classes, windows with parent/owner/z-order, the message queue (posted messages, `WM_QUIT`,
`WM_PAINT`, `WM_TIMER` in Windows priority order), `SendMessage` with ANSI/UTF-16 conversion,
subclassing, `DefWindowProc`, timers, focus and activation, hooks (`SetWindowsHookEx`), menus, scroll bar state, the clipboard and
the system control classes `BUTTON`, `EDIT`, `STATIC`, `LISTBOX` and `COMBOBOX`. Dialogs are created from
`DIALOG`/`DIALOGEX` templates with `DefDlgProc` and a modal loop. Resources (strings, menus, dialogs,
accelerators, bitmaps, icons) are read from the module's `.rsrc` section (`src/Sharp86.Core/Loader/PeResources.cs`),
which also serves kernel32's `FindResource`/`LoadResource`.

Every window draws into an off-screen bitmap of its client area, so `BeginPaint`/`GetDC` return real
`gdi32` DCs and all drawing really happens; `--screenshot` composes the main window (frame, caption,
menu bar, client area, child windows) into a BMP file. Geometry follows Windows 10 at 96 DPI
(1920x1080 screen, caption 23 px, sizing frame 8 px, menu bar 20 px).

Hooks are called where Windows calls them: `WH_CBT` on window creation, destruction, activation and
focus (MFC subclasses every window in `HCBT_CREATEWND`), `WH_CALLWNDPROC`/`WH_CALLWNDPROCRET` around
`SendMessage`, `WH_GETMESSAGE` in `GetMessage`/`PeekMessage`, and `WH_MSGFILTER` in dialog loops and
`CallMsgFilter`. Keyboard, mouse and journal hooks are accepted but never called.

There is no keyboard or mouse input. When a program waits in `GetMessage` (or a modal dialog loop) and
nothing could ever produce another message — no timers, posted messages or audio callbacks — Sharp86
takes the screenshot (if requested) and closes the window with `WM_CLOSE`, just as a user clicking ✕
would. A modal dialog thereby ends with `IDCANCEL`; well-behaved programs then exit normally.

### DirectDraw

`Sharp86.Ddraw` implements the DirectDraw interfaces of versions 1, 2, 4 and 7 as COM objects. Surfaces live in
guest memory, so `Lock` returns pointers straight into them; `Blt`/`BltFast` (stretching, colour fills, source
and destination colour keys, clippers), flipping chains, 8-bit palettes and `GetDC` (a GDI DIB section on the
surface memory) run in .NET. `SetDisplayMode`/`ChangeDisplaySettings` change the virtual screen (and
`GetSystemMetrics`); in exclusive mode the cooperative window is resized to the display mode. The primary surface
is converted into the window's off-screen bitmap, so `--screenshot` shows the picture. Direct3D is not available
(`QueryInterface` for `IDirect3D*` fails), so programs use their DirectDraw path.

### How an API call is intercepted

1. At start-up the `ApiRegistry` scans the DLL projects for classes marked with `[Dll(...)]` and
   registers their methods marked with `[Export]`, `[ExportAnsiAndWide]` or `[ComMethod]`.
2. The loader reads the EXE's import table. Every function gets a thunk address
   (starting at `0xF0000000`) that is written into the IAT.
3. When guest code executes e.g. `call [__imp__WriteFile@20]`, EIP lands in the thunk range and the
   runtime calls `Kernel32.WriteFile(...)`. The parameters of the method define what is read from the guest
   stack (`uint`/`int`/`bool` = 4 bytes, `double`/`long`/`ulong` = 8 bytes). The return value goes to
   EAX (or EDX:EAX or ST0). For stdcall the arguments are popped, for cdecl they are not.
4. Unimplemented functions terminate the process with a clear message
   naming DLL, function and caller (e.g. `USER32.dll!DdeInitializeA`). `GetProcAddress` returns `NULL` for unknown
   functions, just like Windows.
5. Callbacks into the guest (qsort comparator, atexit, thread start, SEH handlers, DllMain) go through
   `Emulator.CallGuest`.

### Adding a new API

Add a method to the matching topic file of the DLL class, e.g. in `src/Sharp86.User32/User32.MessageBox.cs`:

```csharp
    [Export]
    public static bool MessageBeep(uint type) { E.Console.WriteText(false, "\a"); return true; }
```

* `using static Sharp86.Api.W;` provides `E` (emulator), `M` (memory), `CPU`, `A(p)`/`U(p)`
  (read an ANSI/UTF-16 string) and error helpers such as `FailB(ERROR_FILE_NOT_FOUND)`.
* C runtime functions are cdecl: `[Dll("msvcrt.dll", Cdecl = true)]` on the class; single methods can deviate with
  `[Cdecl]` or `[Stdcall]`.
* Functions with an ANSI and a Unicode version: one method with `[ExportAnsiAndWide]`, named without the suffix.
  `RegOpenKey` is exported as `RegOpenKeyA` and `RegOpenKeyW`; a last parameter `bool wide` is true for the W version and not
  read from the stack. `Utf16OrAnsi(p, wide)` reads the matching string, `Out` and `WriteString` write it. The summary
  names both exports, so a search for the API name finds the method (see `Advapi32.Registry.cs`).
* Different or additional export names: `[Export("??2@YAPAXI@Z")]` on the method.
* Functions that programs import by number: `[Export]` and `[Ordinal(23)]` on the method (see `Sharp86.Wsock32`).
* Variadic functions take a first parameter `ApiCall c` and read arguments with `c.Args(n)`.
* For a new DLL: create the project `src/Sharp86.<Dll>` with the class `<Dll>`, add it to the solution, reference it from the
  main project and register it in `ApiModules.All` (`src/Sharp86/ApiModules.cs`).

`--imports` immediately shows which functions a program is still missing.

## Tests

The folder `tests` holds small Windows programs written for Sharp86 (`tests/src`), the EXEs built from them
(`tests/bin`) and two scripts:

```
tests/run-tests.sh                          # all tests (builds Sharp86 in Release first if needed)
SHARP86_JIT=0 tests/run-tests.sh            # interpreter only
SHARP86_JIT_THRESHOLD=1 tests/run-tests.sh  # recompiler compiles all code at the first jump
tests/build-tests.sh                        # rebuild the EXEs (brew install mingw-w64 llvm)
```

`run-tests.sh` starts every program headless (`--no-gui --no-sound`) on a fresh, temporary drive C: and compares
its exit code and a line of its output with the expected value; at the end it prints `N passed, M failed`.
Run it in all three modes after changes to the CPU or the recompiler: interpreter and recompiler must produce the
same results. `EMU="dotnet path/to/Sharp86.dll" tests/run-tests.sh` tests another build.

`build-tests.sh` needs MinGW-w64 (i686) for most programs and clang/lld for the MSVC ABI tests (C++ exceptions,
`__try/__except`, imports by ordinal, delay loading); these link against import libraries generated from the `.def`
files in `tests/src`, so no Microsoft SDK is needed. The checksums printed by `cpu_bench.exe` and `jit_test.exe`
must not change; the times printed by `cpu_bench.exe [scale]` are the benchmark used in "CPU performance".

To add a test: put the source into `tests/src`, add a build line to `build-tests.sh` and a
`check <name> <exit code> "<expected output line>" ["<stdin>"]` line to `run-tests.sh`.

## What works (tested)

`tests/run-tests.sh` runs 29 Windows programs (see "Tests") that cover:

* programs without a C runtime, with msvcrt (MinGW) and with the UCRT (like Visual Studio 2015+)
* printf/scanf including floating point, files (fopen/CreateFile/FindFirstFile), environment, time
* C++ with STL, iostream, virtual functions and exceptions (GCC/DWARF)
* MSVC ABI: `__try/__except/__finally` and C++ exceptions via `__CxxFrameHandler3`
  (destructors during unwinding, catch by value/reference/base class, `catch(...)`, `throw;`)
* access violations and division by zero as SEH exceptions, `SetUnhandledExceptionFilter`
* x87 and SSE2 code, setjmp/longjmp, own DLLs next to the EXE (incl. DllMain, LoadLibrary, GetProcAddress)
* WinSock via `wsock32.dll` and `ws2_32.dll`, imported by name or by ordinal (the two DLLs use different
  ordinals for `ioctlsocket`/`inet_addr`/`inet_ntoa`)
* WinSock 2: `getaddrinfo`/`getnameinfo`, `inet_pton`/`inet_ntop` incl. IPv6,
  `WSAStringToAddress`/`WSAAddressToString`, WSA events with `WSAWaitForMultipleEvents`, `WSAPoll`
* `winmm.dll`: `timeGetTime`, periodic/one-shot `timeSetEvent` callbacks (also in busy loops),
  `waveOut*` with function and event callbacks and correct timing, `PlaySound`, writing and reading
  WAV files with `mmio*`
* DirectSound: device enumeration, primary and secondary buffers, `Lock`/`Unlock`, one-shot and
  looping playback, volume/pan/frequency, play/write cursors, position notifications, duplicates,
  3D listener/buffer parameters, reference counting
* `gdi32.dll`: device contexts (`CreateCompatibleDC`, `SaveDC`/`RestoreDC`, `GetDeviceCaps`),
  bitmaps & `CreateDIBSection` backed by guest memory, `BitBlt`/`StretchBlt`/`PatBlt` with full
  ROP3, `GetDIBits`/`SetDIBits`, pens/brushes (incl. hatch & pattern), lines/polygons/ellipses/flood
  fill, regions & clipping, TrueType fonts of macOS (StbTrueTypeSharp, smoothed; embedded 8×16 bitmap font for `System` and as fallback) (`TextOut`, `GetTextMetrics`,
  `EnumFontFamiliesEx`), paths, coordinate transforms & palettes
* Win32 GUI programs: `RegisterClassEx`, a main window with a menu from resources, child controls
  (button, sorted list box, edit, static), `WM_CREATE`/`WM_SIZE`/`WM_PAINT`/`WM_TIMER`/`WM_COMMAND`,
  `GetMessage`/`DispatchMessage` loop with accelerators, `LoadString`, A/W text conversion, `PostQuitMessage`
* dialogs from `DIALOG` and `DIALOGEX` resources: modal (`DialogBoxParam`, result of `EndDialog`) and
  modeless (`CreateDialogParam`), `SetDlgItemText`/`CheckDlgButton`/`IsDlgButtonChecked`, `WM_CLOSE` → `IDCANCEL`
* MSVC delay-load imports (`/DELAYLOAD`): resolved through `LoadLibrary`/`GetProcAddress`; a missing function is
  reported by name instead of as a bare exception 0xC06D007F
* system APIs: file mappings (file-backed with write-back, named shared memory), global/local atoms,
  Toolhelp snapshots (processes, modules, threads), resource enumeration, `win.ini` profile functions,
  `OpenFile`, Windows 3.1 registry functions (`RegSetValue`/`RegQueryValue`/`RegEnumKey`), `VkKeyScan`
* Worms Armageddon 3.8.1 (MFC, LEADTOOLS, delay-loaded DLLs, DirectDraw renderer) runs in the MonoGame window:
  animated title screen, then the main menu after a key press (`--reg Tweaks/Renderer_DirectDraw_32bit.reg`)
* DirectDraw: exclusive 8-bit fullscreen with a flipping chain, palette, colour-keyed and stretched blits,
  colour fills and GDI text on a surface; windowed 32-bit with `IDirectDraw7`, a clipper and a blit to the screen
* hooks the way MFC uses them: a `WH_CBT` chain (`CallNextHookEx`) that subclasses windows in `HCBT_CREATEWND`,
  `WH_CALLWNDPROC`, `WH_GETMESSAGE` (modifying the message), `CallMsgFilter`, `UnhookWindowsHookEx`
* `MessageBox` as a native macOS dialog (via `osascript`), INI files, console colours, stdin input
* real MSVC-built programs (the Python launchers from pip/setuptools) run through the complete CRT
  initialisation up to their `CreateProcess` call

## Limitations

* **Windows are composed into one MonoGame window** (no real macOS windows per Win32 window); menus cannot be
  opened with the mouse yet. With `--no-gui` there is no input and a program that waits for input gets `WM_CLOSE`. Fonts come from `/System/Library/Fonts/Supplemental`; a missing font is replaced by Arial, Times New Roman or Courier New. Common controls
  (`comctl32.dll`), Direct3D and OpenGL are missing (`opengl32.dll` only reports that it is unavailable). A real display backend (e.g. MonoGame) can later blit the
  window surfaces and feed input into the message queue.
* **Threads run sequentially**: `CreateThread` runs the thread function to completion immediately.
  Programs that need real parallelism are terminated with a deadlock message.
* **No network.** Everything that works without a network is real: `WSAStartup`/`WSACleanup`, `gethostname`,
  byte-order and address conversions (`htons`, `inet_addr`, `inet_pton`, `WSAStringToAddress`, …), WSA events,
  and name resolution for numeric addresses, `localhost` and the own host name (`getaddrinfo`,
  `gethostbyname`, …) plus built-in protocol and service tables (`getservbyname("http")`). `socket`/`WSASocket`
  return `INVALID_SOCKET` with `WSAENETDOWN`, other host names fail with `WSAHOST_NOT_FOUND`, and all calls on
  sockets fail with `WSAENOTSOCK`. As on Windows, `wsock32.dll` is a thin compatibility layer: its functions
  forward to the implementation in `Sharp86.Ws2_32`.
* **Audio** plays through MonoGame/OpenAL; with `--no-sound` or `--no-gui` streams stay silent (but keep their timing).
  DirectSound 3D parameters are stored but not applied, effects (`SetFX`) and capture are not supported,
  and COM creation via `CoCreateInstance`/`DllGetClassObject` is not available yet. MIDI, MCI (CD audio, video),
  mixer, recording and joysticks are stubs that report "no device".
* **No child processes** (`CreateProcess`, `system()` except `cls`/`pause`/`echo`, `_spawn`, `_popen`).
* **32-bit (x86) only.** 64-bit, 16-bit and DOS programs are rejected with a message.
* **Recompiler for integer code only**: frequently run blocks are translated to IL (see "CPU performance"),
  x87 floating point is still interpreted.
* x87 computes internally with 64-bit doubles instead of 80 bits; MMX, SSE3+ and AVX are missing
  (CPUID reports SSE2 only).
* About 2,840 of the most common functions plus the DirectSound COM methods are implemented. If one is missing, Sharp86 names it when
  it is called.
* Files are written without `\n` → `\r\n` conversion (`\r\n` is turned into `\n` when reading).
* The registry only exists in memory while the program runs.

## Disclaimer

* Sharp86 is an independent hobby project. It is not affiliated with, endorsed by or connected to
  Team17, Microsoft or any other company. "Worms Armageddon" is a trademark of Team17; "Windows" and
  "DirectX" are trademarks of Microsoft. The names are only used to describe what Sharp86 is for.
* Sharp86 contains no game data and no code or files from Windows or Worms Armageddon. To play,
  you need your own legally purchased copy of the game (e.g. from GOG).
* The Windows API was reimplemented from its public documentation and by observing the behaviour of
  the program at run time; no code from Wine, ReactOS or Windows was used.
* Most of the code was written with the help of an AI assistant (Claude by Anthropic).
* The software is provided "as is", without warranty of any kind (see `LICENSE`).

## License

MIT, see [LICENSE](LICENSE).
