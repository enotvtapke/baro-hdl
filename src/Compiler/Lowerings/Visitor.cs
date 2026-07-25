using Compiler.Ir;

namespace Compiler.Lowerings;

internal abstract class BaroVisitor<T>
{
    public T Visit(BaroNode node)
    {
        return node switch
        {
            BaroModule module => VisitBaroModule(module),
            _ => throw new NotImplementedException($"Visitor does not support node type: {node.GetType()}")
        };
    }
    
    public abstract T VisitBaroModule(BaroModule module);
    
    public abstract  T VisitBaroStringLiteral(BaroStringLiteral literal);
}

abstract class BaroTransformer : BaroVisitor<BaroNode>
{
    protected TNode VisitAndCast<TNode>(TNode node) where TNode : BaroNode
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
    
    public override BaroNode VisitBaroModule(BaroModule module)
    {
        throw new NotImplementedException();
    }
    
    public override BaroNode VisitBaroStringLiteral(BaroStringLiteral literal)
    {
        return literal;
    }
}