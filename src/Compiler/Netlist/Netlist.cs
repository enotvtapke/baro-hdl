using Compiler.Lowerings.NameResolution;

namespace Compiler.Netlist;

public class Component(BuiltIn Kind, Dictionary<string, string> Settings);

public record Pin(string Name, Component Owner);

public record Wire(Pin From, Pin To);

public record Netlist(List<Component> Components, List<Wire> Wires);
