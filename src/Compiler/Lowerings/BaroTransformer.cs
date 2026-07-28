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

    public override BaroNode VisitBaroImport(BaroImport node)
    {
        return node;
    }

    public override BaroNode VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Parameters = node.Parameters.Select(VisitAndCast).ToList(),
            Body = VisitAndCast(node.Body)
        };
    }

    public override BaroNode VisitBaroConstDefinition(BaroConstDefinition node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
    }

    public override BaroNode VisitBaroParameter(BaroParameter node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            DefaultValue = VisitAndCastNullable(node.DefaultValue)
        };
    }

    public override BaroNode VisitBaroBlock(BaroBlock node)
    {
        return node with
        {
            Statements = node.Statements.Select(VisitAndCast).ToList()
        };
    }

    public override BaroNode VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
    }

    public override BaroNode VisitBaroInputDeclaration(BaroInputDeclaration node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name)
        };
    }

    public override BaroNode VisitBaroCall(BaroCall node)
    {
        return node with
        {
            Callee = VisitAndCast(node.Callee),
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Arguments = node.Arguments.Select(VisitAndCast).ToList()
        };
    }

    public override BaroNode VisitBaroCallArgument(BaroCallArgument node)
    {
        return node with
        {
            Expression = VisitAndCast(node.Expression),
            Name = VisitAndCastNullable(node.Name)
        };
    }

    public override BaroNode VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroIntLiteral(BaroIntLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroPinAccess(BaroPinAccess node)
    {
        return node with
        {
            Component = VisitAndCast(node.Component),
            PinName = VisitAndCast(node.PinName)
        };
    }

    public override BaroNode VisitBaroWireMerge(BaroWireMerge node)
    {
        return node with
        {
            Wires = node.Wires.Select(VisitAndCast).ToList()
        };
    }

    public override BaroNode VisitBaroReference(BaroReference node)
    {
        return node with
        {
            Name = VisitAndCast(node.Name)
        };
    }

    public override BaroNode VisitBaroBinaryOp(BaroBinaryOp node)
    {
        return node with
        {
            Left = VisitAndCast(node.Left),
            Right = VisitAndCast(node.Right)
        };
    }

    public override BaroNode VisitBaroUnaryOp(BaroUnaryOp node)
    {
        return node with
        {
            Operand = VisitAndCast(node.Operand)
        };
    }

    public override BaroNode VisitBaroIdentifier(BaroIdentifier node)
    {
        return node;
    }
}