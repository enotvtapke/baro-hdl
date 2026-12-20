using System.Xml.Linq;

namespace ProgrammableCircuitBox.Conversion;

public static class VanillaBoxes
{
    private const string ProgrammableBox = "programmablecircuitbox";
    private const string VanillaBox = "circuitbox";
    private const string Fpga = "fpgacircuit";
    private const string UntintedSpriteColor = "255,255,255,255";

    public static int ReplaceProgrammableBoxes(XElement submarine)
    {
        var boxes = submarine.Descendants("Item").Where(item => Identifier(item) == ProgrammableBox).ToList();
        foreach (var box in boxes) Replace(box, submarine);
        return boxes.Count;
    }

    private static void Replace(XElement box, XElement submarine)
    {
        var fpgaContainer = box.Elements("ItemContainer").First();
        var fpgas = ContainedIds(fpgaContainer);
        submarine.Descendants("Item").Where(item => fpgas.Contains((string?)item.Attribute("ID") ?? "")).Remove();
        fpgaContainer.Remove();
        box.Elements(nameof(BaroCompiler)).Remove();

        box.SetAttributeValue("identifier", VanillaBox);
        box.SetAttributeValue("SpriteColor", UntintedSpriteColor);
        foreach (var compiled in box.Elements("CircuitBox").Elements("Component").Where(IsCompiled))
            compiled.SetAttributeValue("usedresource", Fpga);
    }

    private static string Identifier(XElement item) => (string?)item.Attribute("identifier") ?? "";

    private static bool IsCompiled(XElement component) => (string?)component.Attribute("usedresource") == ProgrammableBox;

    private static HashSet<string> ContainedIds(XElement container) =>
        ((string?)container.Attribute("contained") ?? "")
        .Split(',', ';')
        .Where(id => id.Length > 0)
        .ToHashSet();
}
