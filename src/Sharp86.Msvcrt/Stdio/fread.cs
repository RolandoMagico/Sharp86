using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fread
{
    public static uint Call(uint buf, uint size, uint count, uint f)
    {
        uint total = size * count;
        if (total == 0)
            return 0;
        var fd = FdOf(f);
        if (fd == null)
            return 0;
        uint n = 0;
        if (Files.TryGetValue(f, out var e) && e.unget >= 0)
        {
            M.Write8(buf, (byte)e.unget);
            Files[f] = (e.fd, -1);
            n = 1;
        }

        if (fd.Stream != null && !fd.Text)
        {
            var tmp = new byte[total - n];
            int got = 0, r;
            while (got < tmp.Length && (r = fd.Stream.Read(tmp, got, tmp.Length - got)) > 0)
                got += r;
            M.Write(buf + n, tmp.AsSpan(0, got));
            n += (uint)got;
            if (n < total)
                SetFlag(f, IOEOF, true);
        }
        else
        {
            while (n < total)
            {
                int c = ReadByteRaw(fd);
                if (c < 0)
                {
                    SetFlag(f, IOEOF, true);
                    break;
                }

                M.Write8(buf + n++, (byte)c);
            }
        }

        return n / size;
    }
}
