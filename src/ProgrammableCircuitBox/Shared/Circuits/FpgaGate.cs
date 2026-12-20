using Barotrauma;
using Barotrauma.Items.Components;
using HarmonyLib;

namespace ProgrammableCircuitBox.Circuits;

[HarmonyPatch]
public static class FpgaGate
{
    [HarmonyPrefix]
    [HarmonyPatch(typeof(CircuitBox), nameof(CircuitBox.ReceiveSignal))]
    public static bool PassInput(CircuitBox __instance) => !IsStarved(__instance);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CircuitBoxOutputConnection), nameof(CircuitBoxOutputConnection.ReceiveSignal))]
    public static bool PassOutput(CircuitBoxOutputConnection __instance) => !IsStarved(__instance.CircuitBox);

    [HarmonyPrefix]
    [HarmonyPatch(typeof(CircuitBox), nameof(CircuitBox.CreateRefundItemsForUsedResources))]
    public static void RefundOnlyHandPlacedParts(CircuitBox __instance, ref IReadOnlyCollection<ushort> ids)
    {
        if (__instance.Item.GetComponent<BaroCompiler>() is not { } compiler) return;

        var compiled = __instance.Components.Where(compiler.IsCompiled).Select(component => component.ID).ToHashSet();
        ids = ids.Where(id => !compiled.Contains(id)).ToList();
    }

    private static bool IsStarved(CircuitBox box) => box.Item.GetComponent<BaroCompiler>() is { IsStarved: true };
}
