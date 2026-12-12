/* kernel32/advapi32/user32 system APIs: file mappings, atoms, Toolhelp, resource languages, win.ini, OpenFile, registry */
#include <windows.h>
#include <tlhelp32.h>
#include <commctrl.h>
#include <stdio.h>
#include <string.h>

static int langs;
static BOOL CALLBACK OnLang(HMODULE m, LPCSTR type, LPCSTR name, WORD lang, LONG_PTR lp) { langs++; return TRUE; }

int main(void) {
    char tmp[MAX_PATH], path[MAX_PATH];
    GetTempPathA(sizeof tmp, tmp);
    sprintf(path, "%ssharp86_map.bin", tmp);

    /* file mapping: write through a view, read the file back */
    HANDLE f = CreateFileA(path, GENERIC_READ | GENERIC_WRITE, 0, NULL, CREATE_ALWAYS, 0, NULL);
    HANDLE map = CreateFileMappingA(f, NULL, PAGE_READWRITE, 0, 4096, NULL);
    char *view = MapViewOfFile(map, FILE_MAP_WRITE, 0, 0, 0);
    strcpy(view, "mapped data");
    BOOL unmapped = UnmapViewOfFile(view);
    CloseHandle(map);
    DWORD size = GetFileSize(f, NULL);
    char back[16] = {0}; DWORD n;
    SetFilePointer(f, 0, NULL, FILE_BEGIN);
    ReadFile(f, back, 11, &n, NULL);
    CloseHandle(f);
    DeleteFileA(path);
    printf("mapping: unmap=%d size=%lu read=\"%s\"\n", unmapped, size, back);

    /* shared memory by name */
    HANDLE s1 = CreateFileMappingA(INVALID_HANDLE_VALUE, NULL, PAGE_READWRITE, 0, 100, "Sharp86Shared");
    int *a = MapViewOfFile(s1, FILE_MAP_ALL_ACCESS, 0, 0, 0);
    *a = 1234;
    HANDLE s2 = CreateFileMappingA(INVALID_HANDLE_VALUE, NULL, PAGE_READWRITE, 0, 100, "Sharp86Shared");
    DWORD exists = GetLastError();
    int *b = MapViewOfFile(OpenFileMappingA(FILE_MAP_READ, FALSE, "Sharp86Shared"), FILE_MAP_READ, 0, 0, 0);
    printf("shared: value=%d already_exists=%d\n", *b, exists == ERROR_ALREADY_EXISTS && s2 != NULL);

    /* atoms */
    ATOM at = GlobalAddAtomA("Sharp86Atom");
    ATOM again = GlobalAddAtomA("SHARP86ATOM");
    char name[32]; GlobalGetAtomNameA(at, name, sizeof name);
    ATOM found = GlobalFindAtomA("sharp86atom");
    GlobalDeleteAtom(at);
    ATOM still = GlobalFindAtomA("Sharp86Atom");
    GlobalDeleteAtom(at);
    ATOM gone = GlobalFindAtomA("Sharp86Atom");
    printf("atoms: same=%d name=%s found=%d refcount=%d gone=%d int=%d\n", at == again && at >= 0xC000, name, found == at, still == at, gone == 0,
           GlobalAddAtomA("#42") == 42);

    /* Toolhelp: find ourselves */
    HANDLE snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    PROCESSENTRY32 pe = { sizeof pe };
    int procs = 0, self = 0;
    for (BOOL ok = Process32First(snap, &pe); ok; ok = Process32Next(snap, &pe)) {
        procs++;
        if (pe.th32ProcessID == GetCurrentProcessId() && strcmp(pe.szExeFile, "system_test.exe") == 0) self = 1;
    }
    CloseHandle(snap);
    snap = CreateToolhelp32Snapshot(TH32CS_SNAPMODULE, 0);
    MODULEENTRY32 me = { sizeof me };
    BOOL m1 = Module32First(snap, &me);
    int mainModule = m1 && me.hModule == GetModuleHandleA(NULL) && strcmp(me.szModule, "system_test.exe") == 0;
    int mods = 1; while (Module32Next(snap, &me)) mods++;
    CloseHandle(snap);
    printf("toolhelp: processes=%d self=%d main=%d modules>2=%d\n", procs, self, mainModule, mods > 2);

    /* resources and locale */
    EnumResourceLanguagesA(NULL, RT_STRING, MAKEINTRESOURCEA(1), OnLang, 0);
    printf("resource languages=%d locale=0x%lx\n", langs, ConvertDefaultLocale(LOCALE_USER_DEFAULT));

    /* win.ini */
    WriteProfileStringA("Sharp86", "Count", "7");
    char ps[16]; GetProfileStringA("Sharp86", "Count", "", ps, sizeof ps);
    WriteProfileSectionA("Sharp86", "A=1\0B=2\0");
    printf("profile: string=%s int=%d section A=%d count=%d\n", ps, GetProfileIntA("Sharp86", "B", -1), GetProfileIntA("Sharp86", "A", -1),
           GetProfileIntA("Sharp86", "Count", -1));

    /* OpenFile */
    OFSTRUCT of;
    HFILE hf = OpenFile("does_not_exist.txt", &of, OF_EXIST);
    printf("OpenFile: missing=%d err=%d\n", hf == HFILE_ERROR, of.nErrCode);

    /* registry, Windows 3.1 style */
    RegSetValueA(HKEY_CURRENT_USER, "Software\\Sharp86\\Old", REG_SZ, "default value", 0);
    char rv[32]; LONG rvlen = sizeof rv;
    LONG q = RegQueryValueA(HKEY_CURRENT_USER, "Software\\Sharp86\\Old", rv, &rvlen);
    HKEY k; RegOpenKeyA(HKEY_CURRENT_USER, "Software", &k);
    char sub[32]; LONG e = RegEnumKeyA(k, 0, sub, sizeof sub);
    LONG e2 = RegEnumKeyA(k, 1, sub + 16, 16);
    printf("registry: query=%ld \"%s\" len=%ld enum0=%ld \"%s\" enum1=%ld\n", q, rv, rvlen, e, sub, e2);

    /* case-insensitive relative paths (the folder is "tests" and "src"), LoadImage with a DIB section, comctl32 */
    DWORD attr = GetFileAttributesA("TESTS\\SRC\\system_test.c");
    sprintf(path, "%ssharp86_img.bmp", tmp);
    BITMAPFILEHEADER bf = { 0x4D42, sizeof bf + 40 + 16, 0, 0, sizeof bf + 40 };
    BITMAPINFOHEADER bi = { 40, 2, 2, 1, 32, BI_RGB };
    DWORD pix[4] = { 0x112233, 0x445566, 0x778899, 0xAABBCC };
    f = CreateFileA(path, GENERIC_WRITE, 0, NULL, CREATE_ALWAYS, 0, NULL);
    WriteFile(f, &bf, sizeof bf, &n, NULL); WriteFile(f, &bi, sizeof bi, &n, NULL); WriteFile(f, pix, sizeof pix, &n, NULL);
    CloseHandle(f);
    HBITMAP img = LoadImageA(NULL, path, IMAGE_BITMAP, 0, 0, LR_LOADFROMFILE | LR_CREATEDIBSECTION);
    DIBSECTION ds;
    int got = GetObjectA(img, sizeof ds, &ds);
    DeleteFileA(path);
    INITCOMMONCONTROLSEX icc = { sizeof icc, ICC_PROGRESS_CLASS };
    BOOL cc = InitCommonControlsEx(&icc);
    HWND progress = CreateWindowExA(0, PROGRESS_CLASSA, "", WS_POPUP, 0, 0, 100, 20, NULL, NULL, NULL, NULL);
    printf("files: case=%d dibsection=%d pixel=0x%lx comctl=%d progress=%d\n", attr != INVALID_FILE_ATTRIBUTES, got,
           got == sizeof ds ? ((DWORD*)ds.dsBm.bmBits)[0] & 0xFFFFFF : 0, cc, progress != NULL);

    /* user32 */
    printf("user32: vk(a)=0x%x vk(A)=0x%x vk(?)=0x%x check=%d desktop=%d\n", VkKeyScanA('a'), VkKeyScanA('A'), VkKeyScanA('?'),
           LOWORD(GetMenuCheckMarkDimensions()), CloseDesktop(OpenInputDesktop(0, FALSE, GENERIC_ALL)));
    return 0;
}
