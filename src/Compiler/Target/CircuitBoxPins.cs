namespace Compiler.Target;

public static class CircuitBoxPins
{
    public static string Input(int index) => $"signal_in{index}";

    public static string Output(int index) => $"signal_out{index}";
}
