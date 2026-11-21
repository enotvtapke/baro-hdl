using System.Globalization;
using Compiler.Ir;
using Compiler.Ir.Netlist;
using Compiler.Support;

namespace Compiler.Lowerings.NetList;

public class IrToNetListTranslator
{
    private readonly List<Wire> _wires = [];
    private readonly List<Component> _components = [];
    private readonly Dictionary<long, Pin> _vars = [];

    public Ir.Netlist.NetList Translate(BaroModule module)
    {
        foreach (var bodyStatement in module.Main.Body.Statements)
        {
            Translate(bodyStatement);
            Translate(new BaroExprStatement(module.Main.Body.Expression)
                { SourceSection = module.Main.Body.Expression.SourceSection });
        }

        return new Ir.Netlist.NetList(_components, _wires);
    }

    private void Translate(IBaroStatement stmt)
    {
        BaroCall call;
        BaroBuiltInDefinition builtIn;
        string memberName;
        Symbol? symbol = null;
        switch (stmt)
        {
            case BaroDefineVarStatement baroDefineVarStatement:
                (call, builtIn, memberName) = CheckDefineVar(baroDefineVarStatement);
                symbol = baroDefineVarStatement.Symbol;
                break;
            case BaroExprStatement baroExprStatement:
                (call, builtIn, memberName) = CheckExpr(baroExprStatement.Expr);
                break;
            default:
                throw new BaroCompilationException($"Cannot translate statement {stmt.SourceSection} to NetList");
        }

        var component = new Component(
            builtIn.Kind,
            call.Settings.Zip(builtIn.Settings).ToDictionary(
                k => k.Second.Name.Name,
                v => LiteralToString(v.First.Expression)
            )
        );
        _components.Add(component);
        foreach (var (param, arg) in builtIn.Parameters.Zip(call.Arguments))
        {
            if (arg.Expression is BaroNotConnectedLiteral) continue;
            if (arg.Expression is not BaroReference { Symbol: { } s })
                throw new BaroCompilationException("Not reference argument in netlist translator");
            if (arg.Expression is BaroWireMerge m)
            {
                // TODO complete support
            }

            var from = _vars[s.Id];
            _wires.Add(new Wire(from, new Pin(param.Name.Name, component)));
        }

        if (symbol is not null)
            _vars[symbol.Id] = new Pin(memberName, component);
    }

    public static (BaroCall call, BaroBuiltInDefinition builtIn, string memberName) CheckExpr(IBaroExpression expr)
    {
        BaroBuiltInDefinition builtIn;
        BaroCall call;
        string memberName;
        if (expr is BaroMemberAccess
            {
                Target: BaroCall { Callee: BaroReference { Symbol: BuiltInSymbol b } } c,
                MemberName: { } m
            })
        {
            builtIn = b.Owner;
            call = c;
            memberName = m.Name;
        }
        else if (expr is BaroCall
                 {
                     Callee: BaroReference { Symbol: BuiltInSymbol b1 }
                 } c1)
        {
            builtIn = b1.Owner;
            call = c1;
            memberName = builtIn.Outputs.Single().Name;
        }
        else
            throw new BaroCompilationException($"Call to not builtin {expr} in netlist translator");

        return (call, builtIn, memberName);
    }

    public static (BaroCall call, BaroBuiltInDefinition builtIn, string memberName) CheckDefineVar(
        BaroDefineVarStatement baroDefineVarStatement)
    {
        BaroBuiltInDefinition builtIn;
        BaroCall call;
        string memberName;
        if (baroDefineVarStatement.Value is BaroMemberAccess
            {
                Target: BaroCall { Callee: BaroReference { Symbol: BuiltInSymbol b } } c,
                MemberName: { } m
            })
        {
            builtIn = b.Owner;
            call = c;
            memberName = m.Name;
        }
        else if (baroDefineVarStatement.Value is BaroCall
                 {
                     Callee: BaroReference { Symbol: BuiltInSymbol b1 }
                 } c1)
        {
            builtIn = b1.Owner;
            call = c1;
            memberName = builtIn.Outputs.Single().Name;
        }
        else
            throw new BaroCompilationException("Call to not builtin in netlist translator");

        return (call, builtIn, memberName);
    }

    private static string LiteralToString(IBaroExpression e)
    {
        return e switch
        {
            BaroFloatLiteral baroFloatLiteral => baroFloatLiteral.Value.ToString(CultureInfo.InvariantCulture),
            BaroIntLiteral baroIntLiteral => baroIntLiteral.Value.ToString(CultureInfo.InvariantCulture),
            BaroStringLiteral baroStringLiteral => baroStringLiteral.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(e))
        };
    }
}