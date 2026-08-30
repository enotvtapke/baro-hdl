using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Support;

public static class Constants
{
    public static SourceSection SyntheticSourceSection =
        new SourceSection(-1, -1, -1, -1, new SourceFile(new AbsolutePath("/"), ""));

    public static BaroIdentifier MainIdentifier = new BaroIdentifier("Main") { SourceSection = SyntheticSourceSection };
}