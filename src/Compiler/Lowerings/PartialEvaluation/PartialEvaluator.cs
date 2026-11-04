using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;

namespace Compiler.Lowerings.PartialEvaluation;

public class PartialEvaluator(DiagnosticsContainer diagnostics, LiftHelper liftHelper, SymbolFactory symbols): BaroVisitor<IValue>
{
    private readonly BinOpEvaluator _binOpEvaluator = new(diagnostics, liftHelper);
    private readonly CallHelper _callHelper = new(diagnostics);
    private readonly EvaluationEnvironment _env = new();
    private readonly Stack<BaroLazy> _evaluatingLazy = [];
    private readonly Dictionary<long, IValue> _globalConstsCache = [];
    private readonly List<BaroDefineVarStatement> _program = [];

    public IReadOnlyList<BaroDefineVarStatement> Program => _program;

    public override IValue VisitBaroModule(BaroModule node)
    {
        foreach (var mainParameter in node.Main.Parameters)
        {
            _env.Define(mainParameter.Symbol!,
                new BaroDynamic(new BaroReference(mainParameter.Name)
                    { Symbol = mainParameter.Symbol, SourceSection = mainParameter.SourceSection }));
        }

        return Visit(new BaroCall(
            new BaroReference(node.Main.Name) { Symbol = node.Main.Symbol, SourceSection = node.Main.SourceSection },
            [],
            node.Main.Parameters.Select(p =>
                new BaroCallArgument(new BaroReference(p.Name) { Symbol = p.Symbol, SourceSection = p.SourceSection })
                    { SourceSection = p.SourceSection }).ToList()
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
        throw new NotImplementedException();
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
        return r;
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
        
        return diagnostics.ErrorValue(node, "Value is not callable");
    }
    
    private BaroDynamic VisitBaroCallBuiltin(BaroCall node, BaroBuiltin callee)
    {
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Name, "parameter", callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName);
        var settingByParamName = _callHelper.ResolveArgs(callee.Def.Name, "setting", callee.Def.Settings, node.Settings);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, settingByParamName);
        return new BaroDynamic(TmpVar(BuiltInCall(callee.Def, node.SourceSection,
            settings.Zip(callee.Def.Settings,
                (bound, setting) => liftHelper.LiftToStatic(Visit(bound.Value), bound.At, $"Setting {setting.Name}")
            ).ToArray(),
            args.Select(value => liftHelper.Lift(Visit(value.Value), value.At)).ToArray()
        ).Residual));
    }

    private static BaroDynamic BuiltInCall(
        BaroBuiltInDefinition builtin,
        SourceSection section,
        IBaroExpression[] settings,
        IBaroExpression[] args
    ) =>
        new(
            new BaroCall(
                new BaroReference(new BaroIdentifier(builtin.Name.Name) { SourceSection = section })
                    { SourceSection = section, Symbol = builtin.Symbol },
                settings.Select(s => new BaroCallArgument(s) { SourceSection = s.SourceSection }).ToList(),
                args.Select(a => new BaroCallArgument(a) { SourceSection = a.SourceSection }).ToList()
            ) { SourceSection = section }
        );

