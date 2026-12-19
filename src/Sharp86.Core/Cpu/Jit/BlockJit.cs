using System.Diagnostics;
using Sharp86.Core;

namespace Sharp86.Cpu.Jit;

/// <summary>
/// Dynamic recompiler: counts how often code addresses are reached by jumps, compiles hot ones into blocks
/// (<see cref="BlockCompiler"/>) and runs those instead of interpreting. Code pages with compiled blocks are marked in
/// the memory's page table; a write to such a page drops its blocks (self-modifying code), and pages that are
/// rewritten again and again are left to the interpreter.
/// </summary>
public sealed class BlockJit
{
    private const int CacheBits = 16;
    private const int MaxPageRewrites = 32;     // after that many code drops a page is only interpreted

    // Jumps to an address before it is compiled (SHARP86_JIT_THRESHOLD=1 compiles everything, for testing)
    private static readonly int Threshold = int.TryParse(Environment.GetEnvironmentVariable("SHARP86_JIT_THRESHOLD"), out int t) && t > 0 ? t : 16;

    private readonly X86Cpu cpu;
    private readonly Memory mem;
    private readonly BlockCompiler compiler;
    private readonly Entry[] cache = new Entry[1 << CacheBits];
    private readonly uint[] hitEip = new uint[1 << CacheBits];
    private readonly int[] hits = new int[1 << CacheBits];
    private readonly Dictionary<uint, BlockFn> blocks = [];
    private readonly HashSet<uint> failed = [];
    private readonly Dictionary<uint, List<uint>> pageBlocks = [];
    private readonly Dictionary<uint, int> pageRewrites = [];
    private readonly HashSet<uint> interpretOnly = [];
    private readonly Stopwatch compileTime = new();

    /// <summary>Initializes a new instance of the <see cref="BlockJit"/> class for the given CPU.</summary>
    /// <param name="cpu">The CPU that runs the compiled blocks.</param>
    public BlockJit(X86Cpu cpu)
    {
        this.cpu = cpu;
        this.mem = cpu.Mem;
        this.compiler = new BlockCompiler(this.mem);
        this.mem.CodeWritten += page =>
        {
            this.DropPage(page, rewrite: true);
            this.cpu.SmcHit = true;
        };
        this.mem.Unmapped += this.DropRange;
    }

    /// <summary>Gets the number of blocks compiled so far.</summary>
    public int BlocksCompiled { get; private set; }

    /// <summary>Gets the number of x86 instructions executed inside compiled blocks (the rest ran in the interpreter).</summary>
    public ulong CompiledInstructions { get; private set; }

    /// <summary>Gets the number of times the dispatcher started a compiled block.</summary>
    public ulong BlockRuns { get; private set; }

    /// <summary>Gets the number of compiled blocks that were dropped because their code was overwritten or unmapped.</summary>
    public int BlocksDropped { get; private set; }

    /// <summary>Gets the total time spent compiling.</summary>
    public TimeSpan CompileTime => this.compileTime.Elapsed;

    /// <summary>Runs at most about <paramref name="count"/> instructions while EIP stays below <paramref name="limit"/>.</summary>
    /// <param name="limit">Address at which to stop (the start of the API thunks).</param>
    /// <param name="count">Number of instructions after which to return; a block may exceed it.</param>
    public void Run(uint limit, int count)
    {
        var cpu = this.cpu;
        int n = 0;
        try
        {
            while (n < count)
            {
                uint eip = cpu.Eip;
                if (eip >= limit)
                {
                    break;
                }

                var fn = this.Lookup(eip);
                if (fn != null)
                {
                    int k = fn(cpu);
                    n += k;
                    this.CompiledInstructions += (ulong)k;
                    this.BlockRuns++;
                    continue;
                }

                // Interpret up to the next jump (a jump target is where blocks start)
                do
                {
                    cpu.Step();
                    n++;
                }
                while (n < count && cpu.Eip - cpu.InstrStart < 16 && cpu.Eip < limit);
            }
        }
        finally
        {
            cpu.InstructionCount += (ulong)n;
        }
    }

