using Compiler.Ir;

namespace Compiler.Lowerings;

abstract class BaroTransformer : BaroVisitor<BaroNode>
{
    protected TNode VisitAndCast<TNode>(TNode node) where TNode : IBaroNode
    {
        var result = Visit(node);
        if (result is TNode castedResult) 
        {
            return castedResult;
        }
        throw new InvalidOperationException(
            $"Compiler Error: A rewrite pass attempted to replace a {node.GetType().Name} " +
            $"with a {result.GetType().Name}, but a {typeof(TNode).Name} was required here."
        );
    }
    
    public override BaroNode VisitBaroModule(BaroModule node)
    {
        return node with
        {
            Imports = node.Imports.Select(VisitAndCast).ToList(),
            Definitions = node.Definitions.Select(VisitAndCast).ToList(),
            InputDeclarations = node.InputDeclarations.Select(VisitAndCast).ToList(),
            DefineVarStatements = node.DefineVarStatements.Select(VisitAndCast).ToList()
        };
    }
    
    public override BaroNode VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return node;
    }
}