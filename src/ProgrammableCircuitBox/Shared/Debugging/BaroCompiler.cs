using Barotrauma;

namespace ProgrammableCircuitBox;

public sealed partial class BaroCompiler
{
    public void SetFpgas(int count)
    {
        if (_fpgaContainer is null) return;

        var installed = _fpgaContainer.Inventory.AllItems.ToList();
        foreach (var surplus in installed.Skip(count)) Entity.Spawner.AddItemToRemoveQueue(surplus);
        for (var missing = count - installed.Count; missing > 0; missing--)
            Entity.Spawner.AddItemToSpawnQueue(ItemPrefab.Prefabs[Fpga], _fpgaContainer.Inventory);
    }
}
