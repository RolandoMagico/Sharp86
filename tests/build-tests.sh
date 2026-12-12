#!/bin/sh
# Rebuilds the test EXEs. Requires MinGW-w64 (i686) and, for the MSVC ABI tests, clang + lld.
#   macOS:  brew install mingw-w64 llvm
set -e
cd "$(dirname "$0")"
S=src; B=bin; mkdir -p $B
CC=i686-w64-mingw32-gcc; CXX=i686-w64-mingw32-g++
$CC -O2 -nostdlib -e _start@0 -o $B/hello_raw.exe $S/hello_raw.c -lkernel32
$CC -O2 -o $B/hello.exe $S/hello.c
$CC -O2 -o $B/misc_test.exe $S/misc_test.c
$CC -O2 -o $B/cpu_bench.exe $S/cpu_bench.c
$CC -O2 -msse2 -o $B/jit_test.exe $S/jit_test.c
$CC -O2 -msse2 -mfpmath=sse -o $B/sse_test.exe $S/sse_test.c
$CC -O1 -o $B/seh_test.exe $S/seh_test.c
$CC -O2 -o $B/gui_test.exe $S/gui_test.c
$CC -O2 -o $B/input_test.exe $S/input_test.c -luser32
$CC -O2 -o $B/wsock_test.exe $S/wsock_test.c -lwsock32
$CC -O2 -o $B/ws2_test.exe $S/ws2_test.c -lws2_32
$CC -O2 -o $B/gdi32_test.exe $S/gdi32_test.c -lgdi32
i686-w64-mingw32-windres $S/win32_gui_test.rc -O coff -o $B/win32_gui_test.res.o
$CC -O2 -mwindows -o $B/win32_gui_test.exe $S/win32_gui_test.c $B/win32_gui_test.res.o && rm $B/win32_gui_test.res.o
i686-w64-mingw32-windres $S/dialog_test.rc -O coff -o $B/dialog_test.res.o
$CC -O2 -o $B/dialog_test.exe $S/dialog_test.c $B/dialog_test.res.o && rm $B/dialog_test.res.o
$CC -O2 -o $B/hook_test.exe $S/hook_test.c
$CC -O2 -o $B/registry_test.exe $S/registry_test.c
$CC -O2 -o $B/ddraw_test.exe $S/ddraw_test.c -lddraw -ldxguid -lgdi32
i686-w64-mingw32-windres $S/system_test.rc -O coff -o $B/system_test.res.o
$CC -O2 -o $B/system_test.exe $S/system_test.c $B/system_test.res.o -lcomctl32 -lgdi32 && rm $B/system_test.res.o
$CC -O2 -o $B/winmm_test.exe $S/winmm_test.c -lwinmm
$CC -O2 -o $B/dsound_test.exe $S/dsound_test.c -ldsound -ldxguid -lm
$CXX -O2 -static -o $B/cpp_test.exe $S/cpp_test.cpp
$CC -O2 -shared -o $B/mathlib.dll $S/mathlib.c -Wl,--out-implib,/tmp/libmathlib.a
$CC -O2 -o $B/dll_test.exe $S/dll_test.c -L/tmp -lmathlib
# UCRT variant (like Visual Studio 2015+)
$CC -dumpspecs | sed 's/-lmsvcrt/-lucrt/g' > /tmp/ucrt.specs
$CC -specs=/tmp/ucrt.specs -D_UCRT -O2 -o $B/hello_ucrt.exe $S/hello.c
$CXX -specs=/tmp/ucrt.specs -D_UCRT -O2 -static-libgcc -static-libstdc++ -o $B/cpp_ucrt.exe $S/cpp_test.cpp
# MSVC ABI (C++ exceptions via __CxxFrameHandler3, SEH via _except_handler3)
if command -v clang >/dev/null && command -v lld-link >/dev/null; then
  T=$(mktemp -d)
  for d in kernel32 vcruntime140 ucrtbase heap wsock32 ws2_32 user32_delay; do llvm-dlltool -m i386 -k -d $S/$d.def -l $T/$d.lib; done
  clang --target=i686-pc-windows-msvc -O2 -fms-extensions -fexceptions -fcxx-exceptions -fno-stack-protector -c $S/eh_test.cpp -o $T/eh.obj
  lld-link /nologo /entry:mainCRTStartup /subsystem:console /nodefaultlib /out:$B/msvc_eh_test.exe $T/eh.obj $T/kernel32.lib $T/vcruntime140.lib $T/ucrtbase.lib $T/heap.lib
  clang --target=i686-pc-windows-msvc -O1 -fms-extensions -fno-stack-protector -c $S/seh4_test.c -o $T/seh.obj
  lld-link /nologo /entry:mainCRTStartup /subsystem:console /nodefaultlib /out:$B/msvc_seh_test.exe $T/seh.obj $T/kernel32.lib $T/vcruntime140.lib $T/ucrtbase.lib
  # WinSock imported by ordinal only
  clang --target=i686-pc-windows-msvc -O1 -fno-stack-protector -c $S/wsock_ordinal_test.c -o $T/ord.obj
  lld-link /nologo /entry:mainCRTStartup /subsystem:console /nodefaultlib /out:$B/wsock_ordinal_test.exe $T/ord.obj $T/kernel32.lib $T/ucrtbase.lib $T/wsock32.lib
  clang --target=i686-pc-windows-msvc -O1 -fno-stack-protector -c $S/ws2_ordinal_test.c -o $T/ord2.obj
  lld-link /nologo /entry:mainCRTStartup /subsystem:console /nodefaultlib /out:$B/ws2_ordinal_test.exe $T/ord2.obj $T/kernel32.lib $T/ucrtbase.lib $T/ws2_32.lib
  clang --target=i686-pc-windows-msvc -O1 -fno-stack-protector -c $S/delayload_test.c -o $T/delay.obj
  lld-link /nologo /entry:mainCRTStartup /subsystem:console /nodefaultlib /delayload:USER32.dll /out:$B/delayload_test.exe $T/delay.obj $T/kernel32.lib $T/ucrtbase.lib $T/user32_delay.lib
fi
echo "Done: $(ls $B | wc -l) files in $B"
