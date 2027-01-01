using System.Collections.Immutable;
using Barotrauma;

namespace ProgrammableCircuitBox.Circuits;

public enum CircuitEventKind : byte
{
    Reset,
    OutputPorts,
    Parts
}

[NetworkSerialize]
public readonly record struct CircuitParts(
    ImmutableArray<CircuitBoxServerCreateComponentEvent> Components,
    ImmutableArray<CircuitBoxServerCreateWireEvent> Wires
) : INetSerializableStruct;
