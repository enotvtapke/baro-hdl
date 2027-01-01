using Barotrauma;
using Barotrauma.Networking;
using ProgrammableCircuitBox.Circuits;
using ProgrammableCircuitBox.Networking;

namespace ProgrammableCircuitBox;

public sealed partial class BaroCompiler
{
    private const int ComponentsPerEvent = 40;
    private const int WiresPerEvent = 12;

    public bool CanBeProgrammedBy(Client client) =>
        Item.CanClientAccess(client) && Box.HasRequiredItems(client.Character, addMessage: false);

    public void ServerEventWrite(IWriteMessage msg, Client c, NetEntityEvent.IData? extraData = null)
    {
        var circuitEvent = ExtractEventData<CircuitEvent>(extraData);
        msg.WriteByte((byte)circuitEvent.Kind);
        circuitEvent.Payload.Write(msg);
    }

    partial void PublishState() => GameNetwork.Broadcast(CompilerMessage.State, State);

    partial void PublishReset(PortLayout ports)
    {
        Publish(CircuitEventKind.Reset, ports.Inputs);
        Publish(CircuitEventKind.OutputPorts, ports.Outputs);
    }

    partial void PublishCircuit()
    {
        foreach (var parts in CircuitParts) Publish(CircuitEventKind.Parts, parts);
    }

    private IEnumerable<CircuitParts> CircuitParts =>
        Box.Components.Select(ComponentEvent).Chunk(ComponentsPerEvent)
            .Select(components => new CircuitParts([..components], []))
            .Concat(Box.Wires.Select(WireEvent).Chunk(WiresPerEvent).Select(wires => new CircuitParts([], [..wires])));

    private void Publish(CircuitEventKind kind, INetSerializableStruct payload) =>
        Item.CreateServerEvent(this, new CircuitEvent(kind, payload));

    private static CircuitBoxServerCreateComponentEvent ComponentEvent(CircuitBoxComponent component) =>
        new(component.Item.ID, component.UsedResource.UintIdentifier, component.ID, component.Position);

    private static CircuitBoxServerCreateWireEvent WireEvent(CircuitBoxWire wire) =>
        new(
            new CircuitBoxClientAddWireEvent(
                wire.Color,
                CircuitBoxConnectorIdentifier.FromConnection(wire.From),
                CircuitBoxConnectorIdentifier.FromConnection(wire.To),
                wire.UsedItemPrefab.UintIdentifier
            ),
            wire.ID,
            wire.BackingWire.Select(item => item.ID)
        );

    private sealed class CircuitEvent(CircuitEventKind kind, INetSerializableStruct payload) : IEventData
    {
        public CircuitEventKind Kind => kind;
        public INetSerializableStruct Payload => payload;
    }
}
