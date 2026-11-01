using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Lowerings.PartialEvaluation.InterpreterUtils;

namespace Compiler.Lowerings.PartialEvaluation;

public class ConstInterpreter(DiagnosticsContainer diagnostics): BaroVisitor<IValue>
{
    private readonly BinaryOpInterpreter _interpreter = new(diagnostics);
    private readonly CallHelper _callHelper = new(diagnostics);
    private readonly Env _env = new();

    public override IValue VisitBaroModule(BaroModule node)
    {
        foreach (var mainParameter in node.Main.Parameters)
        {
            _env.Define(mainParameter.Symbol!,
                new BaroDynamic(new BaroReference(mainParameter.Name)
                    { Symbol = mainParameter.Symbol, SourceSection = mainParameter.SourceSection }));
        }
        return Visit(new BaroCall(new BaroReference(node.Main.Name) { Symbol = node.Main.Symbol, SourceSection = node.Main.SourceSection}, 
            [], 
            node.Main.Parameters.Select(p => new BaroCallArgument(new BaroReference(p.Name) { Symbol = p.Symbol, SourceSection = p.SourceSection }) { SourceSection = p.SourceSection}).ToList()
            ) { SourceSection = node.Main.SourceSection });
    }

    public override IValue VisitBaroImport(BaroImport node)
    {
        return Unit;
    }

