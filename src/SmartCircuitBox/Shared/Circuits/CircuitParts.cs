using System.Collections.Immutable;
using Barotrauma;

namespace SmartCircuitBox.Circuits;

public enum CircuitEventKind : byte
{
    Reset,
    Parts
}

[NetworkSerialize]
public readonly record struct CircuitParts(
    ImmutableArray<CircuitBoxServerCreateComponentEvent> Components,
    ImmutableArray<CircuitBoxServerCreateWireEvent> Wires
) : INetSerializableStruct;
