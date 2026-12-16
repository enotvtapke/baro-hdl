using Compiler.Ir;

namespace Compiler.Lowerings;

public abstract class BaroVisitor<T>
{
    public T Visit(IBaroNode node) =>
        node switch
        {
            BaroModule n => VisitBaroModule(n),
            BaroImport n => VisitBaroImport(n),
            BaroMacroDefinition n => VisitBaroMacroDefinition(n),
            BaroBuiltInDefinition n => VisitBaroBuiltInDefinition(n),
            BaroConstDefinition n => VisitBaroConstDefinition(n),
            BaroParameter n => VisitBaroParameter(n),
            BaroBlock n => VisitBaroBlock(n),
            BaroDefineVarStatement n => VisitBaroDefineVarStatement(n),
            BaroExprStatement n => VisitBaroExprStatement(n),
            BaroCall n => VisitBaroCall(n),
            BaroCallArgument n => VisitBaroCallArgument(n),
            BaroStringLiteral n => VisitBaroStringLiteral(n),
            BaroIntLiteral n => VisitBaroIntLiteral(n),
            BaroFloatLiteral n => VisitBaroFloatLiteral(n),
            BaroBoolLiteral n => VisitBaroBoolLiteral(n),
            BaroStructLiteral n => VisitBaroStructLiteral(n),
            BaroLambdaLiteral n => VisitBaroLambdaLiteral(n),
            BaroNotConnectedLiteral n => VisitBaroNotConnectedLiteral(n),
            BaroErrorExpression n => VisitBaroErrorExpression(n),
            BaroMemberAccess n => VisitBaroMemberAccess(n),
            BaroWireMerge n => VisitBaroWireMerge(n),
            BaroReference n => VisitBaroReference(n),
            BaroBinaryOp n => VisitBaroBinaryOp(n),
            BaroUnaryOp n => VisitBaroUnaryOp(n),
            BaroIdentifier n => VisitBaroIdentifier(n),
            _ => throw new NotImplementedException($"IR visitor does not support node type: {node.GetType()}")
        };

    public abstract T VisitBaroModule(BaroModule node);

    public abstract T VisitBaroImport(BaroImport node);

    public abstract T VisitBaroMacroDefinition(BaroMacroDefinition node);
    
    public abstract T VisitBaroBuiltInDefinition(BaroBuiltInDefinition node);

    public abstract T VisitBaroConstDefinition(BaroConstDefinition node);

    public abstract T VisitBaroParameter(BaroParameter node);

    public abstract T VisitBaroBlock(BaroBlock node);

    public abstract T VisitBaroDefineVarStatement(BaroDefineVarStatement node);
    
    public abstract T VisitBaroExprStatement(BaroExprStatement node);
    
    public abstract T VisitBaroCall(BaroCall node);

    public abstract T VisitBaroCallArgument(BaroCallArgument node);

    public abstract T VisitBaroStringLiteral(BaroStringLiteral node);

    public abstract T VisitBaroIntLiteral(BaroIntLiteral node);

    public abstract T VisitBaroFloatLiteral(BaroFloatLiteral node);

    public abstract T VisitBaroBoolLiteral(BaroBoolLiteral node);

    public abstract T VisitBaroStructLiteral(BaroStructLiteral node);
    
    public abstract T VisitBaroLambdaLiteral(BaroLambdaLiteral node);

    public abstract T VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node);
    
    public abstract T VisitBaroErrorExpression(BaroErrorExpression node);

    public abstract T VisitBaroMemberAccess(BaroMemberAccess node);

    public abstract T VisitBaroWireMerge(BaroWireMerge node);

    public abstract T VisitBaroReference(BaroReference node);

    public abstract T VisitBaroBinaryOp(BaroBinaryOp node);

    public abstract T VisitBaroUnaryOp(BaroUnaryOp node);

    public abstract T VisitBaroIdentifier(BaroIdentifier node);
}