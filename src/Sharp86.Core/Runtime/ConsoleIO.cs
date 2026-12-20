using System.Text;

namespace Sharp86.Runtime;

/// <summary>
/// Console: converts the Windows code page (default 1252) to UTF-8 for the macOS terminal and
/// translates SetConsoleTextAttribute into ANSI colour sequences.
/// </summary>
public sealed class ConsoleIO
{
    /// <summary>Current text attributes (colours) as set with SetConsoleTextAttribute.</summary>
    public ushort Attributes = 0x07;

    private readonly Stream @out = Console.OpenStandardOutput();
    private readonly Stream err = Console.OpenStandardError();
    private readonly Stream @in = Console.OpenStandardInput();
    private readonly MemoryStream outBuf = new();

    private readonly Queue<byte> pendingInput = new();

    private uint outputCp = 1252;
    private uint inputCp = 1252;
    private Decoder decOut;
    private Decoder decErr;

    /// <summary>Initializes a new instance of the <see cref="ConsoleIO"/> class.</summary>
    public ConsoleIO()
    {
        this.decOut = Enc(this.outputCp).GetDecoder();
        this.decErr = Enc(this.outputCp).GetDecoder();
    }

    /// <summary>Gets a value indicating whether the end of the standard input was reached.</summary>
    public bool InputEof { get; private set; }

    /// <summary>Gets or sets the code page in which the program writes.</summary>
    public uint OutputCodePage
    {
        get
        {
            return this.outputCp;
        }

        set
        {
            this.outputCp = value;
            this.decOut = Enc(value).GetDecoder();
            this.decErr = Enc(value).GetDecoder();
        }
    }

    /// <summary>Gets or sets the code page in which the program reads.</summary>
    public uint InputCodePage { get => this.inputCp; set => this.inputCp = value; }

    /// <summary>Determines the encoding for a Windows code page.</summary>
    /// <param name="cp">Number of the code page.</param>
    /// <returns>The encoding; Latin-1 if the code page is unknown.</returns>
    public static Encoding Enc(uint cp)
    {
        try
        {
            return cp == 65001 ? new UTF8Encoding(false) : Encoding.GetEncoding((int)cp);
        }
        catch
        {
            return Encoding.Latin1;
        }
    }

    /// <summary>Writes bytes in the output code page to the standard output or error output.</summary>
    /// <param name="err">Write to the standard error output.</param>
    /// <param name="data">The bytes to write.</param>
    public void Write(bool err, ReadOnlySpan<byte> data)
    {
        var dec = err ? this.decErr : this.decOut;
        var chars = new char[dec.GetCharCount(data, false)];
        dec.GetChars(data, chars, false);
        this.WriteText(err, new string(chars));
    }

    /// <summary>Writes text to the standard output (buffered up to the end of a line) or error output.</summary>
    /// <param name="err">Write to the standard error output.</param>
    /// <param name="s">The text to write.</param>
    public void WriteText(bool err, string s)
    {
        s = s.Replace("\r\n", "\n");
        var bytes = Encoding.UTF8.GetBytes(s);
        if (err)
        {
            this.Flush();
            this.err.Write(bytes);
            this.err.Flush();
            return;
        }

        this.outBuf.Write(bytes);
        if (s.Contains('\n') || this.outBuf.Length > 8192)
        {
            this.Flush();
        }
    }

    /// <summary>Writes out the buffered standard output.</summary>
    public void Flush()
    {
        if (this.outBuf.Length == 0)
        {
            return;
        }

        this.@out.Write(this.outBuf.GetBuffer(), 0, (int)this.outBuf.Length);
        this.@out.Flush();
        this.outBuf.SetLength(0);
    }

    /// <summary>Reads up to count bytes (line by line, in the input code page, line end as \r\n as on Windows).</summary>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="crlf">Convert the line end to \r\n.</param>
    /// <returns>Number of bytes read; 0 at the end of the input.</returns>
    public int Read(Span<byte> buffer, bool crlf = true)
    {
        this.Flush();
        if (this.pendingInput.Count == 0 && !this.InputEof)
        {
            var line = new List<byte>();
            int b;
            while ((b = this.@in.ReadByte()) >= 0)
            {
                line.Add((byte)b);
                if (b == '\n')
                {
                    break;
                }
            }

            if (b < 0 && line.Count == 0)
            {
                this.InputEof = true;
            }
            else
            {
                string text = Encoding.UTF8.GetString(line.ToArray());
                if (crlf && text.EndsWith('\n') && !text.EndsWith("\r\n"))
                {
                    text = text[..^1] + "\r\n";
                }

                foreach (var x in Enc(this.inputCp).GetBytes(text))
                {
                    this.pendingInput.Enqueue(x);
                }
            }
        }

        int n = 0;
        while (n < buffer.Length && this.pendingInput.Count > 0)
        {
            buffer[n++] = this.pendingInput.Dequeue();
        }

        return n;
    }

    /// <summary>Sets the text attributes; on a terminal this changes the colours.</summary>
    /// <param name="attr">Windows attributes: text colour in the low four bits, background colour in the next four.</param>
    public void SetAttributes(ushort attr)
    {
        this.Attributes = attr;
        if (Console.IsOutputRedirected)
        {
            return;
        }

        int[] map = [0, 4, 2, 6, 1, 5, 3, 7]; // Windows BGR -> ANSI RGB
        int fg = map[attr & 7], bg = map[(attr >> 4) & 7];
        bool bright = (attr & 8) != 0, bgBright = (attr & 0x80) != 0;
        this.WriteText(false, $"\u001b[0;{(bright ? 90 : 30) + fg};{(bgBright ? 100 : 40) + bg}m");
        if (attr == 0x07)
        {
            this.WriteText(false, "\u001b[0m");
        }
    }
}
