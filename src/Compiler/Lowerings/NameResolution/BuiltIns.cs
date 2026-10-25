using Compiler.Ir;
using Compiler.Support;
using static Compiler.Lowerings.NameResolution.BuiltIn;

namespace Compiler.Lowerings.NameResolution;

/// <summary>
/// Names of the built-in components defined in <see cref="BuiltIns.Prelude"/>.
/// The enum member name is the identifier the component is referred to by in source code.
/// </summary>
public enum BuiltIn
{
    // Logic
    And,
    Or,
    Xor,
    Equals,
    Greater,
    Not,
    SignalCheck,
    RegExFind,

    // Math
    Adder,
    Subtract,
    Multiply,
    Divide,
    Modulo,
    Exponentiation,
    Abs,
    Ceil,
    Floor,
    Round,
    Factorial,
    SquareRoot,

    // Trigonometry
    Sin,
    Cos,
    Tan,
    Asin,
    Acos,
    Atan,

    // Misc
    Color,
    Concatenation,
    Delay,
    Memory,
    Oscillator,
    Relay,
    Wifi,
    InputSelector,
    OutputSelector,
}

/// <summary>
/// Barotrauma wiring components exposed as built-in macros (https://barotraumagame.com/wiki/Wiring_Components).
/// Pins use the in-game connection ids, settings are the components' editable properties with their in-game defaults.
/// Booleans are represented as 0/1 and enums as their integer value since the language has no literals for them.
/// </summary>
public static class BuiltIns
{
    public static BaroBuiltInDefinition? ByName(BuiltIn name) =>
        Prelude.GlobalDefinitions.Find(d => d.Name.Name == name.ToString()) as BaroBuiltInDefinition;

    public static BaroModule Prelude => new BaroModule(
        [],
        [
            // Logic
            Component(And, BooleanOperatorSettings(), BinaryComparisonPins(), ["signal_out"]),
            Component(Or, BooleanOperatorSettings(), BinaryComparisonPins(), ["signal_out"]),
            Component(Xor, BooleanOperatorSettings(), BinaryComparisonPins(), ["signal_out"]),
            Component(BuiltIn.Equals, BooleanOperatorSettings(), BinaryComparisonPins(), ["signal_out"]),
            Component(Greater, BooleanOperatorSettings(), BinaryComparisonPins(), ["signal_out"]),
            Component(Not, [Setting("ContinuousOutput", 0)], [Pin("signal_in")], ["signal_out"]),
            Component(
                SignalCheck,
                [
                    Setting("TargetSignal", ""),
                    Setting("Output", "1"),
                    Setting("FalseOutput", "0"),
                    Setting("MaxOutputLength", 200),
                ],
                [Pin("signal_in"), Optional("set_output"), Optional("set_targetsignal")],
                ["signal_out"]
            ),
            Component(
                RegExFind,
                [
                    Setting("Expression", ""),
                    Setting("Output", "1"),
                    Setting("FalseOutput", "0"),
                    Setting("UseCaptureGroup", 0),
                    Setting("OutputEmptyCaptureGroup", 0),
                    Setting("ContinuousOutput", 1),
                    Setting("MaxOutputLength", 200),
                ],
                [Pin("signal_in"), Optional("set_output")],
                ["signal_out"]
            ),

            // Math
            Component(Adder, ArithmeticSettings(), BinaryPins(), ["signal_out"]),
            Component(Subtract, ArithmeticSettings(), BinaryPins(), ["signal_out"]),
            Component(Multiply, ArithmeticSettings(), BinaryPins(), ["signal_out"]),
            Component(Divide, ArithmeticSettings(), BinaryPins(), ["signal_out"]),
            Component(Modulo, [Setting("Modulus", 1.0)], [Pin("signal_in"), Optional("set_modulus")], ["signal_out"]),
            Component(
                Exponentiation, [Setting("Exponent", 1.0)], [Pin("signal_in"), Optional("set_exponent")], ["signal_out"]
            ),
            Component(Abs, [], [Pin("signal_in")], ["signal_out"]),
            Component(Ceil, [], [Pin("signal_in")], ["signal_out"]),
            Component(Floor, [], [Pin("signal_in")], ["signal_out"]),
            Component(Round, [], [Pin("signal_in")], ["signal_out"]),
            Component(Factorial, [], [Pin("signal_in")], ["signal_out"]),
            Component(SquareRoot, [], [Pin("signal_in")], ["signal_out"]),

            // Trigonometry
            Component(Sin, TrigonometricSettings(), [Pin("signal_in")], ["signal_out"]),
            Component(Cos, TrigonometricSettings(), [Pin("signal_in")], ["signal_out"]),
            Component(Tan, TrigonometricSettings(), [Pin("signal_in")], ["signal_out"]),
            Component(Asin, TrigonometricSettings(), [Pin("signal_in")], ["signal_out"]),
            Component(Acos, TrigonometricSettings(), [Pin("signal_in")], ["signal_out"]),
            // When signal_in_x/signal_in_y are connected the input is treated as a vector and Atan2 is computed
            Component(
                Atan,
                TrigonometricSettings(),
                [Optional("signal_in"), Optional("signal_in_x"), Optional("signal_in_y")],
                ["signal_out"]
            ),

            // Misc
            Component(
                Color,
                [Setting("UseHSV", 0)],
                [Pin("signal_r"), Pin("signal_g"), Pin("signal_b"), Optional("signal_a")],
                ["signal_out"]
            ),
            Component(
                Concatenation,
                [Setting("Separator", ""), Setting("TimeFrame", 0.0), Setting("MaxOutputLength", 256)],
                BinaryPins(),
                ["signal_out"]
            ),
            Component(
                Delay,
                [
                    Setting("Delay", 1.0),
                    Setting("ResetWhenSignalReceived", 0),
                    Setting("ResetWhenDifferentSignalReceived", 0),
                ],
                [Pin("signal_in"), Optional("set_delay")],
                ["signal_out"]
            ),
            Component(
                Memory,
                [Setting("Value", ""), Setting("Writeable", 1), Setting("MaxValueLength", 200)],
                [Pin("signal_in"), Optional("lock_state")],
                ["signal_out"]
            ),
            // OutputType: 0 = Pulse, 1 = Sawtooth, 2 = Sine, 3 = Square, 4 = Triangle
            Component(
                Oscillator,
                [Setting("Frequency", 1.0), Setting("OutputType", 0)],
                [Optional("set_frequency"), Optional("set_outputtype")],
                ["signal_out"]
            ),
            Component(
                Relay,
                [Setting("IsOn", 1), Setting("MaxPower", 1000.0)],
                [Optional("power_in"), ..OptionalNumbered("signal_in", 1, 5), Optional("toggle"), Optional("set_state")],
                ["power_out", ..Numbered("signal_out", 1, 5), "state_out", "load_value_out", "power_value_out"]
            ),
            Component(
                Wifi,
                [
                    Setting("Channel", 0),
                    Setting("Range", 20000.0),
                    Setting("AllowCrossTeamCommunication", 0),
                    Setting("MinChatMessageInterval", 1.0),
                    Setting("DiscardDuplicateChatMessages", 0),
                ],
                [Pin("signal_in"), Optional("set_channel")],
                ["signal_out"]
            ),
            Component(
                InputSelector,
                SelectorSettings(),
                [..OptionalNumbered("signal_in", 0, 10), Optional("set_input"), Optional("move_input")],
                ["signal_out", "selected_input_out"]
            ),
            Component(
                OutputSelector,
                SelectorSettings(),
                [Pin("signal_in"), Optional("set_output"), Optional("move_output")],
                [..Numbered("signal_out", 0, 10), "selected_output_out"]
            ),
        ],
        new BaroMacroDefinition(
            Visibility.Public, Constants.MainIdentifier, [], [],
            new BaroBlock([], new BaroIntLiteral(0) { SourceSection = Constants.SyntheticSourceSection })
                { SourceSection = Constants.SyntheticSourceSection }
        ) { SourceSection = Constants.SyntheticSourceSection }
    )
    {
        SourceSection = Constants.PreludeSourceSection
    };

