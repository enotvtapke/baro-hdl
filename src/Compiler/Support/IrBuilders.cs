using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Support;

public class IrBuilders
{
    internal static BaroCall BuiltInCall(
        BaroBuiltInDefinition builtin,
        SourceSection section,
        IBaroExpression[] settings,
        IBaroExpression[] args
    ) => new BaroCall(
        new BaroReference(new BaroIdentifier(builtin.Name.Name) { SourceSection = section })
            { SourceSection = section, Symbol = builtin.Symbol },
        settings.Select(s => new BaroCallArgument(s) { SourceSection = s.SourceSection }).ToList(),
        args.Select(a => new BaroCallArgument(a) { SourceSection = a.SourceSection }).ToList()
    ) { SourceSection = section };
}