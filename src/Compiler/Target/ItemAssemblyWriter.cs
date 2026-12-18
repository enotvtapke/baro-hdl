using System.Globalization;
using System.Numerics;
using System.Xml.Linq;
using Compiler.Netlist;

namespace Compiler.Target;

public sealed class ItemAssemblyWriter
{
    private const int CircuitBoxItemId = 1;
    private const string WireItem = "wire";
    private const string ComponentResource = "fpgacircuit";

    private readonly Netlist.Netlist _netlist;
    private readonly CircuitBoxLayout _layout;
    private readonly List<Wire> _wires;
    private readonly Dictionary<Component, int> _componentIds;
    private readonly Dictionary<Endpoint, string> _portPins;

    private ItemAssemblyWriter(Netlist.Netlist netlist, CircuitBoxLayout layout)
    {
        _netlist = netlist;
        _layout = layout;
        _wires = netlist.Wires.OrderByDescending(wire => wire.IsInternal).ToList();
        _componentIds = netlist.Components.Select((component, id) => (component, id))
            .ToDictionary(numbered => numbered.component, numbered => numbered.id);
        _portPins = PortPins(netlist.Inputs, CircuitBoxPins.Input).Concat(PortPins(netlist.Outputs, CircuitBoxPins.Output))
            .ToDictionary(port => port.Port, port => port.Pin);
    }

    public static string Write(Netlist.Netlist netlist, CircuitBoxLayout layout, string name) =>
        new ItemAssemblyWriter(netlist, layout).Assembly(name) + "\n";

    private int WireItemCount => _wires.Count(wire => wire.IsInternal);

    private static IEnumerable<(Endpoint Port, string Pin)> PortPins(IEnumerable<Endpoint> ports, Func<int, string> pin) =>
        ports.Select((port, index) => (port, pin(index)));

    private XElement Assembly(string name) =>
        new("ItemAssembly",
            new XAttribute("name", name),
            new XAttribute("description", ""),
            new XAttribute("hideinmenus", "false"),
            CircuitBoxItem(),
            _netlist.Components.Select(ComponentItem),
            Enumerable.Range(0, WireItemCount).Select(WireItemElement)
        );

    private XElement CircuitBoxItem() =>
        Item("circuitbox", CircuitBoxItemId,
            new XAttribute("rect", "0,0,32,32"),
            new XElement("Holdable",
                new XAttribute("Attached", "True"),
                RequiredItem("wrench,deattachtool", "Equipped", new XAttribute("excludeditems", "multitool"))
            ),
            Container(_netlist.Components.Select((_, index) => $"{ComponentItemId(index)}")),
            Container(Enumerable.Range(0, WireItemCount).Chunk(CircuitBoxLimits.WiresPerSlot)
                .Select(stack => string.Join(';', stack.Select(WireItemId)))),
            new XElement("CircuitBox",
                RequiredItem("idcard", "Picked",
                    new XAttribute("msg", "itemmsgunauthorizedaccess"),
                    new XAttribute("ignoreineditor", "true")
                ),
                PortNode("InputNode", _layout.InputNode, _netlist.Inputs),
                PortNode("OutputNode", _layout.OutputNode, _netlist.Outputs),
                _netlist.Components.Select(ComponentNode),
                _wires.Select(WireNode)
            )
        );

    private static XElement RequiredItem(string items, string type, params XAttribute[] conditions) =>
        new("requireditem", new XAttribute("items", items), new XAttribute("type", type), conditions);

    private static XElement Container(IEnumerable<string> slots) =>
        new("ItemContainer", new XAttribute("contained", string.Join(',', slots)));

    private XElement PortNode(string node, Vector2 position, IEnumerable<Endpoint> ports) =>
        new(node,
            new XAttribute("pos", Format(position)),
            ports.Select(port => new XElement("ConnectionLabelOverride",
                new XAttribute("name", _portPins[port]),
                new XAttribute("value", port.Name)
            ))
        );

    private XElement ComponentNode(Component component, int id) =>
        new("Component",
            new XAttribute("id", id),
            new XAttribute("position", Format(_layout.Components[component])),
            new XAttribute("backingitemid", $"{id},0"),
            new XAttribute("usedresource", ComponentResource)
        );

    private XElement WireNode(Wire wire, int id) =>
        new("Wire",
            new XAttribute("id", id),
            new XAttribute("backingitemid", wire.IsInternal ? WireSlot(id) : ""),
            new XAttribute("prefab", WireItem),
            Connector("From", wire.From),
            Connector("To", wire.To)
        );

    private XElement Connector(string end, Endpoint endpoint) =>
        endpoint is Pin pin
            ? new XElement(end, new XAttribute("name", pin.Name), new XAttribute("target", _componentIds[pin.Owner]))
            : new XElement(end, new XAttribute("name", _portPins[endpoint]), new XAttribute("target", ""));

    private XElement ComponentItem(Component component, int index)
    {
        var prefab = ComponentPrefabs.Of(component.Kind);
        var settings = component.Settings.Select(setting => new XAttribute(setting.Name, setting.Value)).ToList();
        return ContainedItem(prefab.Identifier, ComponentItemId(index),
            settings.Count > 0 ? new XElement(prefab.Element, settings) : null);
    }

    private XElement WireItemElement(int index) =>
        ContainedItem(WireItem, WireItemId(index), new XElement("Wire", new XAttribute("DropOnConnect", "False")));

    private static XElement ContainedItem(string identifier, int id, XElement? component) =>
        Item(identifier, id, new XAttribute("hideinassemblypreview", "true"), component);

    private static XElement Item(string identifier, int id, params object?[] content) =>
        new("Item", new XAttribute("name", ""), new XAttribute("identifier", identifier), new XAttribute("ID", id), content);

    private static string WireSlot(int wire) =>
        $"{wire / CircuitBoxLimits.WiresPerSlot},{wire % CircuitBoxLimits.WiresPerSlot}";

    private static int ComponentItemId(int index) => CircuitBoxItemId + 1 + index;

    private int WireItemId(int index) => ComponentItemId(_netlist.Components.Count) + index;

    private static string Format(Vector2 position) =>
        string.Create(CultureInfo.InvariantCulture, $"{position.X},{position.Y}");
}
