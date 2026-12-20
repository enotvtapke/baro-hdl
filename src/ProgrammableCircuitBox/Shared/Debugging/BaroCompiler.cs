using Barotrauma;

namespace ProgrammableCircuitBox;

public sealed partial class BaroCompiler
{
    public void SetFpgas(int count)
    {
        var installed = FpgaContainer.Inventory.AllItems.ToList();
        foreach (var surplus in installed.Skip(count)) Entity.Spawner.AddItemToRemoveQueue(surplus);
        for (var missing = count - installed.Count; missing > 0; missing--)
            Entity.Spawner.AddItemToSpawnQueue(ItemPrefab.Prefabs[Fpga], FpgaContainer.Inventory);
    }
}
