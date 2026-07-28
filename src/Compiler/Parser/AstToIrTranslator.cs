using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser.Generated;

namespace Compiler.Parser;

public class AstToIrTranslator(DiagnosticsContainer diagnosticsContainer, SourceFile sourceFile) : BaroBaseVisitor<BaroNode>
{
    private readonly SourceFile _sourceFile = sourceFile;
    private readonly DiagnosticsContainer _diagnosticsContainer = diagnosticsContainer;

    private enum Phase
    {
        Imports,
        Definitions,
        Inputs,
        MainBody
    }

    public override BaroModule VisitBaroModule(BaroParser.BaroModuleContext context)
    {
        var imports = new List<BaroImport>();
        var definitions = new List<IBaroDefinition>();
        var inputs = new List<BaroInputDeclaration>();
        var statements = new List<BaroDefineVarStatement>();

        var maxPhase = Phase.Imports;
        foreach (var topLevel in context.topLevel())
        {
            var node = Visit(topLevel);
            Phase phase;
            switch (node)
            {
                case BaroImport import:
                    phase = Phase.Imports;
                    imports.Add(import);
                    break;
                case IBaroDefinition definition:
                    phase = Phase.Definitions;
                    definitions.Add(definition);
                    break;
                case BaroInputDeclaration input:
                    phase = Phase.Inputs;
                    inputs.Add(input);
                    break;
                case BaroDefineVarStatement statement:
                    phase = Phase.MainBody;

                    statements.Add(statement);
                    break;
                default:
                    throw new InvalidOperationException($"Unexpected top-level node: {node?.GetType().Name}");
            }

            if (phase < maxPhase)
            {
                _diagnosticsContainer.Error(
                    node.SourceSection,
                    "Imports must come first, then declarations, then input parameters and then the main body."
                );
            }

            maxPhase = phase > maxPhase ? phase : maxPhase;
        }

        return new BaroModule(imports, definitions, inputs, statements) { SourceSection = Section(context) };
    }

    public override BaroNode VisitBaroImport(BaroParser.BaroImportContext context) =>
        new BaroImport(Path: Unescape(context.path.Text), Alias: context.alias?.Text)
            { SourceSection = Section(context) };

    public override BaroNode VisitConst(BaroParser.ConstContext context) =>
        new BaroConstDefinition(
            Visibility: context.PUB() is not null ? Visibility.Public : Visibility.Private,
            Name: Ident(context.IDENT()),
            Value: VisitExpr(context.expr())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitMacro(BaroParser.MacroContext context) =>
        new BaroMacroDefinition(
            Visibility: context.PUB() is not null ? Visibility.Public : Visibility.Private,
            Name: Ident(context.IDENT()),
            Parameters: context._settings.Select(VisitMacroParam).ToList(),
            Settings: context._params.Select(VisitMacroParam).ToList(),
            Body: VisitMacroBody(context.macroBody())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroParameter VisitMacroParam(BaroParser.MacroParamContext context) =>
        new(
            Name: Ident(context.IDENT()),
            DefaultValue: VisitExprOrNull(context.expr())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroBlock VisitMacroBody(BaroParser.MacroBodyContext context) =>
        new BaroBlock(context.defineVarStmt().Select(VisitDefineVarStmt).ToList())
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitInputDecl(BaroParser.InputDeclContext context) =>
        new BaroInputDeclaration(Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroDefineVarStatement VisitDefineVarStmt(BaroParser.DefineVarStmtContext context) =>
        new BaroDefineVarStatement(
            context.OUTPUT() is not null,
            Name: Ident(context.IDENT()),
            Value: VisitExpr(context.expr())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitStringLiteralExpr(BaroParser.StringLiteralExprContext context) =>
        new BaroStringLiteral(Unescape(context.STRING().GetText()))
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitIntLiteralExpr(BaroParser.IntLiteralExprContext context) =>
        new BaroIntLiteral(long.Parse(context.DECIMAL().GetText()))
        {
            SourceSection = Section(context)
        };

    public override BaroReference VisitReference(BaroParser.ReferenceContext context) =>
        new BaroReference(Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitReferenceExpr(BaroParser.ReferenceExprContext context) =>
        VisitReference(context.reference());

    public override BaroNode VisitCallExpr(BaroParser.CallExprContext context) =>
        VisitMacroCall(context.macroCall());

    public override BaroNode VisitParenExpr(BaroParser.ParenExprContext context) =>
        Visit(context.expr());

    public override BaroNode VisitDotExpr(BaroParser.DotExprContext context) =>
        new BaroPinAccess(VisitExpr(context.expr()), Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroNode VisitMulDivModExpr(BaroParser.MulDivModExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroNode VisitAddSubExpr(BaroParser.AddSubExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroNode VisitCompExpr(BaroParser.CompExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroNode VisitAndExpr(BaroParser.AndExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroNode VisitXorExpr(BaroParser.XorExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroNode VisitOrExpr(BaroParser.OrExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroCall VisitMacroCall(BaroParser.MacroCallContext context) =>
        new BaroCall(
            Callee: VisitReference(context.reference()),
            Settings: context._settings.Select(VisitMacroCallArg).ToList(),
            Arguments: context._args.Select(VisitMacroCallArg).ToList()
        )
        {
            SourceSection = Section(context)
        };

    public override BaroCallArgument VisitMacroCallArg(BaroParser.MacroCallArgContext context)
    {
        return new BaroCallArgument(
            VisitExpr(context.expr()),
            context.IDENT() is null ? null : Ident(context.IDENT())
        )
        {
            SourceSection = Section(context)
        };
    }

    private IBaroExpression VisitExpr(BaroParser.ExprContext context) =>
        (IBaroExpression)Visit(context);

    private IBaroExpression? VisitExprOrNull(BaroParser.ExprContext? context) =>
        context is null ? null : VisitExpr(context);

    private BaroBinaryOp BinOp(IToken op, BaroParser.ExprContext left, BaroParser.ExprContext right,
        ParserRuleContext context) =>
        new BaroBinaryOp(ToBinaryOp(op.Text), VisitExpr(left), VisitExpr(right))
        {
            SourceSection = Section(context)
        };

    private SourceSection Section(ParserRuleContext context) =>
        Section(context.Start, context.Stop ?? context.Start);

    private SourceSection Section(ITerminalNode node) =>
        Section(node.Symbol, node.Symbol);

    private SourceSection Section(IToken start, IToken stop) =>
        new SourceSection(
            StartLine: start.Line,
            StartCol: start.Column,
            StartOffset: start.StartIndex,
            EndOffset: stop.StopIndex,
            SourceFile: _sourceFile
        );

    private BaroIdentifier Ident(ITerminalNode node) =>
        new(node.GetText()) { SourceSection = Section(node) };

    private static string Unescape(string s)
    {
        return s[1..^1];
    }

    private static BinaryOp ToBinaryOp(string op)
    {
        return op switch
        {
            "*" => BinaryOp.Mul,
            "/" => BinaryOp.Div,
            "%" => BinaryOp.Mod,
            "+" => BinaryOp.Add,
            "-" => BinaryOp.Sub,
            "==" => BinaryOp.Equal,
            "!=" => BinaryOp.NotEqual,
            "<" => BinaryOp.Less,
            "<=" => BinaryOp.LessEqual,
            ">" => BinaryOp.Greater,
            ">=" => BinaryOp.GreaterEqual,
            "&&" => BinaryOp.And,
            "^^" => BinaryOp.Xor,
            "||" => BinaryOp.Or,
            _ => throw new InvalidOperationException($"Binary operation '{op}' is unknown")
        };
    }
}