namespace Compiler.Source;

public sealed record AbsolutePath
{
    private static readonly StringComparer Comparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static readonly char[] Separators =
        [System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar];

    public AbsolutePath(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (!System.IO.Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException($"Path should be absolute, but was '{path}'", nameof(path));
        }

        Path = Normalize(path);
    }

    public string Path { get; }
    
    public AbsolutePath Parent =>
        System.IO.Path.GetDirectoryName(Path) is { Length: > 0 } parent ? new AbsolutePath(parent) : this;

    public string FileName => System.IO.Path.GetFileName(Path); 
    
    public AbsolutePath Combine(string relativePath) => new(System.IO.Path.GetFullPath(relativePath, Path));

    public bool Equals(AbsolutePath? other) => other is not null && Comparer.Equals(Path, other.Path);

    public override int GetHashCode() => Comparer.GetHashCode(Path);

    public override string ToString() => Path;
    
    private static string Normalize(string path)
    {
        var full = System.IO.Path.GetFullPath(path);
        var root = System.IO.Path.GetPathRoot(full)!;
        return full.Length <= root.Length ? full : full.TrimEnd(Separators);
    }
}
