global using static ProgrammableCircuitBox.Services;
using Barotrauma.Plugins;

namespace ProgrammableCircuitBox;

public static class Services
{
    public static readonly IItemComponentRegistrar ItemComponentRegistrar =
        PluginServiceProvider.GetService<IItemComponentRegistrar>();

    public static readonly IGameNetwork GameNetwork = PluginServiceProvider.GetService<IGameNetwork>();

    public static readonly IHarmonyProvider HarmonyProvider = PluginServiceProvider.GetService<IHarmonyProvider>();

    public static readonly IDebugConsole GameConsole = PluginServiceProvider.GetService<IDebugConsole>();
}
