# CLAUDE.md

Sharp86 runs 32-bit Windows programs on macOS: an x86 emulator in C# (.NET 10) with simulated Windows DLLs. The goal is
to play **Worms Armageddon** 3.8.1 ("WA"). `README.md` describes the architecture, the options, the DLL layout, how to
add an API and the limitations: read it first. This file holds what is not in there: conventions, pitfalls, how to
verify changes, and decisions already made.

## Conventions

- Code, comments, README and commit messages are in **English**.
- One topic per commit.
- Never test on a real game folder or on the default drive C: (`~/.sharp86/drive_c`): the game writes settings, logs and
  replays. Use copies, see "Testing with the game".

## Build and test

```
dotnet build src/Sharp86.slnx -c Release      # must end with 0 warnings
bash tests/run-tests.sh                       # must end with "49 passed, 0 failed"
```

- The tests use the **Release** build and do not rebuild it: build first. They run without a window and without sound.
- After changes to the CPU or the recompiler, also run the tests with `SHARP86_JIT=0` and `SHARP86_JIT_THRESHOLD=1`.
- After changes to windows, drawing, input or the host, also run with a window:
  `dotnet src/Sharp86/bin/Release/net10.0/Sharp86.dll --windowed --no-sound --close-after 4000 tests/bin/<name>.exe`
  (`win32_gui_test` exits with 42, `ddraw_test` with 0).
- The test EXEs are checked in. Rebuilding them needs MinGW-w64 and LLVM; without these, no new guest test can be added.
  Use a .NET harness instead (below).

Debug switches (environment variables): `SHARP86_INPUTLOG=1` (input messages and their target window),
`SHARP86_MOUSELOG=1` (window and mouse geometry), `SHARP86_JITLOG=1` (blocks that cannot be compiled), `SHARP86_JIT=0`,
`SHARP86_JIT_THRESHOLD=<n>`. `--trace` logs every API call.

### Harness in .NET

For behaviour the test EXEs do not cover, write a small console project **outside the repository** that references
`src/Sharp86/bin/Release/net10.0/Sharp86.*.dll`:

- `new Emulator(new EmulatorOptions { ExePath, Args, CDrive, NoGui = true, Host, ApiAssemblies, Locale })`, then `Load()`
  and `Run()`. `ApiAssemblies` are the assemblies of the DLL projects (`ApiModules.All` is internal).
- A custom `IHostDisplay` whose `Present` runs your code on the emulator thread, while the game is running. From there,
  `emu.CallGuest(address, args…)` can call functions of the EXE itself.
- For refactorings, compare old and new: build both versions, make the same calls (also random ones) in both and diff the
  output; compare the list of registered exports as well. The refactorings so far were verified this way.

### Testing with the game

1. Copy the game folder and `drive_c`. The registry file `drive_c/windows/sharp86-registry.reg` contains the path of the
   game: change it to the copy, or the copy writes into the original.
2. Run inside the copy:
   `dotnet …/Sharp86.dll --no-gui --no-sound --stats --c-drive <copy> --close-after 20000 WA.exe`
