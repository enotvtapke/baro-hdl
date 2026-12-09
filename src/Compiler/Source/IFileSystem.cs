namespace Compiler.Source;

public interface IFileSystem
{
    string ReadAllText(string path);

    void WriteAllText(string path, string text);
}

public class FileSystem : IFileSystem
{
    public string ReadAllText(string path) => File.ReadAllText(path);

    public void WriteAllText(string path, string text) => File.WriteAllText(path, text);
}