using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: C++ exception handling and type information.</summary>
public static partial class Msvcrt
{
    public const uint CxxExceptionCode = 0xE06D7363;
    public static readonly Stack<(uint obj, uint throwInfo)> CurrentExceptions = new();
    public static readonly Dictionary<uint, uint> ParentEsp = new();

    public static bool TypeMatches(uint handler, uint catchable)
    {
        uint adjectives = M.Read32(handler);
        uint hType = M.Read32(handler + 4);
        if (hType == 0 || M.Read8(hType + 8) == 0)
        {
            return true; // catch(...)
        }

        uint cType = M.Read32(catchable + 4);
        if (hType != cType && M.ReadAnsi(hType + 8) != M.ReadAnsi(cType + 8))
        {
            return false;
        }

        uint props = M.Read32(catchable);
        if ((props & 2) != 0 && (adjectives & 8) == 0)
        {
            return false; // catchable by reference only
        }

        return true;
    }

    public static uint AdjustPointer(uint obj, uint ct)
    {
        int mdisp = (int)M.Read32(ct + 8), pdisp = (int)M.Read32(ct + 12), vdisp = (int)M.Read32(ct + 16);
        uint p = (uint)(obj + mdisp);
        if (pdisp >= 0)
        {
            uint vbtable = M.Read32((uint)(obj + pdisp));
            p += (uint)((int)M.Read32((uint)(vbtable + vdisp)) + pdisp);
        }

        return p;
    }

    public static void CatchIt(ApiCall c, uint rec, uint rn, uint unwindMap, uint tryEntry, uint handler, uint ct, uint obj, uint throwInfo)
    {
        uint framePtr = rn + 12;
        uint adjectives = M.Read32(handler);
        uint hType = M.Read32(handler + 4);
        int disp = (int)M.Read32(handler + 8);

        // 1. Copy the exception object into the catch variable
        if (hType != 0 && M.Read8(hType + 8) != 0 && disp != 0)
        {
            uint dst = (uint)(framePtr + disp);
            uint src = AdjustPointer(obj, ct);
            uint props = M.Read32(ct);
            uint size = M.Read32(ct + 20), copy = M.Read32(ct + 24);
            if ((adjectives & 8) != 0)
            {
                M.Write32(dst, src); // reference
            }
            else if ((props & 1) != 0 || copy == 0)
            {
                M.Copy(dst, src, size); // simple type / trivially copyable
            }
            else
            {
                CPU.R[X86Cpu.ECX] = dst; // thiscall copy constructor
                if ((props & 4) != 0)
                {
                    E.CallGuest(copy, src, 1);
                }
                else
                {
                    E.CallGuest(copy, src);
                }
            }
        }

        // 2. Unwind inner frames, 3. run local destructors down to the try block
        E.Unwind(rn, rec);
        FrameUnwindToState(rn, unwindMap, (int)M.Read32(tryEntry));
        M.Write32(rn + 8, M.Read32(tryEntry + 4) + 1);

        // 4. Call the catch funclet (returns the continuation address in EAX).
        //    Funclets (e.g. from Clang) overwrite the saved ESP [rn-4]; remember the original value.
        uint parentEsp = ParentEsp.TryGetValue(rn, out var saved) ? saved : M.Read32(rn - 4);
        ParentEsp[rn] = parentEsp;
        CurrentExceptions.Push((obj, throwInfo));
        uint continuation;
        try
        {
            continuation = CallWithFrame(M.Read32(handler + 12), framePtr);
        }
        finally
        {
            CurrentExceptions.Pop();
        }

        // 5. Destroy the exception object
        uint dtor = M.Read32(throwInfo + 4);
        if (dtor != 0 && obj != 0)
        {
            CPU.R[X86Cpu.ECX] = obj;
            E.CallGuest(dtor);
        }

        // 6. Continue after the try/catch
        ParentEsp.Remove(rn);
        M.Write32(rn - 4, parentEsp);
        M.Write32(E.TebAddr, rn);
        CPU.R[X86Cpu.EBP] = framePtr;
        CPU.R[X86Cpu.ESP] = parentEsp;
        CPU.Eip = continuation;
        c.ControlTransferred = true;
    }

