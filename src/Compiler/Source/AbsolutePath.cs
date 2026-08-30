namespace Compiler.Source;

public readonly record struct AbsolutePath
{
    public string Path
    {
        get;
        init
        {
            if (!System.IO.Path.IsPathFullyQualified(value))
            {
                throw new ArgumentException("Path should be absolute", nameof(value));
            }

            field = System.IO.Path.GetFullPath(value);
        }
    } = null!;

    public override string ToString() => Path;

    public AbsolutePath(string path)
    {
        Path = path;
    }
}