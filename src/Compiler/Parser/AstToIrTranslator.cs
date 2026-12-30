using System.Text;
using Antlr4.Runtime;
using Antlr4.Runtime.Tree;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Parser.Generated;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Ir.BaroStructLiteral;

namespace Compiler.Parser;

public class AstToIrTranslator(DiagnosticsContainer diagnosticsContainer, SourceModule sourceModule)
    : BaroBaseVisitor<IBaroNode>
{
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
        var inputs = new List<BaroParameter>();
        var statements = new List<IBaroStatement>();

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
                case BaroParameter input:
                    phase = Phase.Inputs;
                    inputs.Add(input);
                    break;
                case IBaroStatement statement:
                    phase = Phase.MainBody;

                    statements.Add(statement);
                    break;
                default:
                    throw new InvalidOperationException($"Unexpected top-level node: {node?.GetType().Name}");
            }

            if (phase < maxPhase)
            {
                diagnosticsContainer.Error(
                    node,
                    "Imports must come first, then declarations, then input parameters and then the main body."
                );
            }

            maxPhase = phase > maxPhase ? phase : maxPhase;
        }
        var body = BuildBlock(statements, context.Eof().Symbol);
        var first = inputs.FirstOrDefault() as IBaroNode ?? body;
        var mainFunction = new BaroMacroDefinition(Visibility.Public, Constants.MainIdentifier, [], inputs, body)
            { SourceSection = Span(first.SourceSection, body.SourceSection) };

        return new BaroModule(imports, definitions, mainFunction) { SourceSection = Section(context) };
    }

    public override BaroImport VisitBaroImport(BaroParser.BaroImportContext context) =>
        new(Path: Unescape(context.path), Alias: context.alias is not null ? Ident(context.IDENT()) : null)
            { SourceSection = Section(context) };

    public override BaroConstDefinition VisitConst(BaroParser.ConstContext context) =>
        new(
            Visibility: context.PUB() is not null ? Visibility.Public : Visibility.Private,
            Name: Ident(context.IDENT()),
            Value: VisitExpr(context.expr())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroMacroDefinition VisitMacro(BaroParser.MacroContext context) =>
        new(
            Visibility: context.PUB() is not null ? Visibility.Public : Visibility.Private,
            Name: Ident(context.IDENT()),
            Settings: context.macroSettings()?._settings?.Select(VisitMacroParam).ToList() ?? [],
            Parameters: context.macroArgs()._params.Select(VisitMacroParam).ToList(),
            Body: (BaroBlock) Visit(context.macroBody())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroLambdaLiteral VisitLambdaLiteralExpr(BaroParser.LambdaLiteralExprContext context) =>
        new(
            new BaroMacroDefinition(
                Visibility: Visibility.Public,
                Name: Constants.LambdaIdentifier,
                Settings: context.lambdaLiteral().macroSettings()?._settings?.Select(VisitMacroParam).ToList() ?? [],
                Parameters: context.lambdaLiteral().macroArgs()._params.Select(VisitMacroParam).ToList(),
                Body: (BaroBlock)Visit(context.lambdaLiteral().macroBody())
            )
            {
                SourceSection = Section(context)
            }
        ) { SourceSection = Section(context) };

    public override BaroBlock VisitMacroBlockBody(BaroParser.MacroBlockBodyContext context) => 
        VisitBlock(context.block());

    public override BaroBlock VisitMacroExprBody(BaroParser.MacroExprBodyContext context) =>
        new([], VisitExpr(context.expr()))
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

    public override BaroBlock VisitBlock(BaroParser.BlockContext context) =>
        BuildBlock(context.blockElem().Select(Visit).Cast<IBaroStatement>().ToList(), context.Stop) with 
            { SourceSection = Section(context) };

    public override IBaroNode VisitConstBlockElem(BaroParser.ConstBlockElemContext context)
    {
        return VisitConst(context.@const());
    }

    public override IBaroNode VisitMacroBlockElem(BaroParser.MacroBlockElemContext context)
    {
        return VisitMacro(context.macro());
    }

    public override IBaroNode VisitStmtBlockElem(BaroParser.StmtBlockElemContext context)
    {
        return VisitStmt(context.stmt());
    }

    public override BaroParameter VisitInputDecl(BaroParser.InputDeclContext context) =>
        new(Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroDefineVarStatement VisitDefineVarStmt(BaroParser.DefineVarStmtContext context) =>
        new(
            Name: Ident(context.IDENT()),
            Value: VisitExpr(context.expr())
        )
        {
            SourceSection = Section(context)
        };

    public override BaroExprStatement VisitExprStmt(BaroParser.ExprStmtContext context) => 
        new(VisitExpr(context.expr())) { SourceSection = Section(context)};

    public override BaroStringLiteral VisitStringLiteralExpr(BaroParser.StringLiteralExprContext context) =>
        new(context.value.Type == BaroLexer.RAW_STRING ? Unquote(context.value.Text) : Unescape(context.value))
        {
            SourceSection = Section(context)
        };

    public override BaroIntLiteral VisitIntLiteralExpr(BaroParser.IntLiteralExprContext context)
    {
        var value = long.Parse(context.DECIMAL().GetText());
        return new BaroIntLiteral(context.neg is null ? value : -value)
        {
            SourceSection = Section(context)
        };
    }

    public override BaroFloatLiteral VisitFloatLiteralExpr(BaroParser.FloatLiteralExprContext context)
    {
        var value = double.Parse(context.FLOAT().GetText());
        return new BaroFloatLiteral(context.neg is null ? value : -value)
        {
            SourceSection = Section(context)
        };
    }

    public override BaroBoolLiteral VisitBoolLiteralExpr(BaroParser.BoolLiteralExprContext context) =>
        new(context.value.Type == BaroParser.TRUE)
        {
            SourceSection = Section(context)
        };

    public override BaroBlock VisitBlockExpr(BaroParser.BlockExprContext context) =>
        VisitBlock(context.block());

    public override BaroStructLiteral VisitStructLiteralExpr(BaroParser.StructLiteralExprContext context) =>
        VisitStructLiteral(context.structLiteral());

    public override BaroStructLiteral VisitStructLiteral(BaroParser.StructLiteralContext context)
    {
        return new BaroStructLiteral(context.structLiteralField().Select(ToStructLiteralField).ToList())
        {
            SourceSection = Section(context)
        };

        BaroStructLiteralField ToStructLiteralField(BaroParser.StructLiteralFieldContext fieldContext)
        {
            if (fieldContext.expr() is null)
            {
                return new BaroStructLiteralField(
                    Name: Ident(fieldContext.IDENT()),
                    Value: new BaroReference(Ident(fieldContext.IDENT()))
                    {
                        SourceSection = Section(fieldContext.IDENT())
                    }
                );
            }

            return new BaroStructLiteralField(Name: Ident(fieldContext.IDENT()), Value: VisitExpr(fieldContext.expr()));
        }
    }

    public override BaroNotConnectedLiteral VisitNotConnectedExpr(BaroParser.NotConnectedExprContext context) => 
        new() { SourceSection = Section(context) };

    public override BaroReference VisitReferenceExpr(BaroParser.ReferenceExprContext context) =>
        new(Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroCall VisitCallExpr(BaroParser.CallExprContext context)
    {
        var callArgs = context.macroCallArgs();

        return new BaroCall(
            Callee: VisitExpr(context.expr()),
            Settings: callArgs._settings.Select(VisitMacroCallArg).ToList(),
            Arguments: callArgs._args.Select(VisitMacroCallArg).ToList()
        )
        {
            SourceSection = Section(context)
        };
    }

    public override IBaroExpression VisitParenExpr(BaroParser.ParenExprContext context) =>
        VisitExpr(context.expr());

    public override BaroMemberAccess VisitDotExpr(BaroParser.DotExprContext context) =>
        new(VisitExpr(context.expr()), Ident(context.IDENT()))
        {
            SourceSection = Section(context)
        };

    public override BaroBinaryOp VisitMulDivModExpr(BaroParser.MulDivModExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroBinaryOp VisitAddSubExpr(BaroParser.AddSubExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroBinaryOp VisitCompExpr(BaroParser.CompExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroBinaryOp VisitAndExpr(BaroParser.AndExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroBinaryOp VisitXorExpr(BaroParser.XorExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override BaroBinaryOp VisitOrExpr(BaroParser.OrExprContext context) =>
        BinOp(context.op, context.l, context.r, context);

    public override IBaroNode VisitUnaryExpr(BaroParser.UnaryExprContext context) =>
        new BaroUnaryOp(ToUnaryOp(context.op.Text), VisitExpr(context.expr()))
        {
            SourceSection = Section(context)
        };

    public override BaroCallArgument VisitMacroCallArg(BaroParser.MacroCallArgContext context) =>
        new(
            VisitExpr(context.expr()),
            context.IDENT() is null ? null : Ident(context.IDENT())
        )
        {
            SourceSection = Section(context)
        };

    private IBaroStatement VisitStmt(BaroParser.StmtContext context) => (IBaroStatement)Visit(context);

    private IBaroExpression VisitExpr(BaroParser.ExprContext context) => (IBaroExpression)Visit(context);

    private IBaroExpression? VisitExprOrNull(BaroParser.ExprContext? context) =>
        context is null ? null : VisitExpr(context);

    private BaroBinaryOp BinOp(
        IToken op, BaroParser.ExprContext left, BaroParser.ExprContext right, ParserRuleContext context
    ) =>
        new(ToBinaryOp(op.Text), VisitExpr(left), VisitExpr(right))
        {
            SourceSection = Section(context)
        };
    
    private BaroBlock BuildBlock(List<IBaroStatement> statements, IToken closing)
    {
        var (body, result) = statements is [.., BaroExprStatement tail]
            ? (statements[..^1], tail.Expr)
            : (statements, Constants.Unit(Before(closing)));

        var first = body.FirstOrDefault() as IBaroNode ?? result;
        return new BaroBlock(body, result)
            { SourceSection = Span(first.SourceSection, result.SourceSection) };
    }

    private SourceSection Section(ParserRuleContext context) =>
        Section(context.Start, context.Stop ?? context.Start);

    private SourceSection Section(ITerminalNode node) =>
        Section(node.Symbol, node.Symbol);

    private SourceSection Section(IToken start, IToken stop) =>
        new(
            StartLine: start.Line,
            StartCol: start.Column,
            StartOffset: start.StartIndex,
            EndOffset: stop.StopIndex,
            SourceModule: sourceModule
        );
    
    private SourceSection Span(SourceSection first, SourceSection last)
    {
        if (first.SourceModule.Location != last.SourceModule.Location)
            throw new BaroCompilationException($"Cannot build source section spanning sections from different files:\n" +
                                               $"{first.SourceModule.Location} and {last.SourceModule.Location}");
        return first with { EndOffset = last.EndOffset };
    }
    
    private SourceSection Before(IToken token) =>
        new(
            StartLine: token.Line,
            StartCol: token.Column,
            StartOffset: token.StartIndex,
            EndOffset: token.StartIndex - 1,   // zero-width
            SourceModule: sourceModule
        );

    private BaroIdentifier Ident(ITerminalNode node) =>
        new(node.GetText()) { SourceSection = Section(node) };

    private static string Unquote(string rawString) => rawString[2..^1].Replace("\"\"", "\"");

    private string Unescape(IToken literal)
    {
        var text = literal.Text;
        var value = new StringBuilder();
        for (var i = 1; i < text.Length - 1; i++)
        {
            if (text[i] != '\\')
            {
                value.Append(text[i]);
                continue;
            }

            var escape = text[++i];
            if (StringEscapes.TryUnescape(escape, out var character))
            {
                value.Append(character);
                continue;
            }

            value.Append(escape);
            diagnosticsContainer.Error(
                Section(literal, literal),
                $"Unknown escape '\\{escape}' in a string. Write '\\\\' for a backslash, or use a raw string: r\"\\{escape}\""
            );
        }

        return value.ToString();
    }

    private static BinaryOp ToBinaryOp(string op) =>
        op switch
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
    
    private static UnaryOp ToUnaryOp(string op) =>
        op switch
        {
            "-" => UnaryOp.Minus,
            "+" => UnaryOp.Plus,
            "!" => UnaryOp.Not,
            _ => throw new InvalidOperationException($"Binary operation '{op}' is unknown")
        };
}