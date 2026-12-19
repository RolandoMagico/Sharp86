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
    // Jumps to an address before it is compiled (SHARP86_JIT_THRESHOLD=1 compiles everything, for testing)
    static readonly int Threshold = int.TryParse(Environment.GetEnvironmentVariable("SHARP86_JIT_THRESHOLD"), out int t) && t > 0 ? t : 16;
    const int CacheBits = 16;
    const int MaxPageRewrites = 32;     // after that many code drops a page is only interpreted

    struct Entry
    {
        public uint Eip;
        public BlockFn? Fn;
        public bool Interpret;
    } // Interpret: known not to compile

    readonly X86Cpu _cpu;
    readonly Memory _mem;
    readonly BlockCompiler _compiler;
    readonly Entry[] _cache = new Entry[1 << CacheBits];
    readonly uint[] _hitEip = new uint[1 << CacheBits];
    readonly int[] _hits = new int[1 << CacheBits];
    readonly Dictionary<uint, BlockFn> _blocks = [];
    readonly HashSet<uint> _failed = [];
    readonly Dictionary<uint, List<uint>> _pageBlocks = [];
    readonly Dictionary<uint, int> _pageRewrites = [];
    readonly HashSet<uint> _interpretOnly = [];
    readonly Stopwatch _compileTime = new();

    public int BlocksCompiled { get; private set; }
    /// <summary>x86 instructions executed inside compiled blocks (the rest ran in the interpreter).</summary>
    public ulong CompiledInstructions { get; private set; }
    /// <summary>Times the dispatcher started a compiled block.</summary>
    public ulong BlockRuns { get; private set; }
    public int BlocksDropped { get; private set; }
    public TimeSpan CompileTime => this._compileTime.Elapsed;

    public BlockJit(X86Cpu cpu)
    {
        this._cpu = cpu;
        this._mem = cpu.Mem;
        this._compiler = new BlockCompiler(this._mem);
        this._mem.CodeWritten += page =>
        {
            this.DropPage(page, rewrite: true);
            this._cpu.SmcHit = true;
        };
        this._mem.Unmapped += this.DropRange;
    }

    static int Slot(uint eip) => (int)((eip ^ (eip >> CacheBits)) & ((1 << CacheBits) - 1));

    /// <summary>Runs at most about <paramref name="count"/> instructions while EIP stays below <paramref name="limit"/>.</summary>
    public void Run(uint limit, int count)
    {
        var cpu = this._cpu;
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

    BlockFn? Lookup(uint eip)
    {
        ref var e = ref this._cache[Slot(eip)];
        if (e.Eip == eip && (e.Fn != null || e.Interpret))
        {
            return e.Fn;
        }

        if (this._blocks.TryGetValue(eip, out var fn))
        {
            e.Eip = eip;
            e.Fn = fn;
            e.Interpret = false;
            return fn;
        }
        int h = Slot(eip);
        if (this._hitEip[h] != eip)
        {
            this._hitEip[h] = eip;
            this._hits[h] = 0;
        }
        if (++this._hits[h] < Threshold)
        {
            return null;
        }

        fn = this._failed.Contains(eip) || this._interpretOnly.Contains(eip >> 12) ? null : this.Compile(eip);
        if (fn == null)
        {
            this._failed.Add(eip);
        }

        e.Eip = eip;
        e.Fn = fn;
        e.Interpret = fn == null;
        return fn;
    }

    BlockFn? Compile(uint eip)
    {
        this._compileTime.Start();
        try
        {
            var fn = this._compiler.Compile(eip, a => this._mem.IsMapped(a) && !this._interpretOnly.Contains(a >> 12));
            if (fn == null)
            {
                return null;
            }

            var insns = this._compiler.Insns;
            uint first = eip >> 12, last = (insns[^1].Next - 1) >> 12;
            for (uint p = first; p <= last; p++)
            {
                if (!this._pageBlocks.TryGetValue(p, out var list))
                {
                    this._pageBlocks[p] = list = [];
                }

                list.Add(eip);
                this._mem.MarkCode(p);
            }
            this._blocks[eip] = fn;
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
            this._compileTime.Stop();
        }
    }

    void DropRange(uint first, uint last)
    {
        // The pages are gone: new code may be loaded there later
        foreach (uint p in this._pageBlocks.Keys.Where(p => p >= first && p <= last).ToList())
        {
            this.DropPage(p, rewrite: false);
        }

        this._pageRewrites.Keys.Where(p => p >= first && p <= last).ToList().ForEach(p => this._pageRewrites.Remove(p));
        this._interpretOnly.RemoveWhere(p => p >= first && p <= last);
        this._failed.RemoveWhere(a => a >> 12 >= first && a >> 12 <= last);
        for (int i = 0; i < this._cache.Length; i++)
        {
            if (this._cache[i].Interpret && this._cache[i].Eip >> 12 >= first && this._cache[i].Eip >> 12 <= last)
            {
                this._cache[i] = default;
            }
        }
    }

    /// <summary>Forgets all blocks that use code on a page.</summary>
    void DropPage(uint page, bool rewrite)
    {
        if (this._pageBlocks.Remove(page, out var list))
        {
            foreach (uint eip in list)
            {
                if (!this._blocks.Remove(eip))
                {
                    continue;
                }

                this.BlocksDropped++;
                ref var e = ref this._cache[Slot(eip)];
                if (e.Eip == eip)
                {
                    e.Fn = null;
                    e.Interpret = false;
                }
            }
        }
        this._mem.UnmarkCode(page);
        if (rewrite)
        {
            this._pageRewrites.TryGetValue(page, out int k);
            if (++k > MaxPageRewrites)
            {
                this._interpretOnly.Add(page);
            }

            this._pageRewrites[page] = k;
        }
    }
}