    public override IValue VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        _env.Define(node.Symbol!, new BaroClosure(node, _env.CurrentScope));
        return Unit;
    }

    private static BaroStruct Unit => new([]);

    private IValue Error(IBaroNode node, string msg)
    {
        diagnostics.Error(node, msg);
        return new BaroNotConnected();
    }

    public override IValue VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        _env.Define(node.Symbol!, new BaroBuiltin(node));
        return Unit;
    }

    public override IValue VisitBaroConstDefinition(BaroConstDefinition node)
    {
        _env.Define(node.Symbol!, new BaroLazy(node.Value, _env.CurrentScope));
        return Unit;
    }

    public override IValue VisitBaroParameter(BaroParameter node)
    {
        return Unit;
    }

    public override IValue VisitBaroBlock(BaroBlock node)
    {
        _env.EnterScope();
        foreach (var nodeStatement in node.Statements.Where(n => n is BaroConstDefinition or BaroMacroDefinition))
        {
            Visit(nodeStatement);
        }
        foreach (var nodeStatement in node.Statements.Where(n => n is not (BaroConstDefinition or BaroMacroDefinition)))
        {
            Visit(nodeStatement);
        }
        var r = Visit(node.Expression);
        _env.ExitScope();
        return r ?? throw new BaroCompilationException($"Empty block cannot be lowered at {node.SourceSection}");
    }

    public override IValue VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        _env.Define(node.Symbol!, Visit(node.Value));
        return Unit;
    }

    public override IValue VisitBaroExprStatement(BaroExprStatement node)
    {
        return Visit(node.Expr);
    }
    
    private IValue VisitBaroCallBuiltin(BaroCall node, BaroBuiltin callee)
    {
        if (!Enum.TryParse<BuiltIn>(callee.Def.Name.Name, out var builtIn))
        {
            throw new BaroCompilationException($"Unknown builtin {callee.Def.Name}");
        }
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, argByParamName);
        return BuiltInCall(builtIn, node.SourceSection,
            args.Zip(callee.Def.Parameters, (value, param) => Lift(value, param.SourceSection)).ToArray(),
            settings.Zip(callee.Def.Settings, (value, param) => LiftToStatic(value, param.SourceSection)).ToArray()
        );
    }

    private List<IValue> EvaluateArguments(BaroCall call, string kind, List<BaroParameter> parameters,
        Dictionary<string, BaroCallArgument> argByParamName)
    {
        List<IValue> values = new(parameters.Count);
        foreach (var param in parameters)
        {
            var expr = _callHelper.BoundExpression(call, kind, param, argByParamName);
            values.Add(expr is null ? new BaroNotConnected() : Visit(expr));
        }
        return values;
    }

    public override IValue VisitBaroCall(BaroCall node)
    {
        var callee = Visit(node.Callee);
        if (callee is BaroBuiltin b)
        {
            return VisitBaroCallBuiltin(node, b);
        }
        if (callee is BaroClosure c)
        {
            return VisitBaroCallClosure(node, c);
        }
        diagnostics.Error(node, "Value is not callable");
        return new BaroNotConnected();
    }

    private IValue VisitBaroCallClosure(BaroCall node, BaroClosure callee)
    {
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, argByParamName);
        var old = _env.CurrentScope;
        _env.CurrentScope = callee.Scope;
        _env.EnterScope();
        foreach (var (param, arg) in callee.Def.Parameters.Zip(args))
        {
            _env.Define(param.Symbol!, arg);
        }
        foreach (var (settingParam, setting) in callee.Def.Settings.Zip(settings))
        {
            _env.Define(settingParam.Symbol!, setting);
        }

        var r = Visit(callee.Def.Body);
        _env.ExitScope();
        _env.CurrentScope = old;
        return r;
    }

    public override IValue VisitBaroCallArgument(BaroCallArgument node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return new BaroString(node.Value);
    }

    public override IValue VisitBaroIntLiteral(BaroIntLiteral node)
    {
        return new BaroInt(node.Value);
    }

    public override IValue VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        return new BaroFloat(node.Value);
    }

    public override IValue VisitBaroStructLiteral(BaroStructLiteral node)
    {
        return new BaroStruct(node.Fields.ToDictionary(k => k.Name.Name, v => Visit(v.Value)));
    }

    public override IValue VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        return new BaroNotConnected();
    }

    public override IValue VisitBaroMemberAccess(BaroMemberAccess node)
    {
        var r = Visit(node.Target);
        if (r is not BaroStruct s)
        {
            return Error(node, $"Member access on not struct target value '{r}' at {node.SourceSection}");
        }
        return s.Value[node.MemberName.Name];
    }

    public override IValue VisitBaroWireMerge(BaroWireMerge node)
    {
        throw new NotImplementedException();
    }

    private readonly Stack<BaroLazy> _evaluatingLazy = [];
    private IValue TryForce(IValue v)
    {
        if (v is not BaroLazy { Thunk: var t } l) return v;
        
        if (_evaluatingLazy.Contains(l))
        {
            var importsChain = _evaluatingLazy.Reverse().SkipWhile(p => p != l).Select(x => x.Thunk.SourceSection);
            diagnostics.Error(
                l.Thunk,
                $"Circular evaluation detected:\n{string.Join(" -> ", importsChain)}"
            );
            return new BaroNotConnected();
        }
        _evaluatingLazy.Push(l);
        var r = Visit(t);
        _evaluatingLazy.Pop();
        return r;
    }

    public override IValue VisitBaroReference(BaroReference node)
    {
        var lookup = _env.Lookup(node.Symbol!);
        if (lookup is not null)
        {
            var r = TryForce(lookup);
            if (lookup is BaroLazy { DefiningScope: { } s }) s.Define(node.Symbol!, r);
            return r;
        }
        // Global symbol
        switch(node.Symbol)
        {
            case ConstSymbol constSymbol:
                if (_globalConstsCache.TryGetValue(constSymbol.Id, out var cached)) return TryForce(cached);
                var baroLazy = new BaroLazy(constSymbol.Owner.Value, null);
                _globalConstsCache[constSymbol.Id] = baroLazy;
                var r = TryForce(baroLazy);
                return _globalConstsCache[constSymbol.Id] = r;
            case BuiltInSymbol builtInSymbol:
                return new BaroBuiltin(builtInSymbol.Owner);
            case MacroSymbol macroSymbol:
                return new BaroClosure(macroSymbol.Owner, null);
            default:
                throw new BaroCompilationException($"Unresolved reference {node.Name} at {node.SourceSection}");
        }
    }

    private readonly Dictionary<long, IValue> _globalConstsCache = [];
    
    public override IValue VisitBaroBinaryOp(BaroBinaryOp node)
    {
        var left = Visit(node.Left);
        var right = Visit(node.Right);
        // TODO complete
        return node.Op switch
        {
            BinaryOp.Add => _interpreter.Add(left, right, node),
            BinaryOp.Sub => _interpreter.VisitArithmeticBinaryOperation(left, right, node, (l, r) => l - r, (l, r) => l - r),
            BinaryOp.Mul => _interpreter.VisitArithmeticBinaryOperation(left, right, node, (l, r) => l * r, (l, r) => l * r),
            BinaryOp.Div => _interpreter.VisitArithmeticBinaryOperation(left, right, node, (l, r) => l / r, (l, r) => l / r),
            BinaryOp.Mod => _interpreter.VisitArithmeticBinaryOperation(left, right, node, (l, r) => l % r, (l, r) => l % r),
            // BinaryOp.And => expr,
            // BinaryOp.Or => expr,
            // BinaryOp.Xor => expr,
            // BinaryOp.Greater => expr,
            // BinaryOp.GreaterEqual => expr,
            // BinaryOp.Less => expr,
            // BinaryOp.LessEqual => expr,
            // BinaryOp.Equal => expr,
            // BinaryOp.NotEqual => expr,           
            _ => Error(node, "Unsupported binary operation")
        };
    }
    
    public override IValue VisitBaroUnaryOp(BaroUnaryOp node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroIdentifier(BaroIdentifier node)
    {
        throw new NotImplementedException();
    }
}