3. `WA.exe /play <replay.WAgame> /quiet` plays a recorded match with graphics; `/getlog` computes it without rendering as
   fast as possible and writes a log. This is **deterministic**: the log must be identical before and after a change,
   which makes it the best regression test for the CPU and a good benchmark. Paths for the game are Windows paths
   (`Z:\` is the root of the Mac).

## Code style

StyleCop.Analyzers is active in all projects (`src/Directory.Build.props`, `src/stylecop.json`); **0 warnings** is a rule.
The disabled rules are listed there with their reasons. What matters most when writing code:

- `this.` for instance members, no `_` prefix, braces always, parentheses for mixed operators, trailing commas.
- Order of members: constants, fields, constructors, properties, methods, nested types; within a kind public before
  private, static before instance. So private helper methods come **after** the exported functions.
- Methods that only call one method are written with `=>`. Tuple element names are PascalCase.
- Full XML documentation only in `Sharp86`, `Sharp86.Core` and `Sharp86.Host.MonoGame`. One type per file there.
- DLL files: 200 to 400 lines, split by topic before about 500.
- Optional output pointers: `M.WriteOptional16/32/64(p, value)` instead of `if (p != 0) { … }`.
- A/W pairs: one method with `[ExportAnsiAndWide]`, both API names in the summary. Pairs with different ordinals or really
  different code stay separate (e.g. `lstrcpy`, `GetStringType`, `LCMapString`, `WriteConsole`, the `Wsock32` ones).

## Pitfalls

- **`BlockCompiler` finds fields and methods of `X86Cpu` by name** (`F("R")`, `M("JitRead8")`). Renaming them compiles, but
  fails at run time.
- **Order of static initializers:** moving static fields (StyleCop's order) can make them read others that are still null.
  `Ddraw` and `Dsound` therefore have the COM method lists as properties (`=> [...]`), not as fields.
- **.NET exceptions in an API end the emulator.** A program expects an error code: catch what a file or stream operation can
  throw and set the Windows error. Example: Microsoft's `fopen("w+")` seeks to 1 byte before the end even in an empty
  file and needs `ERROR_NEGATIVE_SEEK`.
- **WA has its C runtime linked statically**, so its `fopen`, `fseek` … arrive as `Kernel32` calls (`CreateFile`,
  `SetFilePointer`), not in `Msvcrt`.
- **Threads:** the emulator runs on a worker thread, the MonoGame window on the main thread. MonoGame's
  `DynamicSoundEffectInstance` is not thread-safe (it crashed with "Queue empty."), so streams use their own OpenAL device
  and context (`OpenAl.cs`, `MonoGameStream.cs`), independent of the window. Do not go back to MonoGame's class.
- "the window could not be opened" is also printed if the window fails later, while the program is running.
- `Mouse.GetState` also reports clicks that go to other programs, so `Sharp86Game` ignores the mouse while its window is
  inactive.
- SDL functions MonoGame does not offer are called directly (`SdlDisplay.cs`), on the main thread only.

## Performance: what was measured

Measured with the game, headless, on one Mac (December 2026):

- In a match Sharp86 waits for the next frame about 60 % of the time. The rest is mostly WA's own code in compiled blocks
  (two loops at `005A28F7`/`005A2902` need about 40 %), the .NET JIT about 11 %. API dispatch does not matter.
- A higher JIT threshold (1000 instead of 16) saves about 10 % CPU time in a match, 18 % in the menu and a third with
  `/getlog`. It was decided to keep 16. To try it: `SHARP86_JIT_THRESHOLD=1000`.
- No measurable gain: `REP STOS` with `Span.Fill`, window lists without nested iterators, `Dispatch` with
  `BindingFlags.DoNotWrapExceptions`, the .NET settings TieredPGO, TieredCompilation and QuickJitForLoops.
- `sample <pid>` together with `DOTNET_PerfMapEnabled=1` (writes `/tmp/perf-<pid>.map`) shows where the time goes.

## Design decisions

Alternatives were considered for these points; the result:

- `using Sharp86.Runtime` and `using static Sharp86.Api.W` stay in every file (no global usings).
- Handle checks stay as `var dc = GetDc(hdc); if (dc == null)`, not `is not { } dc`.
- The similar code in the GDI arc functions, `CombineRegions` and `CFormat` (`Printf`/`Scanf`) stays as it is.
- Keys are not released when the window loses the focus.
- StyleCop: SA1101, SA1309 and SA1503 stay on; SA1401 and SA1512 stay off.

## Known gaps

Found in passing and not fixed yet:

- `PathIsUNC` (`Shlwapi.Path.cs`) compares with four backslashes, so real UNC paths (`\\server`) are not recognized.
- `GetProfileStringW` is missing (only the A version exists).
- `scanf` does not know `%I32d`, `printf` does.
- The program icon ignores PNG images and later changes (`WM_SETICON`).
- README, "Limitations" says the registry only exists in memory. That is outdated: it is saved in
  `sharp86-registry.reg`.
- Not tested: the window icon on Windows and Linux, and WA's network diagnostics in the game itself (the crash when it
  creates `User\diagnose.txt` is fixed and was verified with WA's own `fopen`).
