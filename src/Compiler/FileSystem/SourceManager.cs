using Compiler.Diagnostics;
using Compiler.Exceptions;

namespace Compiler.FileSystem;

public class SourceManager(IFileSystem fs)
{
    public AbsolutePath ResolveImport(AbsolutePath importerPath, string spelledPath) =>
        new(Path.GetFullPath(spelledPath, Path.GetDirectoryName(importerPath.Path)!));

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
