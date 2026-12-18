namespace Compiler.Source;

public abstract record Package(string Name);

public sealed record FolderPackage(AbsolutePath Folder) : Package(Folder.FileName);

public sealed record VirtualPackage(string Name) : Package(Name);
