using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Dsound.DsoundShared;

namespace Sharp86.Dsound;

/// <summary>Returns pointers into the buffer memory for writing (two parts when the range wraps around).</summary>
[Dll(Dll), ComMethod("IDirectSoundBuffer", "Lock"), ComMethod("IDirectSoundBuffer8", "Lock")]
public static class IDirectSoundBuffer_Lock
{
    public static uint Call(uint self, uint offset, uint bytes, uint ppPtr1, uint pLen1, uint ppPtr2, uint pLen2, uint flags)
    {
        var b = Buffer(self);
        if (b == null || ppPtr1 == 0 || pLen1 == 0) return DSERR_INVALIDPARAM;
        if ((flags & DSBLOCK_FROMWRITECURSOR) != 0) offset = b.WriteCursor;
        if ((flags & DSBLOCK_ENTIREBUFFER) != 0) { offset = 0; bytes = b.Size; }
        if (offset >= b.Size || bytes == 0 || bytes > b.Size) return DSERR_INVALIDPARAM;
        // The data lives in guest memory, so the program gets pointers straight into the buffer (wrapping at the end)
        uint len1 = Math.Min(bytes, b.Size - offset);
        M.Write32(ppPtr1, b.Memory + offset);
        M.Write32(pLen1, len1);
        if (ppPtr2 != 0) M.Write32(ppPtr2, len1 < bytes ? b.Memory : 0);
        if (pLen2 != 0) M.Write32(pLen2, bytes - len1);
        return DS_OK;
    }
}
