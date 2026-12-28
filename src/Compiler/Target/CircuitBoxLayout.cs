using System.Numerics;
using Compiler.Netlist;

namespace Compiler.Target;

public sealed record CircuitBoxLayout(
    IReadOnlyDictionary<Component, Vector2> Components,
    Vector2 InputNode,
    Vector2 OutputNode
)
{
    private const float WidestComponentWidth = 768;
    private const float ColumnGap = 128;
    private const float ColumnPitch = WidestComponentWidth + ColumnGap;
    private const float RowGap = 96;
    private const float ColumnHeightLimit = 1536;
    private const int ColumnsPerBand = 7;
    private const float NodePadding = 64;
    private const float PinHeight = 32;

    public static CircuitBoxLayout Arrange(Netlist.Netlist netlist)
    {
        var bands = Columns(netlist).Chunk(ColumnsPerBand).ToList();
        var width = bands.Select(band => band.Length).DefaultIfEmpty(1).Max();
        var components = new Dictionary<Component, Vector2>();
        var top = bands.Sum(Height) / 2;
        foreach (var band in bands)
        {
            foreach (var (column, index) in band.Select((column, index) => (column, index)))
                Place(column, X(index, width), top, components);
            top -= Height(band);
        }

        return new CircuitBoxLayout(components, new Vector2(X(-1, width), 0), new Vector2(X(width, width), 0));
    }

    private static float X(int column, int width) => (column - (width - 1) / 2f) * ColumnPitch;

    private static void Place(List<Component> column, float x, float top, Dictionary<Component, Vector2> components)
    {
        foreach (var component in column)
        {
            components[component] = new Vector2(x, top - Height(component) / 2);
            top -= Height(component) + RowGap;
        }
    }

    private static IEnumerable<List<Component>> Columns(Netlist.Netlist netlist)
    {
        var depths = Depths(netlist);
        return netlist.Components
            .GroupBy(component => depths[component])
            .OrderBy(layer => layer.Key)
            .SelectMany(SplitByHeight);
    }

    private static IEnumerable<List<Component>> SplitByHeight(IEnumerable<Component> layer)
    {
        var column = new List<Component>();
        foreach (var component in layer)
        {
            if (column.Count > 0 && Height(column) + Height(component) > ColumnHeightLimit)
            {
                yield return column;
                column = [];
            }

            column.Add(component);
        }

        if (column.Count > 0) yield return column;
    }

    private static Dictionary<Component, int> Depths(Netlist.Netlist netlist)
    {
        var order = netlist.Components.Select((component, index) => (component, index))
            .ToDictionary(numbered => numbered.component, numbered => numbered.index);
        var forwardWires = netlist.InternalWires.Where(wire => !IsFeedback(wire)).ToList();
        var drivers = forwardWires.ToLookup(wire => wire.To.Owner, wire => wire.From.Owner);
        var consumers = forwardWires.ToLookup(wire => wire.From.Owner, wire => wire.To.Owner);
        var depths = new Dictionary<Component, int>();
        foreach (var component in netlist.Components) Depth(component);
        foreach (var source in netlist.Components.Where(component => !drivers[component].Any()))
            depths[source] = consumers[source].Select(Depth).DefaultIfEmpty(1).Min() - 1;
        return depths;

        bool IsFeedback((Pin From, Pin To) wire) => order[wire.From.Owner] >= order[wire.To.Owner];

        int Depth(Component component) =>
            depths.TryGetValue(component, out var known)
                ? known
                : depths[component] = drivers[component].Select(Depth).DefaultIfEmpty(-1).Max() + 1;
    }

    private static float Height(List<Component>[] band) => band.Max(Height);

    private static float Height(List<Component> column) => column.Sum(component => Height(component) + RowGap);

    private static float Height(Component component) =>
        NodePadding + PinHeight * Math.Max(component.Inputs.Count, component.Outputs.Count);
}