    private static int Slot(uint eip) => (int)((eip ^ (eip >> CacheBits)) & ((1 << CacheBits) - 1));

    private BlockFn? Lookup(uint eip)
    {
        ref var e = ref this.cache[Slot(eip)];
        if (e.Eip == eip && (e.Fn != null || e.Interpret))
        {
            return e.Fn;
        }

        if (this.blocks.TryGetValue(eip, out var fn))
        {
            e.Eip = eip;
            e.Fn = fn;
            e.Interpret = false;
            return fn;
        }

        int h = Slot(eip);
        if (this.hitEip[h] != eip)
        {
            this.hitEip[h] = eip;
            this.hits[h] = 0;
        }

        if (++this.hits[h] < Threshold)
        {
            return null;
        }

        fn = this.failed.Contains(eip) || this.interpretOnly.Contains(eip >> 12) ? null : this.Compile(eip);
        if (fn == null)
        {
            this.failed.Add(eip);
        }

        e.Eip = eip;
        e.Fn = fn;
        e.Interpret = fn == null;
        return fn;
    }

    private BlockFn? Compile(uint eip)
    {
        this.compileTime.Start();
        try
        {
            var fn = this.compiler.Compile(eip, a => this.mem.IsMapped(a) && !this.interpretOnly.Contains(a >> 12));
            if (fn == null)
            {
                return null;
            }

            var insns = this.compiler.Insns;
            uint first = eip >> 12, last = (insns[^1].Next - 1) >> 12;
            for (uint p = first; p <= last; p++)
            {
                if (!this.pageBlocks.TryGetValue(p, out var list))
                {
                    this.pageBlocks[p] = list = [];
                }

                list.Add(eip);
                this.mem.MarkCode(p);
            }

            this.blocks[eip] = fn;
            this.BlocksCompiled++;
            return fn;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (Environment.GetEnvironmentVariable("SHARP86_JITLOG") == "1")
            {
                Console.Error.WriteLine($"sharp86: jit failed at 0x{eip:X8}: {ex.Message}");
            }

            return null;
        }
        finally
        {
            this.compileTime.Stop();
        }
    }

    private void DropRange(uint first, uint last)
    {
        // The pages are gone: new code may be loaded there later
        foreach (uint p in this.pageBlocks.Keys.Where(p => p >= first && p <= last).ToList())
        {
            this.DropPage(p, rewrite: false);
        }

        this.pageRewrites.Keys.Where(p => p >= first && p <= last).ToList().ForEach(p => this.pageRewrites.Remove(p));
        this.interpretOnly.RemoveWhere(p => p >= first && p <= last);
        this.failed.RemoveWhere(a => a >> 12 >= first && a >> 12 <= last);
        for (int i = 0; i < this.cache.Length; i++)
        {
            if (this.cache[i].Interpret && this.cache[i].Eip >> 12 >= first && this.cache[i].Eip >> 12 <= last)
            {
                this.cache[i] = default;
            }
        }
    }

    /// <summary>Forgets all blocks that use code on a page.</summary>
    private void DropPage(uint page, bool rewrite)
    {
        if (this.pageBlocks.Remove(page, out var list))
        {
            foreach (uint eip in list)
            {
                if (!this.blocks.Remove(eip))
                {
                    continue;
                }

                this.BlocksDropped++;
                ref var e = ref this.cache[Slot(eip)];
                if (e.Eip == eip)
                {
                    e.Fn = null;
                    e.Interpret = false;
                }
            }
        }

        this.mem.UnmarkCode(page);
        if (rewrite)
        {
            this.pageRewrites.TryGetValue(page, out int k);
            if (++k > MaxPageRewrites)
            {
                this.interpretOnly.Add(page);
            }

            this.pageRewrites[page] = k;
        }
    }

    private struct Entry
    {
        public uint Eip;
        public BlockFn? Fn;
        public bool Interpret;
    } // Interpret: known not to compile
}
