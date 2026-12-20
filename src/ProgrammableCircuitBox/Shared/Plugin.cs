using Barotrauma.Plugins;
using ProgrammableCircuitBox.Networking;

namespace ProgrammableCircuitBox;

public sealed partial class Plugin : IBarotraumaPlugin
{
    public void Init()
    {
        ItemComponentRegistrar.RegisterItemComponent<BaroCompiler>();
        GameNetwork.RegisterNetworkHeaders<CompilerMessage>();
        RegisterNetworkHandlers();
        HarmonyProvider.PatchAll();
        RegisterDebugCommands();
    }

    public void OnContentLoaded()
    {
    }

    public void Dispose()
    {
    }

    private partial void RegisterNetworkHandlers();

    partial void RegisterDebugCommands();
}
