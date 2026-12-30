using System.Globalization;
using System.Text;
using Compiler.Ir;
using Compiler.Support;

namespace Compiler.Lowerings;

public sealed class BaroPrinter(bool showSymbolIds = false, bool extractMain = true) : BaroVisitor<string>
{
    private const string Indentation = "    ";

    private enum Precedence
    {
        Lambda,
        Or,
        Xor,
        And,
        Comparison,
        AddSub,
        MulDivMod,
        Unary,
        Primary
    }

    public static string Print(IBaroNode node, bool showSymbolIds = false, bool extractMain = true) => new BaroPrinter(showSymbolIds, extractMain).Visit(node);

    public override string VisitBaroModule(BaroModule node)
    {
        IEnumerable<string> sections;
        if (extractMain)
        {
            sections = new List<string>
            {
                JoinLines(node.Imports),
                JoinDefinitions(node.GlobalDefinitions),
                string.Join("\n", node.Main.Parameters.Select(p => $"input {Named(p.Name, p.Symbol)}")),
                JoinLines(node.Main.Body.Statements.Append<IBaroNode>(node.Main.Body.Expression))
            }.Where(section => section.Length > 0);
        }
        else
        {
            sections = new List<string>
            {
                JoinLines(node.Imports),
                JoinDefinitions([.. node.GlobalDefinitions, node.Main]),
            }.Where(section => section.Length > 0);
        }

        var sectionsList = sections.ToList();
        return sectionsList.Count > 0 ? string.Join("\n\n", sectionsList) + "\n" : "";
    }

    public override string VisitBaroImport(BaroImport node) =>
        node.Alias is null
            ? $"import {Quote(node.Path)}"
            : $"import {Quote(node.Path)} as {Visit(node.Alias)}";

    public override string VisitBaroMacroDefinition(BaroMacroDefinition node) =>
        $"{VisibilityPrefix(node.Visibility)}macro {Named(node.Name, node.Symbol)}{Signature(node)} {Visit(node.Body)}";

    public override string VisitBaroLambdaLiteral(BaroLambdaLiteral node) =>
        node.Macro.Body is { Statements.Count: 0, Expression: var result }
            ? $"{Signature(node.Macro)} = {Visit(result)}"
            : $"{Signature(node.Macro)} {Visit(node.Macro.Body)}";

    private string Signature(BaroMacroDefinition macro)
    {
        var settings = macro.Settings.Count > 0 ? $"[{JoinInline(macro.Settings)}]" : "";
        return $"{settings}({JoinInline(macro.Parameters)})";
    }

    public override string VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        var builder = new StringBuilder();
        builder.Append("builtin macro ");
        builder.Append(Named(node.Name, node.Symbol));

        if (node.Settings.Count > 0)
        {
            builder.Append('[').Append(JoinInline(node.Settings)).Append(']');
        }

        builder.Append('(').Append(JoinInline(node.Parameters)).Append(") -> ");
        builder.Append(node.Outputs.Count > 0 ? $"{{ {JoinInline(node.Outputs)} }}" : "{}");

