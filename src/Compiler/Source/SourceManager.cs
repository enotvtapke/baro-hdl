using Compiler.Support;

namespace Compiler.Source;

public class SourceManager(IFileSystem fs)
{
    public AbsolutePath ResolveImport(AbsolutePath importerPath, string spelledPath) =>
        importerPath.Parent.Combine(spelledPath);

    public Result<SourceFile> Load(AbsolutePath modulePath)
    {
        try
        {
            return new Success<SourceFile>(new SourceFile(modulePath, fs.ReadAllText(modulePath.Path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Fail<SourceFile>(ex);
        }
    }
}
