using Compiler.Ir;
using Compiler.Lowerings.NetList;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings;

public class LiteralsReifier(BaroBuiltInDefinition memoryDef)
{
    // TODO replace equals literals with one memory component. Maybe use BaroTransformer
    public BaroModule Translate(BaroModule module)
    {
        return module with
        {
            Main = module.Main with
            {
                Body = module.Main.Body with
                {
                    Statements = module.Main.Body.Statements
                        .Select(Translate).ToList(),
                    Expression = TranslateExpr(module.Main.Body.Expression)
                    
                }
            }
        };
    }

    private IBaroStatement Translate(IBaroStatement stmt)
    {
        switch (stmt)
        {
            case BaroDefineVarStatement baroDefineVarStatement:
                return TranslateVarDef(baroDefineVarStatement);
            case BaroExprStatement baroExprStatement:
                return baroExprStatement with {  Expr = TranslateExpr(baroExprStatement.Expr)};
            default:
                throw new BaroCompilationException($"Cannot translate statement {stmt.SourceSection} to NetList");
        }
    }

    private IBaroExpression TranslateExpr(IBaroExpression baroExprStatement)
    {
        if (baroExprStatement is not (BaroCall or BaroMemberAccess)) return baroExprStatement;
        var (call, builtIn, memberName) = IrToNetListTranslator.CheckExpr(baroExprStatement);
        List<BaroCallArgument> args = [];
        foreach (var (param, arg) in builtIn.Parameters.Zip(call.Arguments))
        {
            args.Add(arg! with { Expression = Reify(arg.Expression) });
        }

        return call with { Arguments = args };
    }

    private IBaroStatement TranslateVarDef(BaroDefineVarStatement baroDefineVarStatement)
    {
        var (call, builtIn, memberName) = IrToNetListTranslator.CheckExpr(baroDefineVarStatement.Value);
        List<BaroCallArgument> args = [];
        foreach (var (param, arg) in builtIn.Parameters.Zip(call.Arguments))
        {
            args.Add(arg! with { Expression = Reify(arg.Expression) });
        }

        return baroDefineVarStatement with { Value = call with { Arguments = args } };
    }

    private IBaroExpression MemoryCall(IBaroStaticLiteral literal, SourceSection at) => new BaroCall(
        new BaroReference(memoryDef.Name with { }) { Symbol = memoryDef.Symbol, SourceSection = at },
        [new BaroCallArgument(literal) { SourceSection = at }],
        []
    ) { SourceSection = at };

    private IBaroExpression Reify(IBaroExpression expr)
    {
        return expr switch
        {
            BaroFloatLiteral baroFloatLiteral => MemoryCall(baroFloatLiteral, expr.SourceSection),
            BaroIntLiteral baroIntLiteral => MemoryCall(baroIntLiteral, expr.SourceSection),
            BaroStringLiteral baroStringLiteral => MemoryCall(baroStringLiteral, expr.SourceSection),
            BaroNotConnectedLiteral baroNotConnectedLiteral => baroNotConnectedLiteral,
            BaroWireMerge baroWireMerge => baroWireMerge // TODO replace literals with memory call inside wire merge
            ,
            BaroReference baroReference => baroReference,
            BaroMemberAccess baroMemberAccess => baroMemberAccess,
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}