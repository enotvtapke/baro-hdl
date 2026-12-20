using Barotrauma;
using ProgrammableCircuitBox.Networking;

namespace ProgrammableCircuitBox;

public static class CompilerClient
{
    public static bool IsConnected => GameMain.Client is not null;

    public static void Register() =>
        GameNetwork.RegisterHandler<CompilerMessage, CompilerState>(CompilerMessage.State, Apply);

    public static void RequestState(BaroCompiler compiler) =>
        GameNetwork.Send(CompilerMessage.RequestState, new StateRequest(compiler.Item.ID));

    public static void RequestCompile(BaroCompiler compiler, string source) =>
        GameNetwork.Send(CompilerMessage.Compile, new CompileRequest(compiler.Item.ID, source));

    private static void Apply(CompilerState state) => BaroCompiler.Find(state.ItemId)?.Apply(state);
}
