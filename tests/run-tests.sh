#!/bin/sh
# Runs all test EXEs in the emulator and checks exit code and expected output.
cd "$(dirname "$0")/.."
DLL=src/Sharp86/bin/Release/net10.0/Sharp86.dll
[ -f "$DLL" ] || dotnet build src/Sharp86.slnx -c Release >/dev/null || exit 1
CDRIVE=$(mktemp -d)   # fresh drive C: (and registry) for every test run
trap 'rm -rf "$CDRIVE"' EXIT
EMU="${EMU:-dotnet $DLL} --c-drive $CDRIVE"
pass=0; fail=0
check() { # name expected_exit_code expected_text [stdin]
  out=$(printf "${4:-}" | $EMU --no-gui --no-sound tests/bin/$1.exe arg1 2>&1); code=$?
  if [ "$code" = "$2" ] && printf "%s\n" "$out" | grep -qF "$3"; then echo "OK    $1"; pass=$((pass+1));
  else echo "FAIL  $1 (exit $code)"; printf "%s\n" "$out" | tail -5 | sed 's/^/        /'; fail=$((fail+1)); fi
}
check hello_raw    42 "ohne C-Runtime"
check hello        7  "sscanf: 10+20=30 wort"
check hello_ucrt   7  "Gleitkomma: 3.141593 0.667 1.234568e+04"
check misc_test    0  "Primzahlen < 200000: 17984"
check cpu_bench    0  "total  EA56DA33"
check jit_test     0  "flags 83B91375"
check jit_test     0  "flagops CD224A5C"
check sse_test     0  "ints=11,22,33,44 pd=0.250,3.000"
check cpp_test     0  "out_of_range gefangen"
check cpp_ucrt     0  "Ausnahme gefangen: Division durch Null!"
check dll_test     0  "per GetProcAddress: 42, Aufrufe=101"
check seh_test     5  "Unhandled-Filter: 0xC0000094"
check gui_test     0  "INI: Farbe=blau, Zahl=77" "1\n"
check input_test   127 "Hallo Ada, in 10 Jahren bist du 46." "Ada\n36\n"
check msvc_eh_test 0  "Lebende Guards: 0"
check msvc_seh_test 0 "__except: Division durch 0 abgefangen"
check wsock_test   0  "socket=INVALID_SOCKET error=10050"
check wsock_ordinal_test 0 "ntoa=10.0.0.1 cleanup=0"
check ws2_test     0  "getaddrinfo(localhost,http)=0 entries=1 addr=127.0.0.1 port=80"
check ws2_test     0  "WSAStringToAddress=0 WSAAddressToString=0 text=10.1.2.3:8080"
check ws2_test     0  "events: timeout=258 signaled=1 still=1 close=1"
check ws2_ordinal_test 0 "ioctlsocket=-1 err=10038 ntoa=192.168.0.7 cleanup=0"
check gdi32_test   0  "clip_out=0xFFFFFF clip_in=0x00FF00"
check gdi32_test   0  "text=16x16 fonts=7"
check win32_gui_test 42 "listbox: count=3 first=Apple selected=Banana"
check win32_gui_test 42 "WM_DESTROY: paints>=1:1 ticks=3 clicks=1"
check win32_gui_test 42 "message loop ended: wParam=42 IsWindow=0"
check dialog_test  0  "auto dialog returned 77"
check dialog_test  0  "about: init lParam=1234 title=\"About Sharp86\" name=\"Sharp86 user\" checked=1"
check dialog_test  0  "about dialog returned 2"
check hook_test    0  "cbt create: first=1 second=1 subclassed msgs=2 callwnd WM_CREATE=1 activate=1"
check hook_test    0  "subclass saw WM_USER 99"
check hook_test    0  "unhook=1 again=0"
check system_test  0  "mapping: unmap=1 size=4096 read=\"mapped data\""
check system_test  0  "atoms: same=1 name=Sharp86Atom found=1 refcount=1 gone=1 int=1"
check system_test  0  "files: case=1 dibsection=84 pixel=0x112233 comctl=1 progress=1"
check system_test  0  "toolhelp: processes=4 self=1 main=1 modules>2=1"
check ddraw_test   0  "ddraw: create=0x0 modes=45 screen=640x480 window=640x480"
check ddraw_test   0  "pixels: sprite=2 hole=52 stretched=2 hole2=145 gradient=128 text=1 result=0x0"
check ddraw_test   0  "windowed: primary=1920x1080x32 inside=0x3366cc clipped=1 result=0x0"
check delayload_test 127 "delay-loaded function USER32.dll!DdeInitializeA not found"
check delayload_test 127 "delay-loaded MessageBeep=1"
check system_test  0  "registry: query=0 \"default value\" len=14 enum0=0 \"Sharp86\" enum1=259"
BASE_EMU="$EMU"
EMU="$BASE_EMU --reg tests/src/registry_test.reg"
check registry_test 0 "renderer=0/1 type=4 name=0 \"A \"quoted\" C:"
EMU="$BASE_EMU"
check registry_test 0 "runs=2"
check winmm_test   0  "waveOut: open=0 opened=1 done=2 duration_ok=1 position=8820 close=0 closed=1"
check dsound_test  0  "play: status=17 first_event=0 half_ok=1 stop_event=0 full_ok=1 status_after=16"
check dsound_test  0  "stream: advancing=1 play<=write=1 step_ok=1"
check dsound_test  0  "replay: status=17 stop_event=0"
echo "$pass passed, $fail failed"
[ $fail = 0 ]
