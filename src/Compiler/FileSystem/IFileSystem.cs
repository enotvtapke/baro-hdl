namespace Compiler.FileSystem;

public interface IFileSystem
{
    string ReadAllText(string path);
}