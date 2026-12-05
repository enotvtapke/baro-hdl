using Compiler.Lowerings.NameResolution;

namespace Compiler.Netlist;

public class Component(BuiltIn Kind, Dictionary<string, string> Settings);

public abstract record Endpoint(string Name);
    
public record Pin(string Name, Component Owner) : Endpoint(Name);

public record InputPort(string Name) : Endpoint(Name);

public record OutputPort(string Name) : Endpoint(Name);

public record Wire(Endpoint From, Endpoint To);

public record Netlist(List<Component> Components, List<Wire> Wires, List<InputPort> Inputs, List<OutputPort> Outputs);
