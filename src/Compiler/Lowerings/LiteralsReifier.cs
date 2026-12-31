using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings;

// TODO replace equals literals with one memory component
public class LiteralsReifier(BaroBuiltInDefinition memoryDef, SymbolFactory symbols) : BaroTransformer
{
    private readonly List<IBaroStatement> _memories = [];

    public override BaroBlock VisitBaroBlock(BaroBlock node)
    {
        var block = base.VisitBaroBlock(node);
        return block with { Statements = [.._memories, ..block.Statements] };
    }

    public override BaroNode VisitBaroCall(BaroCall node) =>
        node with { Arguments = node.Arguments.Select(VisitAndCast).ToList() };

    public override BaroNode VisitBaroIntLiteral(BaroIntLiteral node) => Memory(node);

    public override BaroNode VisitBaroFloatLiteral(BaroFloatLiteral node) => Memory(node);

    public override BaroNode VisitBaroStringLiteral(BaroStringLiteral node) => Memory(node);

    public override BaroNode VisitBaroBoolLiteral(BaroBoolLiteral node) =>
        Memory(ToStringLiteral(node));
    
    private BaroReference Memory(IBaroStaticLiteral value)
    {
        var at = value.SourceSection;
        var name = new BaroIdentifier($"literal{_memories.Count + 1}") { SourceSection = at };
        var memory = symbols.Bind(
            new BaroDefineVarStatement(name, BuiltInCall(memoryDef, at, [value], [])) { SourceSection = at }
        );
        _memories.Add(memory);
        return new BaroReference(memory.Name) { SourceSection = at, Symbol = memory.Symbol };
    }
    
    internal static BaroStringLiteral ToStringLiteral(BaroBoolLiteral node) => 
        new(node.Value ? "1" : "0") { SourceSection = node.SourceSection };

}