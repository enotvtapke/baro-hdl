using Barotrauma.Plugins;
using ProgrammableCircuitBox.Conversion;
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
        VanillaExport.Register();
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
