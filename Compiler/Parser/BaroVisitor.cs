using Antlr4.Runtime;
using Compiler.Ir;
using Compiler.Parser.Generated;

namespace Compiler.Parser;


public class BaroVisitor : BaroBaseVisitor<Ir.BaroNode>
{
    private readonly string _module;

    public BaroVisitor(string module = "")
    {
        _module = module;
    }
    
    private enum Phase
    {
        Imports,
        Definitions,
        Inputs,
        MainBody
    }

    public override BaroNode VisitBaroModule(BaroParser.BaroModuleContext context)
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
                // TODO: replace with a proper collected diagnostic once the
                // diagnostics pipeline exists; throwing halts on the first error.
                var at = node.SourceSection;
                throw new InvalidOperationException(
                    $"{_module}:{at.StartLine}:{at.StartCol}: {phase} appears out of order — " +
                    "imports must come first, then declarations, then input parameters and then the main body.");
            }
            
            maxPhase = phase > maxPhase ? phase : maxPhase;
        }

        return new BaroModule(imports, definitions, inputs, statements) { SourceSection = Section(context) };
    }

    // Each topLevel alternative just wraps one sub-rule — unwrap and delegate.
    public override BaroNode VisitImportTopLevel(BaroParser.ImportTopLevelContext context)
        => Visit(context.baroImport());

    public override BaroNode VisitConstTopLevel(BaroParser.ConstTopLevelContext context)
        => Visit(context.@const());

    public override BaroNode VisitMacroTopLevel(BaroParser.MacroTopLevelContext context)
        => Visit(context.macro());

    public override BaroNode VisitInputTopLevel(BaroParser.InputTopLevelContext context)
        => Visit(context.inputDecl());

    public override BaroNode VisitVarDefTopLevel(BaroParser.VarDefTopLevelContext context)
        => Visit(context.varDefStmt());
    
    private BaroSourceSection Section(ParserRuleContext context)
    {
        var start = context.Start;
        var stop = context.Stop ?? start;
        return new BaroSourceSection(
            StartLine: start.Line,
            StartCol: start.Column,
            StartOffset: start.StartIndex,
            EndLine: stop.Line,
            EndCol: stop.Column,
            EndOffset: stop.StopIndex,
            Module: _module
        );
    }

    public override BaroNode VisitBaroImport(BaroParser.BaroImportContext context)
    {
        return base.VisitBaroImport(context);
    }

    public override BaroNode VisitConst(BaroParser.ConstContext context)
    {
        return base.VisitConst(context);
    }

    public override BaroNode VisitMacro(BaroParser.MacroContext context)
    {
        return base.VisitMacro(context);
    }

    public override BaroNode VisitInputDecl(BaroParser.InputDeclContext context)
    {
        return base.VisitInputDecl(context);
    }

    public override BaroNode VisitMacroParam(BaroParser.MacroParamContext context)
    {
        return base.VisitMacroParam(context);
    }

    public override BaroNode VisitMacroBody(BaroParser.MacroBodyContext context)
    {
        return base.VisitMacroBody(context);
    }

    public override BaroNode VisitMacroCallArg(BaroParser.MacroCallArgContext context)
    {
        return base.VisitMacroCallArg(context);
    }

    public override BaroNode VisitMacroCallConstArg(BaroParser.MacroCallConstArgContext context)
    {
        return base.VisitMacroCallConstArg(context);
    }

    public override BaroNode VisitAndExpr(BaroParser.AndExprContext context)
    {
        return base.VisitAndExpr(context);
    }

    public override BaroNode VisitMulDivModExpr(BaroParser.MulDivModExprContext context)
    {
        return base.VisitMulDivModExpr(context);
    }

    public override BaroNode VisitXorExpr(BaroParser.XorExprContext context)
    {
        return base.VisitXorExpr(context);
    }

    public override BaroNode VisitPrimaryExpr(BaroParser.PrimaryExprContext context)
    {
        return base.VisitPrimaryExpr(context);
    }

    public override BaroNode VisitCallExpr(BaroParser.CallExprContext context)
    {
        return base.VisitCallExpr(context);
    }

    public override BaroNode VisitCompExpr(BaroParser.CompExprContext context)
    {
        return base.VisitCompExpr(context);
    }

    public override BaroNode VisitDotExpr(BaroParser.DotExprContext context)
    {
        return base.VisitDotExpr(context);
    }

    public override BaroNode VisitParenExpr(BaroParser.ParenExprContext context)
    {
        return base.VisitParenExpr(context);
    }

    public override BaroNode VisitAddSubExpr(BaroParser.AddSubExprContext context)
    {
        return base.VisitAddSubExpr(context);
    }

    public override BaroNode VisitOrExpr(BaroParser.OrExprContext context)
    {
        return base.VisitOrExpr(context);
    }

    public override BaroNode VisitMacroCall(BaroParser.MacroCallContext context)
    {
        return base.VisitMacroCall(context);
    }

    public override BaroNode VisitPrimary(BaroParser.PrimaryContext context)
    {
        return base.VisitPrimary(context);
    }

    public override BaroNode VisitVarDefStmt(BaroParser.VarDefStmtContext context)
    {
        return base.VisitVarDefStmt(context);
    }
    
    public override BaroNode VisitSep(BaroParser.SepContext context)
    {
        return base.VisitSep(context);
    }
}