    private IValue VisitBaroCallClosure(BaroCall node, BaroClosure callee)
    {
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Name, "parameter", callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName)
            .Select(arg => Visit(arg.Value)).ToList();
        var settingByParamName = _callHelper.ResolveArgs(callee.Def.Name, "setting", callee.Def.Settings, node.Settings);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, settingByParamName)
            .Select(arg => Visit(arg.Value)).ToList();
        return _env.InScope(callee.Scope, () =>
        {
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
            return r;
        });
    }

    private readonly record struct BoundArg(IBaroExpression Value, SourceSection At);

    private List<BoundArg> EvaluateArguments(BaroCall call, string kind, List<BaroParameter> parameters,
        Dictionary<string, BaroCallArgument> argByParamName)
    {
        List<BoundArg> values = new(parameters.Count);
        foreach (var param in parameters)
        {
            var argValue = argByParamName.GetValueOrDefault(param.Name.Name)?.Expression;
            if (argValue is not null)
                values.Add(new BoundArg(argValue, argValue.SourceSection));
            else if (param.DefaultValue is not null)
                values.Add(new BoundArg(param.DefaultValue, call.SourceSection));
            else
                values.Add(new BoundArg(
                    liftHelper.Lift(
                        diagnostics.ErrorValue(call, $"No value passed for {kind} {param.Name}"),
                        call.SourceSection
                    ),
                    call.SourceSection)
                );
        }

        return values;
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

    public override IValue VisitBaroErrorExpression(BaroErrorExpression node) => BaroError.FromNode(node);

    public override IValue VisitBaroMemberAccess(BaroMemberAccess node)
    {
        var target = Visit(node.Target);
        if (target is BaroDynamic { Residual: var residual })
        {
            return new BaroDynamic(node with
            {
                Target = residual
            });
        }

        if (target is BaroStruct s)
        {
            if (s.Value.TryGetValue(node.MemberName.Name, out var res)) return res;
            return diagnostics.ErrorValue(
                node,
                $"No fields named {node.MemberName} in struct. Existing fields: {string.Join(", ", s.Value.Keys)}"
            );
        }

        return diagnostics.ErrorValue(
            node,
            $"Member access on a target '{target}'"
        );
    }

    public override IValue VisitBaroWireMerge(BaroWireMerge node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroReference(BaroReference node)
    {
        var lookup = _env.Lookup(node.Symbol!);
        if (lookup is not null)
        {
            if (lookup is not BaroLazy { DefiningScope: { } lazyScope } lazy) return lookup;
            var forced = Force(lazy);
            lazyScope.Define(node.Symbol!, forced);
            return forced;
        }
        return ResolveGlobal(node);
    }

    private IValue ResolveGlobal(BaroReference node)
    {
        switch(node.Symbol)
        {
            case ConstSymbol constSymbol:
                if (_globalConstsCache.TryGetValue(constSymbol.Id, out var cached))
                {
                    return cached is BaroLazy l ? Force(l) : cached;
                }
                var baroLazy = new BaroLazy(constSymbol.Owner.Value, null);
                _globalConstsCache[constSymbol.Id] = baroLazy;
                var r = Force(baroLazy);
                return _globalConstsCache[constSymbol.Id] = r;
            case BuiltInSymbol builtInSymbol:
                return new BaroBuiltin(builtInSymbol.Owner);
            case MacroSymbol macroSymbol:
                return new BaroClosure(macroSymbol.Owner, null);
            default:
                throw new BaroCompilationException($"Unresolved reference {node.Name} at {node.SourceSection}");
        }
    }

    public override IValue VisitBaroBinaryOp(BaroBinaryOp node)
    {
        var value = _binOpEvaluator.VisitBaroBinaryOp(Visit(node.Left), Visit(node.Right), node);
        if (value is not BaroDynamic) return value;
        return new BaroDynamic(
            TmpVar(
                liftHelper.Lift(
                    value,
                    node.SourceSection
                )
            )
        );
    }

    public override IValue VisitBaroUnaryOp(BaroUnaryOp node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroIdentifier(BaroIdentifier node)
    {
        throw new NotImplementedException();
    }
    
    private BaroReference TmpVar(IBaroExpression value)
    {
        var at = value.SourceSection;
        var varDef = symbols.Bind(new BaroDefineVarStatement(new BaroIdentifier("") { SourceSection = at }, value) { SourceSection = at });
        varDef = varDef with
        {
            Name = varDef.Name with { Name = $"tmp#{varDef.Symbol!.Id}" }
        };
        _program.Add(varDef);
        return new BaroReference(varDef.Name with {}) { SourceSection = at, Symbol = varDef.Symbol };
    }
    
    private static BaroStruct Unit => new([]);

    private IValue Force(BaroLazy lazy)
    {
        if (_evaluatingLazy.Any(l => ReferenceEquals(l, lazy)))
        {
            var importsChain = _evaluatingLazy.Reverse().SkipWhile(p => p != lazy).Select(x => x.Thunk.SourceSection);
            return diagnostics.ErrorValue(
                lazy.Thunk,
                $"Circular evaluation detected:\n{string.Join(" -> ", importsChain)} -> {lazy.Thunk.SourceSection}"
            );
        }
        _evaluatingLazy.Push(lazy);
        var r = _env.InScope(lazy.DefiningScope, () => Visit(lazy.Thunk));
        _evaluatingLazy.Pop();
        return r;
    }
}
