using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __getmainargs
{
    public static int Call(uint pArgc, uint pArgv, uint pEnv, int wildcard, uint startInfo)
    {
        EnsureInit();
        M.Write32(pArgc, M.Read32(_data + O_argc));
        M.Write32(pArgv, M.Read32(_data + O_argv));
        M.Write32(pEnv, M.Read32(_data + O_environ));
        return 0;
    }
}
