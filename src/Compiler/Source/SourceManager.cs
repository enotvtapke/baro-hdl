using Compiler.Support;

namespace Compiler.Source;

public class SourceManager(IReadOnlyList<AbsolutePath> sourceRoots, IFileSystem fs)
{
    public ModuleLocation ToModule(AbsolutePath file)
    {
        var pathInPackage = file.FileName;
        for (var folder = file.Parent; folder != folder.Parent; folder = folder.Parent)
        {
            if (sourceRoots.Contains(folder.Parent))
                return new ModuleLocation(new FolderPackage(folder), pathInPackage);

            pathInPackage = $"{folder.FileName}/{pathInPackage}";
        }

        return new ModuleLocation(new FolderPackage(file.Parent), file.FileName);
    }

    public Result<ModuleLocation> ResolveImport(ModuleLocation importer, string spelledPath)
    {
        if (!ImportPath.Parse(spelledPath).TryGetValue(out var import, out var error))
            return new Fail<ModuleLocation>(error);
        if (import.PackageName is null)
            return importer.Package is FolderPackage
                ? new Success<ModuleLocation>(importer with { PathInPackage = import.PathInPackage })
                : new Fail<ModuleLocation>(new BaroCompilationException(
                    $"package '{importer.Package.Name}' has no modules to import"
                ));

        return FindPackage(import.PackageName).TryGetValue(out var package, out error)
            ? new Success<ModuleLocation>(new ModuleLocation(package, import.PathInPackage))
            : new Fail<ModuleLocation>(error);
    }

    public Result<SourceModule> Load(ModuleLocation location)
    {
        if (location.Package is not FolderPackage package) 
            throw new BaroCompilationException($"Cannot load module {location} in not a folder package");

        try
        {
            return new Success<SourceModule>(
                new SourceModule(location, fs.ReadAllText(package.Folder.Combine(location.PathInPackage).Path))
            );
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new Fail<SourceModule>(new BaroCompilationException($"the module {location} does not exist"));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Fail<SourceModule>(ex);
        }
    }

    private Result<Package> FindPackage(string name)
    {
        var folders = sourceRoots
            .Select(root => root.Combine(name))
            .Where(folder => fs.DirectoryExists(folder.Path))
            .ToList();
        return folders.Count switch
        {
            0 => new Fail<Package>(new BaroCompilationException($"package '{name}' is not found")),
            1 => new Success<Package>(new FolderPackage(folders.Single())),
            _ => new Fail<Package>(new BaroCompilationException(
                $"package '{name}' is ambiguous:\n\t{string.Join("\n\t", folders)}"
            ))
        };
    }
}
