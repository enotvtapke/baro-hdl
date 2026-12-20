namespace ProgrammableCircuitBox;

public sealed partial class Plugin
{
    private partial void RegisterNetworkHandlers() => CompilerServer.Register();
}
