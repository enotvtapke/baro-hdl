using Compiler.Diagnostics;

namespace Compiler.Target;

public sealed record Circuit(Netlist.Netlist Netlist, CircuitBoxLayout Layout)
{
    public static Circuit? Place(Netlist.Netlist netlist, DiagnosticsContainer diagnostics)
    {
        new CircuitBoxLimits(diagnostics).Check(netlist);
        return diagnostics.HasErrors ? null : new Circuit(netlist, CircuitBoxLayout.Arrange(netlist));
    }
}
