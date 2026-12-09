using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

internal static class SettingTypes
{
    internal static string? Mismatch(BaroParameter setting, IValue value) =>
        Accepts(setting.DefaultValue, value)
            ? null
            : $"Setting {setting.Name} must be {Expected(setting.DefaultValue)}, but its value is {Actual(value)}";

    private static bool Accepts(IBaroExpression? declared, IValue value) =>
        (declared, value) switch
        {
            (_, BaroDynamic or BaroError) => true,
            (BaroBoolLiteral, BaroBool) => true,
            (BaroIntLiteral, BaroInt) => true,
            (BaroFloatLiteral, BaroInt or BaroFloat) => true,
            (BaroStringLiteral, BaroString or BaroInt or BaroFloat) => true,
            _ => false
        };

    private static string Expected(IBaroExpression? declared) =>
        declared switch
        {
            BaroBoolLiteral => "a boolean",
            BaroIntLiteral => "an integer",
            BaroFloatLiteral => "a number",
            BaroStringLiteral => "a string or a number",
            _ => "a static value"
        };

    private static string Actual(IValue value) =>
        value switch
        {
            BaroBool => "a boolean",
            BaroInt => "an integer",
            BaroFloat => "a fractional number",
            BaroString => "a string",
            BaroStruct => "a struct",
            BaroClosure or BaroBuiltin => "a macro",
            _ => "not a value"
        };
}
