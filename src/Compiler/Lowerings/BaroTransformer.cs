using Compiler.Ir;

namespace Compiler.Lowerings;

// Visits of expression nodes return BaroNode rather than their own type, because a pass may
// legitimately replace one kind of expression with another: name resolution turns a member
// access into a reference, const folding will turn a binary op into a literal. Statements and
// declarations keep their narrow return type - nothing rewrites those across kinds.
public abstract class BaroTransformer : BaroVisitor<BaroNode>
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
            GlobalDefinitions = node.GlobalDefinitions.Select(VisitAndCast).ToList(),
            Main = VisitAndCast(node.Main)
        };
    }

    public override BaroImport VisitBaroImport(BaroImport node)
    {
        return node;
    }

    public override BaroMacroDefinition VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        var result = node with
        {
            Name = VisitAndCast(node.Name),
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Parameters = node.Parameters.Select(VisitAndCast).ToList(),
            Body = VisitAndCast(node.Body)
        };
        result.Symbol?.Update(result);
        return result;
    }

    public override BaroNode VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        Visit(node.Name);
        var result = node with
        {
            Settings = node.Settings.Select(VisitAndCast).ToList(),
            Parameters = node.Parameters.Select(VisitAndCast).ToList(),
            Outputs = node.Outputs.Select(VisitAndCast).ToList(),
        };
        result.Symbol?.Update(result);
        return result;
    }

    public override BaroConstDefinition VisitBaroConstDefinition(BaroConstDefinition node)
    {
        var result = node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
        result.Symbol?.Update(result);
        return result;
    }

    public override BaroParameter VisitBaroParameter(BaroParameter node)
    {
        var result = node with
        {
            Name = VisitAndCast(node.Name),
            DefaultValue = VisitAndCastNullable(node.DefaultValue)
        };
        result.Symbol?.Update(result);
        return result;
    }

    public override BaroBlock VisitBaroBlock(BaroBlock node)
    {
        return node with
        {
            Statements = node.Statements.Select(VisitAndCast).ToList(),
            Expression = VisitAndCast(node.Expression)
        };
    }

    public override BaroDefineVarStatement VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        var result = node with
        {
            Name = VisitAndCast(node.Name),
            Value = VisitAndCast(node.Value)
        };
        result.Symbol?.Update(result);
        return result;
    }

    public override BaroNode VisitBaroExprStatement(BaroExprStatement node)
    {
        return node with
        {
            Expr = VisitAndCast(node.Expr)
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

    public override BaroCallArgument VisitBaroCallArgument(BaroCallArgument node)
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

    public override BaroNode VisitBaroBoolLiteral(BaroBoolLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroStructLiteral(BaroStructLiteral node)
    {
        return node with
        {
            Fields = node.Fields
                .Select(field => new BaroStructLiteral.BaroStructLiteralField(
                        Name: VisitAndCast(field.Name),
                        Value: VisitAndCast(field.Value)
                    )
                )
                .ToList()
        };
    }

    public override BaroNode VisitBaroLambdaLiteral(BaroLambdaLiteral node) =>
        node with { Macro = VisitBaroMacroDefinition(node.Macro) };

    public override BaroNode VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        return node;
    }

    public override BaroNode VisitBaroErrorExpression(BaroErrorExpression node)
    {
        return node;
    }

    public override BaroNode VisitBaroMemberAccess(BaroMemberAccess node)
    {
        return node with
        {
            Target = VisitAndCast(node.Target),
            MemberName = VisitAndCast(node.MemberName)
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

    public override BaroIdentifier VisitBaroIdentifier(BaroIdentifier node)
    {
        return node;
    }
}