    private static List<BaroParameter> BooleanOperatorSettings() =>
    [
        Setting("TimeFrame", 0.0),
        Setting("Output", "1"),
        Setting("FalseOutput", "0"),
        Setting("MaxOutputLength", 200),
    ];

    private static List<BaroParameter> ArithmeticSettings() =>
        [Setting("ClampMin", -999999.0), Setting("ClampMax", 999999.0), Setting("TimeFrame", 0.0)];

    private static List<BaroParameter> TrigonometricSettings() => [Setting("UseRadians", 0)];

    private static List<BaroParameter> SelectorSettings() =>
        [Setting("SelectedConnection", 0), Setting("WrapAround", 1), Setting("SkipEmptyConnections", 1)];

    private static List<BaroParameter> BinaryPins() => [Pin("signal_in1"), Pin("signal_in2")];

    private static List<BaroParameter> BinaryComparisonPins() => [..BinaryPins(), Optional("set_output")];

    private static BaroBuiltInDefinition Component(
        BuiltIn name,
        List<BaroParameter> settings,
        List<BaroParameter> inputs,
        List<string> outputs
    ) => new(Identifier(name.ToString()), settings, inputs, outputs.Select(Identifier).ToList())
        { SourceSection = Constants.SyntheticSourceSection };

    private static IEnumerable<string> Numbered(string prefix, int from, int count) =>
        Enumerable.Range(from, count).Select(i => prefix + i);

    private static IEnumerable<BaroParameter> OptionalNumbered(string prefix, int from, int count) =>
        Numbered(prefix, from, count).Select(Optional);

    private static BaroParameter Pin(string name) => Parameter(name);

    private static BaroParameter Optional(string name) =>
        Parameter(name, new BaroNotConnectedLiteral { SourceSection = Constants.SyntheticSourceSection });

    private static BaroParameter Setting(string name, long value) =>
        Parameter(name, new BaroIntLiteral(value) { SourceSection = Constants.SyntheticSourceSection });

    private static BaroParameter Setting(string name, double value) =>
        Parameter(name, new BaroFloatLiteral(value) { SourceSection = Constants.SyntheticSourceSection });

    private static BaroParameter Setting(string name, string value) =>
        Parameter(name, new BaroStringLiteral(value) { SourceSection = Constants.SyntheticSourceSection });

    private static BaroIdentifier Identifier(string name) => new BaroIdentifier(name)
        { SourceSection = Constants.SyntheticSourceSection };

    private static BaroParameter Parameter(string name, IBaroExpression? defaultValue = null) =>
        new BaroParameter(Identifier(name), defaultValue) { SourceSection = Constants.SyntheticSourceSection };
}
