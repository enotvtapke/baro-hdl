using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Pipeline;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Support.IrBuilders;

namespace Compiler.Lowerings.PartialEvaluation;

public class PartialEvaluator(
    DiagnosticsContainer diagnostics,
    ResidualBuilder residualBuilder,
    CompilerLimits limits
) : BaroVisitor<IValue>
{
    private readonly record struct MacroCallFrame(BaroCall Call, BaroMacroDefinition Callee);
    
    private const int ReportedCallChainLength = 5;

    private readonly BinOpEvaluator _binOpEvaluator = new(diagnostics, residualBuilder);
    private readonly UnaryOpEvaluator _unaryOpEvaluator = new(diagnostics, residualBuilder);
    private readonly CallHelper _callHelper = new(diagnostics);
    private readonly EvaluationEnvironment _env = new();
    private readonly Stack<BaroLazy> _evaluatingLazy = [];
    private readonly Stack<MacroCallFrame> _macroCalls = [];
    private readonly Dictionary<long, IValue> _globalConstsCache = [];
    private int _expansions;

    public override IValue VisitBaroModule(BaroModule node)
    {
        foreach (var mainParameter in node.Main.Parameters)
        {
            _env.Define(mainParameter.Symbol!,
                new BaroDynamic(new BaroReference(mainParameter.Name)
                    { Symbol = mainParameter.Symbol, SourceSection = mainParameter.SourceSection }));
        }

        try
        {
            return Visit(new BaroCall(
                new BaroReference(node.Main.Name) { Symbol = node.Main.Symbol, SourceSection = node.Main.SourceSection },
                [],
                node.Main.Parameters.Select(p =>
                    new BaroCallArgument(new BaroReference(p.Name) { Symbol = p.Symbol, SourceSection = p.SourceSection })
                        { SourceSection = p.SourceSection }).ToList()
            ) { SourceSection = node.Main.SourceSection });
        }
        catch (EvaluationAbortedException aborted)
        {
            return aborted.Error;
        }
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
        _env.Define(node.Symbol!, new BaroConstLazy(node.Value, _env.CurrentScope));
        return Unit;
    }

    public override IValue VisitBaroParameter(BaroParameter node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroBlock(BaroBlock node)
    {
        _env.EnterScope();
        foreach (var nodeStatement in node.Statements.Where(ShouldHoist))
        {
            Visit(nodeStatement);
        }
        foreach (var nodeStatement in node.Statements)
        {
            if (nodeStatement is BaroDefineVarStatement { Symbol: { } signal })
                LookupAndForce(signal);
            else if (!ShouldHoist(nodeStatement))
                Visit(nodeStatement);
        }
        var r = Visit(node.Expression);
        _env.ExitScope();
        return r;
        
        bool ShouldHoist(IBaroStatement n) => n is BaroConstDefinition or BaroMacroDefinition or BaroDefineVarStatement;
    }

    public override IValue VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        _env.Define(node.Symbol!, new BaroVarLazy(node.Value, _env.CurrentScope));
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
    
    private IValue VisitBaroCallBuiltin(BaroCall node, BaroBuiltin callee)
    {
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Name, "parameter", callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName);
        var settingByParamName = _callHelper.ResolveArgs(callee.Def.Name, "setting", callee.Def.Settings, node.Settings);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, settingByParamName);
        if (callee.Def.Kind == BuiltIn.Merge) return Merged(args, node.SourceSection);
        var call = new BaroDynamic(BuiltInCall(callee.Def, node.SourceSection,
            callee.Def.Settings.Zip(settings, MaterializeSetting).ToArray(),
            callee.Def.Parameters.Zip(args, MaterializePin).ToArray()
        ));
        return new BaroDynamic(residualBuilder.DefineTmpVar(call.Residual));
        
        IBaroExpression MaterializeSetting(BaroParameter setting, BoundArg bound) => 
            residualBuilder.MaterializeStatic(Visit(bound.Value), bound.At, $"Setting {setting.Name}");

        IBaroExpression MaterializePin(BaroParameter pin, BoundArg bound) =>
            residualBuilder.MaterializeSignal(Visit(bound.Value), bound.At, $"Parameter {pin.Name}");
    }

    private IValue Merged(List<BoundArg> args, SourceSection at)
    {
        var connected = args.Select(arg => (Value: Visit(arg.Value), arg.At))
            .Where(arg => arg.Value is not BaroNotConnected).ToList();
        if (connected.Count == 0) return new BaroNotConnected();
        if (connected is [(var single and (BaroDynamic or BaroError), _)]) return single;
        var wires = connected.Select(arg => residualBuilder.MaterializeSignal(arg.Value, arg.At, "Merged value")).ToList();
        return new BaroDynamic(wires is [var only] ? only : new BaroWireMerge(wires) { SourceSection = at });
    }

    private IValue VisitBaroCallClosure(BaroCall node, BaroClosure callee)
    {
        var argByParamName = _callHelper.ResolveArgs(callee.Def.Name, "parameter", callee.Def.Parameters, node.Arguments);
        var args = EvaluateArguments(node, "parameter", callee.Def.Parameters, argByParamName)
            .Select(arg => Visit(arg.Value)).ToList();
        var settingByParamName = _callHelper.ResolveArgs(callee.Def.Name, "setting", callee.Def.Settings, node.Settings);
        var settings = EvaluateArguments(node, "setting", callee.Def.Settings, settingByParamName)
            .Select(arg => Visit(arg.Value)).ToList();
        if (_macroCalls.Count > limits.RecursionLimit) throw RecursionLimitException(node, callee.Def);
        if (_expansions++ > limits.ExpansionLimit) throw ExpansionLimitException(node, callee.Def);
        _macroCalls.Push(new MacroCallFrame(node, callee.Def));
        var result = _env.InScope(callee.Scope, () =>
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
        _macroCalls.Pop();
        return result;
    }
    
    private sealed class EvaluationAbortedException(BaroError error) : Exception
    {
        public BaroError Error => error;
    }
    
    private EvaluationAbortedException RecursionLimitException(BaroCall call, BaroMacroDefinition callee)
    {
        var userCalls = _macroCalls.Count - 1;
        var chain = _macroCalls.Take(Math.Min(userCalls, ReportedCallChainLength - 1)).Reverse()
            .Append(new MacroCallFrame(call, callee))
            .Select(frame => $"{frame.Callee.Name} at {frame.Call.SourceSection}");
        var innermostCalls = (userCalls >= ReportedCallChainLength ? "... -> " : "") + string.Join(" -> ", chain);
        
        return new EvaluationAbortedException(diagnostics.ErrorValue(call,
            $"Recursion limit of {limits.RecursionLimit} reached while expanding macro {callee.Name}. " +
            "Macros cannot be recursive; if this nesting is intended, raise the limit with --recursion-limit\n" +
            $"Innermost calls: {innermostCalls}"));
    }

    private EvaluationAbortedException ExpansionLimitException(BaroCall call, BaroMacroDefinition callee) =>
        new(diagnostics.ErrorValue(call,
            $"Expansion limit of {limits.ExpansionLimit} macro calls reached while expanding macro {callee.Name}. " +
            "If the program is meant to be this large, raise the limit with --expansion-limit"));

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
                    residualBuilder.Materialize(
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

    public override IValue VisitBaroBoolLiteral(BaroBoolLiteral node)
    {
        return new BaroBool(node.Value);
    }

    public override IValue VisitBaroStructLiteral(BaroStructLiteral node)
    {
        var fields = new Dictionary<string, IValue>();
        foreach (var field in node.Fields)
        {
            if (!fields.TryAdd(field.Name.Name, Visit(field.Value)))
                diagnostics.Error(field.Name, $"Field {field.Name} is already defined in this struct");
        }

        return new BaroStruct(fields);
    }

    public override IValue VisitBaroLambdaLiteral(BaroLambdaLiteral node) =>
        new BaroClosure(node.Macro, _env.CurrentScope);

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
            "Target does not have members"
        );
    }

    public override IValue VisitBaroWireMerge(BaroWireMerge node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroReference(BaroReference node) => 
        LookupAndForce(node.Symbol!) ?? ResolveGlobal(node);

    private IValue? LookupAndForce(Symbol symbol)
    {
        var value = _env.Lookup(symbol);
        if (value is not BaroLazy { DefiningScope: { } lazyScope } lazy) return value;
        var forced = Force(lazy);
        lazyScope.Define(symbol, forced);
        return forced;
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
                var baroLazy = new BaroConstLazy(constSymbol.Owner.Value, null);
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
        return value is BaroDynamic dynamic ? new BaroDynamic(residualBuilder.DefineTmpVar(dynamic.Residual)) : value;
    }

    public override IValue VisitBaroUnaryOp(BaroUnaryOp node)
    {
        var value = _unaryOpEvaluator.VisitBaroUnaryOp(Visit(node.Operand), node);
        return value is BaroDynamic { Residual: BaroUnaryOp residual }
            ? new BaroDynamic(residualBuilder.DefineTmpVar(residual))
            : value;
    }

    public override IValue VisitBaroIdentifier(BaroIdentifier node)
    {
        throw new NotImplementedException();
    }
    
    private static BaroStruct Unit => new([]);
    
    private readonly Dictionary<BaroVarLazy, VarSymbol> _pending = new(ReferenceEqualityComparer.Instance);

    private IValue Force(BaroLazy lazy)
    {
        if (_evaluatingLazy.Any(l => ReferenceEquals(l, lazy)))
        {
            var cycle = _evaluatingLazy.Reverse().SkipWhile(p => p != lazy).ToList();
            if (lazy is not BaroVarLazy varLazy || cycle.Any(l => l is BaroConstLazy))
            {
                var importsChain = cycle.Select(x => x.Thunk.SourceSection);
                return diagnostics.ErrorValue(
                    lazy.Thunk,
                    $"Circular evaluation detected:\n{string.Join(" -> ", importsChain)} -> {lazy.Thunk.SourceSection}"
                );
            }
            var tmpVar = residualBuilder.CreateTmpVar(lazy.Thunk.SourceSection);
            _pending.Add(varLazy, (VarSymbol) tmpVar.Symbol!);
            return new BaroDynamic(tmpVar);
        }
        _evaluatingLazy.Push(lazy);
        var forced = _env.InScope(lazy.DefiningScope, () => Visit(lazy.Thunk));
        _evaluatingLazy.Pop();
        if (lazy is BaroVarLazy evaluated && _pending.Remove(evaluated, out var symbol))
            DefineVarForFeedbackLoop(symbol, forced, lazy.Thunk.SourceSection);
        return forced;
    }
    
    private void DefineVarForFeedbackLoop(VarSymbol symbol, IValue value, SourceSection at)
    {
        var driver = value switch
        {
            BaroDynamic or BaroInt or BaroFloat or BaroString or BaroBool or BaroError => value,
            BaroStruct => NotAWire(),
            BaroClosure or BaroBuiltin => NotAWire(),
            BaroNotConnected => NotAWire(),
            _ => throw new BaroCompilationException("Unknown value in feedback loop check")
        };
        residualBuilder.DefineVar(symbol, residualBuilder.Materialize(driver, at));
        return;

        BaroError NotAWire() => diagnostics.ErrorValue(at, "Signal that depends on itself must be a single wire");
    }
}