        return builder.ToString();
    }

    public override string VisitBaroConstDefinition(BaroConstDefinition node) =>
        $"{VisibilityPrefix(node.Visibility)}const {Named(node.Name, node.Symbol)} = {Visit(node.Value)}";

    public override string VisitBaroParameter(BaroParameter node) =>
        node.DefaultValue is null
            ? Named(node.Name, node.Symbol)
            : $"{Named(node.Name, node.Symbol)} = {Visit(node.DefaultValue)}";

    public override string VisitBaroBlock(BaroBlock node) =>
        $"{{\n{Indent(JoinLines(node.Statements.Append<IBaroNode>(node.Expression)))}\n}}";

    public override string VisitBaroDefineVarStatement(BaroDefineVarStatement node) =>
        $"{Named(node.Name, node.Symbol)} = {Visit(node.Value)}";

    public override string VisitBaroExprStatement(BaroExprStatement node) => Visit(node.Expr);

    public override string VisitBaroCall(BaroCall node)
    {
        var settings = node.Settings.Count > 0 ? $"[{JoinInline(node.Settings)}]" : "";
        return $"{VisitOperand(node.Callee, Precedence.Primary)}{settings}({JoinInline(node.Arguments)})";
    }

    public override string VisitBaroCallArgument(BaroCallArgument node) =>
        node.Name is null
            ? Visit(node.Expression)
            : $"{Visit(node.Name)} = {Visit(node.Expression)}";

    public override string VisitBaroStringLiteral(BaroStringLiteral node) => Quote(node.Value);

    public override string VisitBaroIntLiteral(BaroIntLiteral node) =>
        node.Value.ToString(CultureInfo.InvariantCulture);

    public override string VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        var text = node.Value.ToString("R", CultureInfo.InvariantCulture);
        // Keep floats visually distinct from integers: 1 -> 1.0, but leave 1E+30 and NaN alone.
        return text.AsSpan().IndexOfAny('.', 'E', 'N') >= 0 ? text : text + ".0";
    }

    public override string VisitBaroBoolLiteral(BaroBoolLiteral node) => node.Value ? "true" : "false";

    // TODO Add line breaks to too big struct literals
    public override string VisitBaroStructLiteral(BaroStructLiteral node) =>
        node.Fields.Count == 0
            ? "{}"
            : $"{{ {string.Join(", ", node.Fields.Select(f => $"{Visit(f.Name)}: {Visit(f.Value)}"))} }}";

    public override string VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node) => "_";

    public override string VisitBaroErrorExpression(BaroErrorExpression node) => 
        $"error<At {node.Cause.Span}: {node.Cause.Message}>";

    public override string VisitBaroMemberAccess(BaroMemberAccess node) =>
        $"{VisitOperand(node.Target, Precedence.Primary)}.{Visit(node.MemberName)}";

    public override string VisitBaroWireMerge(BaroWireMerge node) =>
        $"Merge({string.Join(", ", node.Wires.Select(Visit))})";

    public override string VisitBaroReference(BaroReference node) => Named(node.Name, node.Symbol);

    public override string VisitBaroBinaryOp(BaroBinaryOp node)
    {
        var precedence = PrecedenceOf(node.Op);
        // Every binary operator is left-associative, so the right operand needs one more level.
        var left = VisitOperand(node.Left, precedence);
        var right = VisitOperand(node.Right, precedence + 1);

        return $"{left} {Text(node.Op)} {right}";
    }

    public override string VisitBaroUnaryOp(BaroUnaryOp node) =>
        $"{Text(node.Op)}{VisitOperand(node.Operand, Precedence.Unary)}";

    public override string VisitBaroIdentifier(BaroIdentifier node) => node.Name;

    private string VisitOperand(IBaroExpression operand, Precedence minPrecedence)
    {
        var text = Visit(operand);
        return PrecedenceOf(operand) < minPrecedence ? $"({text})" : text;
    }
    
    private readonly Dictionary<Symbol, int> _displayIds = [];

    private string Named(BaroIdentifier name, Symbol? symbol)
    {
        if (!showSymbolIds || symbol is null) return Visit(name);
        return symbol switch
        {
            UnresolvedSymbol => $"{Visit(name)}#?",
            BuiltInSymbol => $"{Visit(name)}#builtin",
            _ => $"{Visit(name)}#{DisplayId(symbol)}"
        };
    }

    private int DisplayId(Symbol symbol)
    {
        if (_displayIds.TryGetValue(symbol, out var id)) return id;
        id = _displayIds.Count;
        _displayIds[symbol] = id;
        return id;
    }

    private string JoinLines<TNode>(IEnumerable<TNode> nodes) where TNode : IBaroNode =>
        string.Join("\n", nodes.Select(node => Visit(node)));

    private string JoinInline<TNode>(IEnumerable<TNode> nodes) where TNode : IBaroNode =>
        string.Join(", ", nodes.Select(node => Visit(node)));

    private string JoinDefinitions(List<IBaroDefinition> definitions)
    {
        var builder = new StringBuilder();
        for (var i = 0; i < definitions.Count; i++)
        {
            if (i > 0)
            {
                // Single-line definitions stay packed together, everything multi-line gets breathing room.
                var packed = IsSingleLine(definitions[i]) && IsSingleLine(definitions[i - 1]);
                builder.Append(packed ? "\n" : "\n\n");
            }

            builder.Append(Visit(definitions[i]));
        }

        return builder.ToString();
    }

    private static bool IsSingleLine(IBaroDefinition definition) =>
        definition is BaroConstDefinition or BaroBuiltInDefinition;

    private static string Indent(string text) =>
        string.Join("\n", text.Split('\n').Select(line => line.Length == 0 ? line : Indentation + line));

    private static string VisibilityPrefix(Visibility visibility) =>
        visibility == Visibility.Public ? "pub " : "";

    private static string Quote(string value) => $"\"{StringEscapes.Escape(value)}\"";

    private static Precedence PrecedenceOf(IBaroExpression expression) =>
        expression switch
        {
            BaroBinaryOp binaryOp => PrecedenceOf(binaryOp.Op),
            BaroUnaryOp => Precedence.Unary,
            BaroLambdaLiteral => Precedence.Lambda,
            _ => Precedence.Primary
        };

    private static Precedence PrecedenceOf(BinaryOp op) =>
        op switch
        {
            BinaryOp.Or => Precedence.Or,
            BinaryOp.Xor => Precedence.Xor,
            BinaryOp.And => Precedence.And,
            BinaryOp.Greater or BinaryOp.GreaterEqual or BinaryOp.Less or BinaryOp.LessEqual
                or BinaryOp.Equal or BinaryOp.NotEqual => Precedence.Comparison,
            BinaryOp.Add or BinaryOp.Sub => Precedence.AddSub,
            BinaryOp.Mul or BinaryOp.Div or BinaryOp.Mod => Precedence.MulDivMod,
            _ => throw new InvalidOperationException($"Binary operation '{op}' has no known precedence")
        };

    private static string Text(BinaryOp op) =>
        op switch
        {
            BinaryOp.Add => "+",
            BinaryOp.Sub => "-",
            BinaryOp.Mul => "*",
            BinaryOp.Div => "/",
            BinaryOp.Mod => "%",
            BinaryOp.And => "&&",
            BinaryOp.Or => "||",
            BinaryOp.Xor => "^^",
            BinaryOp.Greater => ">",
            BinaryOp.GreaterEqual => ">=",
            BinaryOp.Less => "<",
            BinaryOp.LessEqual => "<=",
            BinaryOp.Equal => "==",
            BinaryOp.NotEqual => "!=",
            _ => throw new InvalidOperationException($"Binary operation '{op}' is unknown")
        };

    private static string Text(UnaryOp op) =>
        op switch
        {
            UnaryOp.Not => "!",
            UnaryOp.Minus => "-",
            UnaryOp.Plus => "+",
            _ => throw new InvalidOperationException($"Unary operation '{op}' is unknown")
        };
}
