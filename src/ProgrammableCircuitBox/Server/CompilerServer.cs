using Barotrauma.Networking;
using ProgrammableCircuitBox.Networking;

namespace ProgrammableCircuitBox;

public static class CompilerServer
{
    public static void Register()
    {
        GameNetwork.RegisterHandler<CompilerMessage, StateRequest>(CompilerMessage.RequestState, SendState);
        GameNetwork.RegisterHandler<CompilerMessage, CompileRequest>(CompilerMessage.Compile, Compile);
    }

    private static void SendState(StateRequest request, Client client)
    {
        if (BaroCompiler.Find(request.ItemId) is { } compiler)
            GameNetwork.SendToClient(client, CompilerMessage.State, compiler.State);
    }

    private static void Compile(CompileRequest request, Client client)
    {
        if (request.Source.Length > BaroCompiler.MaxSourceLength) return;
        if (BaroCompiler.Find(request.ItemId) is not { } compiler || !compiler.CanBeProgrammedBy(client)) return;

        compiler.Submit(request.Source, client.Character);
    }
}
