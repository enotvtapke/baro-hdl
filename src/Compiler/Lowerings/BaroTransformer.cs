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

    protected TNode? VisitAndCastNullable<TNode>(TNode? node) where TNode : class, IBaroNode
        => node is null ? null : VisitAndCast(node);

    public override BaroModule VisitBaroModule(BaroModule node)
    {
        return node with
        {
            Imports = node.Imports.Select(VisitAndCast).ToList(),
            Definitions = node.Definitions.Select(VisitAndCast).ToList(),
            InputDeclarations = node.InputDeclarations.Select(VisitAndCast).ToList(),
            DefineVarStatements = node.DefineVarStatements.Select(VisitAndCast).ToList()
        };
    }

    public override BaroImport VisitBaroImport(BaroImport node)
    {
        return node;
    }

    public override BaroMacroDefinition VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Parameters = node.Parameters.Select(VisitAndCast).ToList(),
            Body = VisitAndCast(node.Body)
        };
    }

    public override BaroConstDefinition VisitBaroConstDefinition(BaroConstDefinition node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
    }

    public override BaroParameter VisitBaroParameter(BaroParameter node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            DefaultValue = VisitAndCastNullable(node.DefaultValue)
        };
    }

    public override BaroBlock VisitBaroBlock(BaroBlock node)
    {
        return node with
        {
            Statements = node.Statements.Select(VisitAndCast).ToList()
        };
    }

    public override BaroDefineVarStatement VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
    }

    public override BaroInputDeclaration VisitBaroInputDeclaration(BaroInputDeclaration node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name)
        };
    }

    public override BaroCall VisitBaroCall(BaroCall node)
    {
        return node with
        {
            Callee = VisitAndCast(node.Callee),
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Arguments = node.Arguments.Select(VisitAndCast).ToList()
        };
    }

    public override BaroCallArgument VisitBaroCallArgument(BaroCallArgument node)
    {
        return node with
        {
            Expression = VisitAndCast(node.Expression),
            Name = VisitAndCastNullable(node.Name)
        };
    }

    public override BaroStringLiteral VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return node;
    }

    public override BaroIntLiteral VisitBaroIntLiteral(BaroIntLiteral node)
    {
        return node;
    }

    public override BaroFloatLiteral VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        return node;
    }

    public override BaroNotConnectedLiteral VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        return node;
    }

    public override BaroPinAccess VisitBaroPinAccess(BaroPinAccess node)
    {
        return node with
        {
            Component = VisitAndCast(node.Component),
            PinName = VisitAndCast(node.PinName)
        };
    }

    public override BaroWireMerge VisitBaroWireMerge(BaroWireMerge node)
    {
        return node with
        {
            Wires = node.Wires.Select(VisitAndCast).ToList()
        };
    }

    public override BaroReference VisitBaroReference(BaroReference node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name)
        };
    }

    public override BaroBinaryOp VisitBaroBinaryOp(BaroBinaryOp node)
    {
        return node with
        {
            Left = VisitAndCast(node.Left),
            Right = VisitAndCast(node.Right)
        };
    }

    public override BaroUnaryOp VisitBaroUnaryOp(BaroUnaryOp node)
    {
        return node with
        {
            Operand = VisitAndCast(node.Operand)
        };
    }

    public override BaroIdentifier VisitBaroIdentifier(BaroIdentifier node)
    {
        return node;
    }
}