    public static void FrameUnwindToState(uint rn, uint unwindMap, int target)
    {
        int state = (int)M.Read32(rn + 8);
        int guard = 0;
        while (state > target && state >= 0 && guard++ < 10000)
        {
            uint entry = unwindMap + ((uint)state * 8);
            int next = (int)M.Read32(entry);
            uint action = M.Read32(entry + 4);
            M.Write32(rn + 8, (uint)next);
            if (action != 0)
            {
                CallWithFrame(action, rn + 12);
            }

            state = next;
        }

        M.Write32(rn + 8, (uint)target);
    }

    // ------------------------------------------------------------------ exported functions

    [Export("?what@exception@@UBEPBDXZ")]
    public static uint exception_what()
    {
        uint p = M.Read32(CPU.R[X86Cpu.ECX] + 4);
        return p != 0 ? p : StaticBuf("unk-exc", 32);
    }

    [Export("??3@YAXPAX@Z")]
    [Export("??_V@YAXPAX@Z")]
    [Export("??3@YAXPAXI@Z")]
    [Export("??_V@YAXPAXI@Z")]
    public static void operator_delete(uint p) => free(p);

    [Export("??2@YAPAXI@Z")]
    [Export("??_U@YAPAXI@Z")]
    [Export("??2@YAPAXIABUnothrow_t@std@@@Z")]
    [Export("??_U@YAPAXIABUnothrow_t@std@@@Z")]
    public static uint operator_new(uint size) => E.ProcessHeap.Alloc(Math.Max(size, 1));

    [Export("?set_terminate@@YAP6AXXZP6AXXZ@Z")]
    public static uint set_terminate(uint fn) => 0;

    [Export("?set_unexpected@@YAP6AXXZP6AXXZ@Z")]
    public static uint set_unexpected(uint fn) => 0;

    [Export("terminate")]
    [Export("?terminate@@YAXXZ")]
    [Export("__std_terminate")]
    public static void terminate() => abort();

    // RTTI: vftable of type_info (data export) and helpers
    [Stdcall]
    [Export("??_Gtype_info@@UAEPAXI@Z")]
    public static uint type_info_dtor(uint flags) => CPU.R[X86Cpu.ECX];

    [DataExport]
    [Export("??_7type_info@@6B@")]
    public static uint type_info_vftable(ApiCall c)
    {
        uint vt = E.ProcessHeap.Alloc(8, true);
        M.Write32(vt, E.Api.Resolve("msvcrt.dll", "??_Gtype_info@@UAEPAXI@Z", false));
        return vt;
    }

    [Export]
    public static int _callnewh(uint size) => 0;

    [Export]
    [Stdcall]
    public static void _CxxThrowException(ApiCall c, uint obj, uint throwInfo)
    {
        CPU.R[X86Cpu.ESP] = c.ArgBase + 8;
        CPU.Eip = c.ReturnAddress;
        E.RaiseException(0xE06D7363, 1, c.ReturnAddress, [0x19930520, obj, throwInfo], "C++ exception (throw) – no matching catch block found");
        c.ControlTransferred = true;
    }

    [Export]
    public static void _purecall()
    {
        E.Console.WriteText(true, "\nR6025 - pure virtual function call\n");
        throw new ProcessExitException(255);
    }

    [Export]
    public static int __CppXcptFilter(uint code, uint ptrs) => 0;

    [Export]
    public static uint __current_exception() => D(O_curexc);

    [Export]
    public static uint __current_exception_context() => D(O_curctx);

