using System.Collections.Immutable;
using Barotrauma;
using Barotrauma.Items.Components;
using Compiler.Netlist;
using Compiler.Target;
using GameVector = Microsoft.Xna.Framework.Vector2;

namespace ProgrammableCircuitBox.Circuits;

public sealed class CircuitAssembler(CircuitBox box, Circuit circuit, Character? user, ItemPrefab compiledMarker)
{
    private static readonly Identifier WireItem = "wire".ToIdentifier();

    private readonly Netlist _netlist = circuit.Netlist;

    private readonly List<(Compiler.Netlist.Wire Wire, ushort Id)> _wires = circuit.Netlist.Wires
        .OrderByDescending(wire => wire.IsInternal)
        .Select((wire, id) => (wire, (ushort)id))
        .ToList();

    private readonly Dictionary<Component, ushort> _componentIds = circuit.Netlist.Components
        .Select((component, id) => (component, id))
        .ToDictionary(numbered => numbered.component, numbered => (ushort)numbered.id);

    private int _pendingSpawns;
    private Action _onAssembled = () => { };

    public bool IsDone => _pendingSpawns == 0;

    public PortLayout Ports => new(
        Node(circuit.Layout.InputNode, _netlist.Inputs, CircuitBoxPins.Input),
        Node(circuit.Layout.OutputNode, _netlist.Outputs, CircuitBoxPins.Output)
    );

    public void Assemble(Action onAssembled)
    {
        _onAssembled = onAssembled;
        _pendingSpawns = _netlist.Components.Count + _wires.Count(wire => wire.Wire.IsInternal);
        Ports.ApplyTo(box);
        foreach (var component in _netlist.Components) SpawnComponent(component);
        foreach (var (wire, id) in _wires.Where(wire => wire.Wire.IsInternal)) SpawnWire(wire, id);
        FinishWhenSpawned();
    }

    private static PortNode Node(System.Numerics.Vector2 position, IEnumerable<Endpoint> ports, Func<int, string> pin) =>
        new(ToGame(position), ports.Select((port, index) => new PinLabel(pin(index), port.Name)).ToImmutableArray());

    private void SpawnComponent(Component component)
    {
        var prefab = ItemPrefab.Prefabs[ComponentPrefabs.Of(component.Kind).Identifier];
        CircuitBox.SpawnItem(prefab, user, box.ComponentContainer, item =>
        {
            Configure(item, component);
            box.Components.Add(new CircuitBoxComponent(
                _componentIds[component], item, ToGame(circuit.Layout.Components[component]), box, compiledMarker
            ));
            Spawned();
        });
    }

    private static void Configure(Item item, Component component)
    {
        var element = ComponentPrefabs.Of(component.Kind).Element;
        var configured = item.Components.First(itemComponent => itemComponent.GetType().Name == element);
        foreach (var setting in component.Settings)
        {
            var property = configured.SerializableProperties[setting.Name.ToIdentifier()];
            property.TrySetValue(configured, setting.Value);
            GameNetwork.CreateVanillaEntityEvent(item, new Item.ChangePropertyEventData(property, configured));
        }
    }

    private void SpawnWire(Compiler.Netlist.Wire wire, ushort id) =>
        CircuitBox.SpawnItem(ItemPrefab.Prefabs[WireItem], user, box.WireContainer, item =>
        {
            Connect(wire, id, Option.Some(item));
            Spawned();
        });

    private void Spawned()
    {
        _pendingSpawns--;
        FinishWhenSpawned();
    }

    private void FinishWhenSpawned()
    {
        if (!IsDone) return;

        foreach (var (wire, id) in _wires.Where(wire => !wire.Wire.IsInternal)) Connect(wire, id, Option.None);
        box.OnViewUpdateProjSpecific();
        _onAssembled();
    }

    private void Connect(Compiler.Netlist.Wire wire, ushort id, Option<Item> backingItem) =>
        box.Wires.Add(new CircuitBoxWire(
            box, id, backingItem, Connection(wire.From), Connection(wire.To), ItemPrefab.Prefabs[WireItem]
        ));

    private CircuitBoxConnection Connection(Endpoint endpoint)
    {
        Option<ushort> owner = endpoint is Pin pin ? Option.Some(_componentIds[pin.Owner]) : Option.None;
        return new CircuitBoxConnectorIdentifier(PinName(endpoint).ToIdentifier(), owner).FindConnection(box)
            .TryUnwrap(out var connection)
            ? connection
            : throw new InvalidOperationException($"Circuit box has no pin '{PinName(endpoint)}'");
    }

    private string PinName(Endpoint endpoint) =>
        endpoint switch
        {
            InputPort input => CircuitBoxPins.Input(_netlist.Inputs.ToList().IndexOf(input)),
            OutputPort output => CircuitBoxPins.Output(_netlist.Outputs.ToList().IndexOf(output)),
            _ => endpoint.Name
        };

    private static GameVector ToGame(System.Numerics.Vector2 position) => new(position.X, position.Y);
}
