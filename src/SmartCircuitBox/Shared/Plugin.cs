using Barotrauma.Plugins;

namespace SmartCircuitBox;

public sealed partial class Plugin : IBarotraumaPlugin
{
    public void Init()
    {
        ItemComponentRegistrar.RegisterItemComponent<BaroCompiler>();
    }

    public void OnContentLoaded()
    {
    }

    public void Dispose()
    {
    }
}