    [Export("__CxxFrameHandler3")]
    [Export("__CxxFrameHandler")]
    [Export("__CxxFrameHandler2")]
    public static int __CxxFrameHandler3(ApiCall c, uint rec, uint rn, uint ctx, uint dc)
    {
        uint funcInfo = CPU.R[X86Cpu.EAX];
        uint magic = M.Read32(funcInfo) & 0x1FFFFFFF;
        if (magic < 0x19930520 || magic > 0x19930522)
        {
            return ContinueSearch;
        }

        int maxState = (int)M.Read32(funcInfo + 4);
        uint unwindMap = M.Read32(funcInfo + 8);
        uint nTry = M.Read32(funcInfo + 12), tryMap = M.Read32(funcInfo + 16);
        if ((M.Read32(rec + 4) & EXCEPTION_UNWINDING) != 0)
        {
            if (maxState > 0)
            {
                FrameUnwindToState(rn, unwindMap, -1);
            }

            return ContinueSearch;
        }

        if (M.Read32(rec) != CxxExceptionCode || nTry == 0)
        {
            return ContinueSearch;
        }

        uint obj = M.Read32(rec + 24), throwInfo = M.Read32(rec + 28);
        if (throwInfo == 0)
        {
            // "throw;" – rethrow the current exception
            if (CurrentExceptions.Count == 0)
            {
                return ContinueSearch;
            }

            (obj, throwInfo) = CurrentExceptions.Peek();
            M.Write32(rec + 24, obj);
            M.Write32(rec + 28, throwInfo);
        }

        int state = (int)M.Read32(rn + 8);
        uint cta = M.Read32(throwInfo + 12);
        int nTypes = (int)M.Read32(cta);
        for (uint t = 0; t < nTry; t++)
        {
            uint entry = tryMap + (t * 20);
            int tryLow = (int)M.Read32(entry), tryHigh = (int)M.Read32(entry + 4);
            if (state < tryLow || state > tryHigh)
            {
                continue;
            }

            uint nCatches = M.Read32(entry + 12), handlers = M.Read32(entry + 16);
            for (uint h = 0; h < nCatches; h++)
            {
                uint ht = handlers + (h * 16);
                for (int k = 0; k < nTypes; k++)
                {
                    uint ct = M.Read32(cta + 4 + ((uint)k * 4));
                    if (!TypeMatches(ht, ct))
                    {
                        continue;
                    }

                    CatchIt(c, rec, rn, unwindMap, entry, ht, ct, obj, throwInfo);
                    return 0; // not reached: control has been transferred
                }
            }
        }

        return ContinueSearch;
    }

    [Export]
    public static void __std_exception_copy(uint from, uint to)
    {
        uint what = M.Read32(from);
        if (M.Read8(from + 4) != 0 && what != 0)
        {
            M.Write32(to, _strdup(what));
            M.Write8(to + 4, 1);
        }
        else
        {
            M.Write32(to, what);
            M.Write8(to + 4, 0);
        }
    }

    [Export]
    public static void __std_exception_destroy(uint p)
    {
        if (M.Read8(p + 4) != 0)
        {
            free(M.Read32(p));
        }

        M.Write32(p, 0);
        M.Write8(p + 4, 0);
    }

    [Export]
    public static int __std_type_info_compare(uint a, uint b) => a == b ? 0 : strcmp(a + 5, b + 5);

    [Export]
    public static void __std_type_info_destroy_list(uint p)
    {
    }

    [Export]
    public static uint __std_type_info_hash(uint a)
    {
        uint h = 2166136261;
        for (uint p = a + 5; M.Read8(p) != 0; p++)
        {
            h = (h ^ M.Read8(p)) * 16777619;
        }

        return h;
    }

    [Export("__std_type_info_name")]
    public static uint __std_type_info_name(uint data, uint list) => M.Read32(data) != 0 ? M.Read32(data) : data + 4;

    [Export]
    public static uint __uncaught_exception() => 0;

    [Export]
    public static int __uncaught_exceptions() => 0;
}
