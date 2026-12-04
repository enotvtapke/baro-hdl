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
    
    private record LoweredCall(BaroCall Call, BaroBuiltInDefinition Callee, string MemberName);

    private void Translate(IBaroStatement stmt)
    {
        LoweredCall loweredCall;
        Symbol? symbol = null;
        switch (stmt)
        {
            case BaroDefineVarStatement baroDefineVarStatement:
                loweredCall = LowerToCall(baroDefineVarStatement.Value);
                symbol = baroDefineVarStatement.Symbol;
                break;
            case BaroExprStatement baroExprStatement:
                loweredCall = LowerToCall(baroExprStatement.Expr);
                break;
            default:
                throw new BaroCompilationException($"Cannot translate statement {stmt.SourceSection} to NetList");
        }
        var component = new Component(
            loweredCall.Callee.Kind,
            loweredCall.Call.Settings.Zip(loweredCall.Callee.Settings).ToDictionary(
                k => k.Second.Name.Name,
                v => LiteralToString(v.First.Expression)
            )
        );
        _components.Add(component);
        foreach (var (param, arg) in loweredCall.Callee.Parameters.Zip(loweredCall.Call.Arguments))
        {
            ExprToWire(arg.Expression, param.Name, component);
        }
        if (symbol is not null)
            _vars[symbol.Id] = new Pin(loweredCall.MemberName, component);
    }

    private static LoweredCall LowerToCall(IBaroExpression expr)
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
        else if (expr is BaroCall { Callee: BaroReference { Symbol: BuiltInSymbol b1 } } c1)
        {
            builtIn = b1.Owner;
            call = c1;
            memberName = builtIn.Outputs.SingleOrDefault()?.Name ?? 
                         throw new BaroCompilationException("No output pin selected for component with multiple outputs"); // TODO Add diagnostics lowering to make it user error before hard exception is thrown on this stage
        }
        else
            throw new BaroCompilationException($"Call to not builtin {expr} in netlist translator");

        return new LoweredCall(call, builtIn, memberName);
    }
    
    private void ExprToWire(IBaroExpression expr, BaroIdentifier toPinName, Component toComponent)
    {
        switch (expr)
        {
            case BaroNotConnectedLiteral:
                return;
            case BaroWireMerge wireMerge:
                wireMerge.Wires.ForEach(wire => ExprToWire(wire, toPinName, toComponent));
                break;
            case BaroReference { Symbol: { } symbol }:
            {
                var from = _vars[symbol.Id];
                _wires.Add(new Wire(from, new Pin(toPinName.Name, toComponent)));
                break;
            }
        }

        throw new BaroCompilationException("Not reference argument in netlist translator");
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