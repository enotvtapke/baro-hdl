using Compiler.Lowerings.NameResolution;

namespace Compiler.Target;

public sealed record ComponentPrefab(string Identifier, string Element);

public static class ComponentPrefabs
{
    public static ComponentPrefab Of(BuiltIn kind) =>
        kind switch
        {
            BuiltIn.And => new("andcomponent", "AndComponent"),
            BuiltIn.Or => new("orcomponent", "OrComponent"),
            BuiltIn.Xor => new("xorcomponent", "XorComponent"),
            BuiltIn.Equals => new("equalscomponent", "EqualsComponent"),
            BuiltIn.Greater => new("greatercomponent", "GreaterComponent"),
            BuiltIn.Not => new("notcomponent", "NotComponent"),
            BuiltIn.SignalCheck => new("signalcheckcomponent", "SignalCheckComponent"),
            BuiltIn.RegExFind => new("regexcomponent", "RegExFindComponent"),
            BuiltIn.Adder => new("addercomponent", "AdderComponent"),
            BuiltIn.Subtract => new("subtractcomponent", "SubtractComponent"),
            BuiltIn.Multiply => new("multiplycomponent", "MultiplyComponent"),
            BuiltIn.Divide => new("dividecomponent", "DivideComponent"),
            BuiltIn.Modulo => new("modulocomponent", "ModuloComponent"),
            BuiltIn.Exponentiation => new("powcomponent", "ExponentiationComponent"),
            BuiltIn.Abs => new("abscomponent", "FunctionComponent"),
            BuiltIn.Ceil => new("ceilcomponent", "FunctionComponent"),
            BuiltIn.Floor => new("floorcomponent", "FunctionComponent"),
            BuiltIn.Round => new("roundcomponent", "FunctionComponent"),
            BuiltIn.Factorial => new("factorialcomponent", "FunctionComponent"),
            BuiltIn.SquareRoot => new("squarerootcomponent", "FunctionComponent"),
            BuiltIn.Sin => new("sincomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Cos => new("coscomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Tan => new("tancomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Asin => new("asincomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Acos => new("acoscomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Atan => new("atancomponent", "TrigonometricFunctionComponent"),
            BuiltIn.Color => new("colorcomponent", "ColorComponent"),
            BuiltIn.Concatenation => new("concatcomponent", "ConcatComponent"),
            BuiltIn.Delay => new("delaycomponent", "DelayComponent"),
            BuiltIn.Memory => new("memorycomponent", "MemoryComponent"),
            BuiltIn.Oscillator => new("oscillator", "OscillatorComponent"),
            BuiltIn.Relay => new("relaycomponent", "RelayComponent"),
            BuiltIn.Wifi => new("wificomponent", "WifiComponent"),
            BuiltIn.InputSelector => new("multiplexercomponent", "MultiplexerComponent"),
            BuiltIn.OutputSelector => new("demultiplexercomponent", "DemultiplexerComponent"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Built-in has no Barotrauma item")
        };
}
