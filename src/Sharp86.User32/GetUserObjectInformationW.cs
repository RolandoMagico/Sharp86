using System.Diagnostics;
using System.Security.Cryptography;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

[Dll("user32.dll")]
public static class GetUserObjectInformationW
{
    public static bool Call(uint h, int index, uint info, uint len, uint needed)
    {
        if (index == 1 && len >= 12)
        {
            M.Fill(info, 0, 12);
            M.Write32(info + 8, 1);
        } // WSF_VISIBLE

        if (needed != 0)
            M.Write32(needed, 12);
        return true;
    }
}
