using Compiler.Lowerings.NameResolution;
using Compiler.Source;

namespace Compiler.Netlist;

public sealed record Setting(string Name, string Value);

public sealed class Component(
    BuiltIn kind,
    IReadOnlyList<Setting> settings,
    IReadOnlyList<string> inputs,
    IReadOnlyList<string> outputs,
    SourceSection origin
)
{
    public BuiltIn Kind => kind;
    public IReadOnlyList<Setting> Settings => settings;
    public IReadOnlyList<string> Inputs => inputs;
    public IReadOnlyList<string> Outputs => outputs;
    public SourceSection Origin => origin;
}

public abstract record Endpoint(string Name);

public sealed record Pin(string Name, Component Owner) : Endpoint(Name);

public sealed record InputPort(string Name, SourceSection Origin) : Endpoint(Name);

public sealed record OutputPort(string Name, SourceSection Origin) : Endpoint(Name);

public sealed record Wire(Endpoint From, Endpoint To)
{
    public bool IsInternal => From is Pin && To is Pin;
}

public sealed record Netlist(
    IReadOnlyList<Component> Components,
    IReadOnlyList<Wire> Wires,
    IReadOnlyList<InputPort> Inputs,
    IReadOnlyList<OutputPort> Outputs
)
{
    public IEnumerable<(Pin From, Pin To)> InternalWires =>
        Wires.Where(wire => wire.IsInternal).Select(wire => ((Pin)wire.From, (Pin)wire.To));
}
