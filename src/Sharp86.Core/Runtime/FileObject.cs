namespace Sharp86.Runtime;

/// <summary>Object behind a file or console handle.</summary>
public sealed class FileObject
{
    /// <summary>The open file; null for the console.</summary>
    public Stream? Stream;

    /// <summary>Path of the file on the host.</summary>
    public string HostPath = string.Empty;

    /// <summary>The console stream this handle stands for; null = a file.</summary>
    public ConsoleKind? Console;

    /// <summary>The handle refers to a directory.</summary>
    public bool IsDirectory;

    /// <summary>Delete the file when the handle is closed.</summary>
    public bool DeleteOnClose;
}
