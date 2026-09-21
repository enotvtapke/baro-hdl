using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings.NameResolution;

public static class BuiltIns
{
    public static BaroModule Prelude => new BaroModule(
        [],
        [
            new BaroBuiltInDefinition(
                Identifier("Add"),
                [],
                [Parameter("SIGNAL_IN_1"), Parameter("SIGNAL_IN_2")],
                [Identifier("SIGNAL_OUT")]
            )
            {
                SourceSection = Constants.SyntheticSourceSection,
            }
        ],
        new BaroMacroDefinition(
            Visibility.Public, Constants.MainIdentifier, [], [],
            new BaroBlock([]) { SourceSection = Constants.SyntheticSourceSection }
        ) { SourceSection = Constants.SyntheticSourceSection }
    )
    {
        SourceSection = Constants.PreludeSourceSection
    };

    private static BaroIdentifier Identifier(string name) => new BaroIdentifier(name)
        { SourceSection = Constants.SyntheticSourceSection };

    private static BaroParameter Parameter(string name, IBaroExpression? defaultValue = null) =>
        new BaroParameter(Identifier(name), defaultValue) { SourceSection = Constants.SyntheticSourceSection };
}