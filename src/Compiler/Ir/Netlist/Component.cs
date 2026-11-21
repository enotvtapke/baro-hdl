using Compiler.Lowerings.NameResolution;

namespace Compiler.Ir.Netlist;

public record Component(BuiltIn Kind, Dictionary<string, string> Settings);

public record Pin(string Name, Component Owner);

public record Wire(Pin From, Pin To);

public record NetList(List<Component> Components, List<Wire> Pins);
