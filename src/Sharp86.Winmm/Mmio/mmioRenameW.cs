using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Winmm.WinmmShared;

namespace Sharp86.Winmm;

/// <summary>Renames a file.</summary>
[Dll("winmm.dll")]
public static class mmioRenameW
{
    public static uint Call(uint oldName, uint newName, uint info, uint flags)
    {
        try { File.Move(E.Paths.ToHost(U(oldName)), E.Paths.ToHost(U(newName))); return MMSYSERR_NOERROR; }
        catch (FileNotFoundException) { return MMIOERR_FILENOTFOUND; }
        catch (Exception) { return MMIOERR_CANNOTWRITE; }
    }
}
