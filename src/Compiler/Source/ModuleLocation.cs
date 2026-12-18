namespace Compiler.Source;

public record ModuleLocation(Package Package, string PathInPackage)
{
    public override string ToString() => $"{Package.Name}/{PathInPackage}";
}
