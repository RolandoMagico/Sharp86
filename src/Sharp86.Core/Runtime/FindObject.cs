namespace Sharp86.Runtime;

/// <summary>State of a file search (FindFirstFile, FindNextFile).</summary>
public sealed class FindObject
{
    /// <summary>The remaining entries of the search.</summary>
    public required IEnumerator<string> Entries;

    /// <summary>The host directory that is searched.</summary>
    public required string Dir;
}
