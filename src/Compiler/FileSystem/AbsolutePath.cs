namespace Compiler.FileSystem;

public readonly record struct AbsolutePath
{
    private readonly string _path = null!;

    public string Path
    {
        get => _path;
        init
        {
            if (!System.IO.Path.IsPathFullyQualified(value))
            {
                throw new ArgumentException("Path should be absolute", nameof(value));
            }

            _path = System.IO.Path.GetFullPath(value);
        }
    }

    public override string ToString() => Path;

    public AbsolutePath(string path)
    {
        Path = path;
    }
}