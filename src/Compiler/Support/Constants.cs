using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Support;

public static class Constants
{
    private static readonly Package BuiltInPackage = new VirtualPackage("builtin");
    
    private static readonly Package SyntheticPackage = new VirtualPackage("builtin");

    private static readonly SourceModule SyntheticSourceModule = new(new ModuleLocation(SyntheticPackage, "synthetic"), "");

    private static readonly SourceModule PreludeSourceModule = new(new ModuleLocation(BuiltInPackage, "prelude"), "");

    public static SourceModule InMemorySourceModule(string text) =>
        new(new ModuleLocation(new VirtualPackage("program"), "main.baro"), text);

    public static readonly SourceSection PreludeSourceSection =
        new(-1, -1, -1, -1, PreludeSourceModule);

    public static readonly SourceSection SyntheticSourceSection =
        new(-1, -1, -1, -1, SyntheticSourceModule);

    public static readonly BaroIdentifier MainIdentifier = new("Main") { SourceSection = SyntheticSourceSection };
    
    public static readonly BaroIdentifier LambdaIdentifier = new("<lambda>") 
        { SourceSection = SyntheticSourceSection };

    public static BaroStructLiteral Unit(SourceSection section) => new([]) { SourceSection = section };
}