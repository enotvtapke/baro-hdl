using Compiler.Support;

namespace Compiler.Source;

// This record should definitely be deleted
public sealed record ImportPath(string? PackageName, string PathInPackage)
{
    private const string ModuleExtension = ".baro";

    public static Result<ImportPath> Parse(string spelled)
    {
        var segments = spelled.Split('/');
        if (segments.Length < 2)
            return Invalid("name a package as 'package/module.baro' or a module of the same package as '/module.baro'");
        if (segments.Skip(1).Any(segment => !IsName(segment)) || (segments[0] != "" && !IsName(segments[0])))
            return Invalid("each part between '/' must be a name made of letters, digits, '.', '-' and '_'");
        if (!spelled.EndsWith(ModuleExtension, StringComparison.Ordinal))
            return Invalid($"a module is a '{ModuleExtension}' file");

        return new Success<ImportPath>(
            new ImportPath(segments[0] == "" ? null : segments[0], string.Join('/', segments.Skip(1)))
        );
    }

    private static bool IsName(string segment) =>
        segment.Any(char.IsLetterOrDigit)
        && segment.All(symbol => char.IsLetterOrDigit(symbol) || symbol is '.' or '-' or '_');

    private static Fail<ImportPath> Invalid(string reason) => new(new BaroCompilationException(reason));
}
