using Compiler.Ir;

namespace Compiler.Lowerings;

internal abstract class BaroVisitor<T>
{
    public T Visit(IBaroNode node)
    {
        return node switch
        {
            BaroModule module => VisitBaroModule(module),
            _ => throw new NotImplementedException($"IR visitor does not support node type: {node.GetType()}")
        };
    }
    
    public abstract T VisitBaroModule(BaroModule node);
    
    public abstract  T VisitBaroStringLiteral(BaroStringLiteral node);
}
