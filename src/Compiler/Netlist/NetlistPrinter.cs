namespace Compiler.Netlist;

public sealed class NetlistPrinter
{
    private readonly Dictionary<Component, string> _names;

    private NetlistPrinter(Netlist netlist)
    {
        _names = netlist.Components
            .Select((component, index) => (component, name: $"{component.Kind}#{index}"))
            .ToDictionary(named => named.component, named => named.name);
    }

    public static string Print(Netlist netlist) => new NetlistPrinter(netlist).Render(netlist);

    private string Render(Netlist netlist)
    {
        IEnumerable<IEnumerable<string>> sections =
        [
            netlist.Inputs.Select(input => $"input {input.Name}"),
            netlist.Outputs.Select(output => $"output {output.Name}"),
            netlist.Components.Select(Render),
            netlist.Wires.Select(wire => $"{Render(wire.From)} -> {Render(wire.To)}")
        ];
        return string.Join("\n", sections.Select(lines => string.Concat(lines.Select(line => line + "\n")))
            .Where(section => section.Length > 0));
    }

    private string Render(Component component)
    {
        var settings = string.Join(", ", component.Settings.Select(setting => $"{setting.Name}=\"{setting.Value}\""));
        return settings.Length > 0 ? $"{_names[component]}[{settings}]" : _names[component];
    }

    private string Render(Endpoint endpoint) =>
        endpoint is Pin pin ? $"{_names[pin.Owner]}.{pin.Name}" : endpoint.Name;
}
