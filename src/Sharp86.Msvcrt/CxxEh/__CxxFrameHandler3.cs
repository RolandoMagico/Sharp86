using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("__CxxFrameHandler3"), Export("__CxxFrameHandler"), Export("__CxxFrameHandler2")]
public static class __CxxFrameHandler3
{
    public static int Call(ApiCall c, uint rec, uint rn, uint ctx, uint dc)
    {
        uint funcInfo = CPU.R[X86Cpu.EAX];
        uint magic = M.Read32(funcInfo) & 0x1FFFFFFF;
        if (magic < 0x19930520 || magic > 0x19930522)
            return ContinueSearch;
        int maxState = (int)M.Read32(funcInfo + 4);
        uint unwindMap = M.Read32(funcInfo + 8);
        uint nTry = M.Read32(funcInfo + 12), tryMap = M.Read32(funcInfo + 16);
        if ((M.Read32(rec + 4) & EXCEPTION_UNWINDING) != 0)
        {
            if (maxState > 0)
                FrameUnwindToState(rn, unwindMap, -1);
            return ContinueSearch;
        }

        if (M.Read32(rec) != CxxExceptionCode || nTry == 0)
            return ContinueSearch;
        uint obj = M.Read32(rec + 24), throwInfo = M.Read32(rec + 28);
        if (throwInfo == 0) // "throw;" – rethrow the current exception
        {
            if (CurrentExceptions.Count == 0)
                return ContinueSearch;
            (obj, throwInfo) = CurrentExceptions.Peek();
            M.Write32(rec + 24, obj);
            M.Write32(rec + 28, throwInfo);
        }

        int state = (int)M.Read32(rn + 8);
        uint cta = M.Read32(throwInfo + 12);
        int nTypes = (int)M.Read32(cta);
        for (uint t = 0; t < nTry; t++)
        {
            uint entry = tryMap + t * 20;
            int tryLow = (int)M.Read32(entry), tryHigh = (int)M.Read32(entry + 4);
            if (state < tryLow || state > tryHigh)
                continue;
            uint nCatches = M.Read32(entry + 12), handlers = M.Read32(entry + 16);
            for (uint h = 0; h < nCatches; h++)
            {
                uint ht = handlers + h * 16;
                for (int k = 0; k < nTypes; k++)
                {
                    uint ct = M.Read32(cta + 4 + (uint)k * 4);
                    if (!TypeMatches(ht, ct))
                        continue;
                    CatchIt(c, rec, rn, unwindMap, entry, ht, ct, obj, throwInfo);
                    return 0; // not reached: control has been transferred
                }
            }
        }

        return ContinueSearch;
    }
}
