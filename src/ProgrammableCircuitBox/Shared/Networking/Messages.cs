using Barotrauma;

namespace ProgrammableCircuitBox.Networking;

public enum CompilerMessage
{
    RequestState,
    Compile,
    State
}

[NetworkSerialize]
public readonly record struct StateRequest(ushort ItemId) : INetSerializableStruct;

[NetworkSerialize]
public readonly record struct CompileRequest(ushort ItemId, string Source) : INetSerializableStruct;

[NetworkSerialize]
public readonly record struct CompilerState(ushort ItemId, string Source, string Output) : INetSerializableStruct;
