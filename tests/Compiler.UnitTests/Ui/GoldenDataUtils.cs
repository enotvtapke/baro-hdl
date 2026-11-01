namespace Compiler.UnitTests.Ui;

internal static class Golden
{
    public const string BlessVariable = "BARO_BLESS";

    private static bool Blessing =>
        Environment.GetEnvironmentVariable(BlessVariable) is "1" or "true";

    public static void Verify(string actual, string goldenPath)
    {
        actual = actual.ReplaceLineEndings("\n");

        if (Blessing)
        {
            if (actual.Length == 0) File.Delete(goldenPath);
            else File.WriteAllText(goldenPath, actual);
            return;
        }

        string expected;
        if (!File.Exists(goldenPath))
        {
            if (actual != "") File.WriteAllText(goldenPath, actual);
            expected = "";
        }
        else
        {
            expected = File.ReadAllText(goldenPath).ReplaceLineEndings("\n");
        }

        Assert.True(
            expected == actual,
            $"""
             Output differs from {goldenPath}
             Run the tests with {BlessVariable}=1 to regenerate the expected output.
             ---- expected ----
             {expected}
             ---- actual ----
             {actual}
             ---- end ----
             """
        );
    }
}
