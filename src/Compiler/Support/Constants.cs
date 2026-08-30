using Compiler.Ir;
using Compiler.Source;

namespace Compiler.Support;

public static class Constants
{
    private static readonly SourceFile SyntheticSourceFile =
        new(new AbsolutePath(OperatingSystem.IsWindows() ? @"C:\synthetic" : "/synthetic"), "");

    public static readonly SourceSection SyntheticSourceSection =
        new(-1, -1, -1, -1, SyntheticSourceFile);

    public static readonly BaroIdentifier MainIdentifier =
        new BaroIdentifier("Main") { SourceSection = SyntheticSourceSection };
}