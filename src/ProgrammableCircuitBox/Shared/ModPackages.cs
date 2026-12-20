using Barotrauma;
using Compiler.Source;

namespace ProgrammableCircuitBox;

public static class ModPackages
{
    private const string SourceRootFolder = "Baro";

    public static IReadOnlyList<AbsolutePath> SourceRoots =>
        ContentPackageManager.EnabledPackages.All
            .Select(mod => new AbsolutePath(Path.GetFullPath(Path.Combine(mod.Dir, SourceRootFolder))))
            .Where(root => Directory.Exists(root.Path))
            .ToList();
}
