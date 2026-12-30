using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings;

public sealed class AliasMerger(DiagnosticsContainer diagnostics) : BaroTransformer
{
    private readonly Dictionary<long, BaroDefineVarStatement> _aliases = [];
    private readonly Dictionary<long, BaroNode> _drivers = [];
    private readonly HashSet<long> _merging = [];

    public override BaroBlock VisitBaroBlock(BaroBlock node)
    {
        var aliases = node.Statements.Where(IsAlias).Cast<BaroDefineVarStatement>().ToList();
        foreach (var alias in aliases) _aliases[alias.Symbol!.Id] = alias;
        foreach (var alias in aliases) Driver(alias);
        return base.VisitBaroBlock(node with { Statements = node.Statements.Where(s => !IsAlias(s)).ToList() });
    }

    public override BaroNode VisitBaroReference(BaroReference node) =>
        node.Symbol is { } symbol && _aliases.TryGetValue(symbol.Id, out var alias)
            ? Driver(alias) with { SourceSection = node.SourceSection }
            : node;

    private static bool IsAlias(IBaroStatement statement) =>
        statement is BaroDefineVarStatement
        {
            Value: BaroReference or BaroMemberAccess or BaroWireMerge or IBaroStaticLiteral
        };

    private BaroNode Driver(BaroDefineVarStatement alias)
    {
        var id = alias.Symbol!.Id;
        if (_drivers.TryGetValue(id, out var merged)) return merged;
        if (!_merging.Add(id))
            return new BaroErrorExpression(
                diagnostics.Error(alias.Value, "Signal depends only on itself, so nothing drives it")
            ) { SourceSection = alias.Value.SourceSection };
        var driver = Visit(alias.Value);
        _merging.Remove(id);
        return _drivers[id] = driver;
    }
}
