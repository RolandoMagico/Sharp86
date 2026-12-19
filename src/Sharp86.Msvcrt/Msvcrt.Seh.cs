using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: structured exception handling and setjmp.</content>
public static partial class Msvcrt
{
    public const uint EXCEPTION_UNWINDING = 2 | 4;
    public const int ContinueExecution = 0;
    public const int ContinueSearch = 1;

    public sealed record ScopeInfo(uint Records, uint Topmost);

    public static int ExceptHandlerCore(uint rec, uint frame, uint ctx, ScopeInfo scope, ApiCall c)
    {
        uint framePtr = frame + 16;
        if ((M.Read32(rec + 4) & EXCEPTION_UNWINDING) == 0)
        {
            // Search for a filter
            uint ptrs = E.ProcessHeap.Alloc(8);
            M.Write32(ptrs, rec);
            M.Write32(ptrs + 4, ctx);
            M.Write32(frame - 4, ptrs);
            uint level = M.Read32(frame + 12);
            while (level != scope.Topmost)
            {
                uint entry = scope.Records + (level * 12);
                uint enclosing = M.Read32(entry), filter = M.Read32(entry + 4), handler = M.Read32(entry + 8);
                if (filter != 0)
                {
                    int result = (int)CallWithFrame(filter, framePtr);
                    if (result < 0)
                    {
                        return ContinueExecution; // EXCEPTION_CONTINUE_EXECUTION
                    }

                    if (result > 0)
                    {
                        // EXCEPTION_EXECUTE_HANDLER
                        E.Unwind(frame, rec);
                        LocalUnwind(frame, level, scope.Records, framePtr);
                        M.Write32(frame + 12, enclosing);

                        // Jump into the __except block; it reloads ESP itself from [ebp-18h]
                        CPU.R[X86Cpu.EBP] = framePtr;
                        CPU.R[X86Cpu.ESP] = M.Read32(frame - 8);
                        CPU.Eip = handler;
                        c.ControlTransferred = true;
                        return 0;
                    }
                }

                level = enclosing;
            }

            return ContinueSearch;
        }

        LocalUnwind(frame, scope.Topmost, scope.Records, framePtr);
        return ContinueSearch;
    }

    public static uint CallWithFrame(uint fn, uint ebp)
    {
        uint saved = CPU.R[X86Cpu.EBP];
        CPU.R[X86Cpu.EBP] = ebp;
        try
        {
            return E.CallGuest(fn);
        }
        finally
        {
            CPU.R[X86Cpu.EBP] = saved;
        }
    }

    public
    /// <summary>Runs the __finally blocks down to the target level.</summary>
    static void LocalUnwind(uint frame, uint targetLevel, uint records, uint framePtr)
    {
        int guard = 0;
        while (guard++ < 1000)
        {
            uint level = M.Read32(frame + 12);
            if (level == targetLevel || level == 0xFFFFFFFF || level == 0xFFFFFFFE)
            {
                break;
            }

            uint entry = records + (level * 12);
            M.Write32(frame + 12, M.Read32(entry));
            if (M.Read32(entry + 4) == 0)
            {
                CallWithFrame(M.Read32(entry + 8), framePtr); // __finally
            }
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static void longjmp(ApiCall c, uint buf, int val)
    {
        CPU.R[X86Cpu.EBP] = M.Read32(buf);
        CPU.R[X86Cpu.EBX] = M.Read32(buf + 4);
        CPU.R[X86Cpu.EDI] = M.Read32(buf + 8);
        CPU.R[X86Cpu.ESI] = M.Read32(buf + 12);
        CPU.R[X86Cpu.ESP] = M.Read32(buf + 16);
        CPU.Eip = M.Read32(buf + 20);
        uint reg = M.Read32(buf + 24);
        if (reg != 0)
        {
            M.Write32(E.TebAddr, reg);
        }

        CPU.R[X86Cpu.EAX] = val == 0 ? 1u : (uint)val;
        c.ControlTransferred = true;
    }

    [Export]
    public static int _abnormal_termination() => 0;

    // _EH_prolog (old MSVC versions): sets up a C++ EH frame
    [Export]
    public static void _EH_prolog(ApiCall c)
    {
        uint ret = c.ReturnAddress;
        uint esp = c.ArgBase - 4; // points to the return address
        CPU.R[X86Cpu.ESP] = esp;
        CPU.Push32(0xFFFFFFFF);
        CPU.Push32(CPU.R[X86Cpu.EAX]);
        CPU.Push32(M.Read32(E.TebAddr));
        M.Write32(E.TebAddr, CPU.R[X86Cpu.ESP]);
        M.Write32(CPU.R[X86Cpu.ESP] + 12, CPU.R[X86Cpu.EBP]);
        CPU.R[X86Cpu.EBP] = CPU.R[X86Cpu.ESP] + 12;
        CPU.Eip = ret;
        c.ControlTransferred = true;
    }

    [Export]
    public static int _except_handler3(ApiCall c, uint rec, uint frame, uint ctx, uint disp) => ExceptHandlerCore(rec, frame, ctx, new ScopeInfo(M.Read32(frame + 8), 0xFFFFFFFF), c);

    [Export]
    public static int _except_handler4_common(ApiCall c, uint cookiePtr, uint cookieCheck, uint rec, uint frame, uint ctx, uint disp)
    {
        uint table = M.Read32(frame + 8) ^ M.Read32(cookiePtr);
        return ExceptHandlerCore(rec, frame, ctx, new ScopeInfo(table + 16, 0xFFFFFFFE), c);
    }

    [Export]
    public static void _global_unwind2(uint frame) => E.Unwind(frame, 0);

    [Export]
    public static void _local_unwind2(uint frame, int level) => LocalUnwind(frame, (uint)level, M.Read32(frame + 8), frame + 16);

    [Export]
    public static void _local_unwind4(uint cookiePtr, uint frame, int level) => LocalUnwind(frame, (uint)level, (M.Read32(frame + 8) ^ M.Read32(cookiePtr)) + 16, frame + 16);

    [Export]
    public static int _seh_filter_dll(uint code, uint ptrs) => 0;

    [Export]
    public static int _seh_filter_exe(uint code, uint ptrs) => 0;

    [Export("_setjmp")]
    [Export("_setjmp3")]
    [Export("setjmp")]
    public static int _setjmp(ApiCall c, uint buf)
    {
        M.Write32(buf, CPU.R[X86Cpu.EBP]);
        M.Write32(buf + 4, CPU.R[X86Cpu.EBX]);
        M.Write32(buf + 8, CPU.R[X86Cpu.EDI]);
        M.Write32(buf + 12, CPU.R[X86Cpu.ESI]);
        M.Write32(buf + 16, c.ArgBase);
        M.Write32(buf + 20, c.ReturnAddress);
        M.Write32(buf + 24, M.Read32(E.TebAddr));
        M.Write32(buf + 28, 0xFFFFFFFF);
        M.Write32(buf + 32, 0x56433230);
        M.Write32(buf + 36, 0);
        return 0;
    }

    [Export]
    public static int _XcptFilter(uint code, uint ptrs) => 0;
}
