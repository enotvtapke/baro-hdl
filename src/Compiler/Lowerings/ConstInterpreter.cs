using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Lowerings.NameResolution.BuiltIn;

namespace Compiler.Lowerings;

public interface IValue;

record BaroInt(long Value) : IValue;
record BaroFloat(double Value) : IValue;
record BaroString(string Value) : IValue;
record BaroNotConnected : IValue;
record BaroStruct(Dictionary<string, IValue> Value) : IValue;
record BaroClosure(BaroMacroDefinition Def, Env.Scope? Scope) : IValue;
record BaroBuiltin(BaroBuiltInDefinition Def) : IValue;
record BaroLazy(IBaroExpression Thunk, Env.Scope? DefiningScope) : IValue;
record BaroDynamic(IBaroExpression Residual) : IValue;

public class Env
{
    public class Scope(Scope? parent)
    {
        public IReadOnlyDictionary<long, IValue> Definitions => _definitions;

        private readonly Dictionary<long, IValue> _definitions = new();
        public Scope? Parent => parent;

        public IValue? Lookup(Symbol symbol) => _definitions.TryGetValue(symbol.Id, out var s) ? s : parent?.Lookup(symbol);

        public IValue? LookupLocal(Symbol symbol) => _definitions.GetValueOrDefault(symbol.Id);

        public IValue? Define(Symbol symbol, IValue value)
        {
            var previousDefinition = _definitions.GetValueOrDefault(symbol.Id);
            _definitions[symbol.Id] = value;
            return previousDefinition;
        }
    }

    public Env()
    {
        EnterScope();
    }
    
    public Scope? CurrentScope;

    public void EnterScope()
    {
        CurrentScope = new Scope(CurrentScope);
    }

    public Scope ExitScope()
    {
        if (CurrentScope == null) throw new BaroCompilationException("Cannot exit top level scope");
        var prevScope = CurrentScope;
        CurrentScope = CurrentScope.Parent;
        return prevScope;
    }
    
    public IValue? Define(Symbol symbol, IValue value)
    {
        if (CurrentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        return CurrentScope.Define(symbol, value);
    }

    public IValue? Lookup(Symbol symbol) => CurrentScope?.Lookup(symbol);

    public IValue? LookupLocal(Symbol symbol) => CurrentScope?.LookupLocal(symbol);
}

public class ConstInterpreter(DiagnosticsContainer diagnostics): BaroVisitor<IValue>
{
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
    
    private Dictionary<string, BaroCallArgument> ResolveArgs(List<BaroParameter> param, List<BaroCallArgument> args)
    {
        Dictionary<string, BaroCallArgument> res = [];
        var lastPositionalArgIndex = args.FindLastIndex(a => a.Name is null);
        for (int i = 0; i < lastPositionalArgIndex + 1; i++)
        {
            if (args[i].Name is not null && param[i].Name != args[i].Name)
            {
                diagnostics.Error(args[i],
                    "Mixing named and positional arguments is not allowed unless the order of the arguments matches the order of the parameters");
            }
            else
            {
                res[param[i].Name.Name] = args[i];
            }
        }

        for (int i = lastPositionalArgIndex + 1; i < args.Count; i++)
        {
            res[args[i].Name!.Name] = args[i];
        }

        return res;
    }

    private IValue VisitBaroCallBuiltin(BaroCall node, BaroBuiltin callee)
    {
        var argByParamName = ResolveArgs(callee.Def.Parameters, node.Arguments);
        var params1 = callee.Def.Parameters.Select(ReifyParameter);
        var settings1 = callee.Def.Settings.Select(ReifySetting);
        if (!Enum.TryParse<BuiltIn>(callee.Def.Name.Name, out var x))
        {
            throw new BaroCompilationException($"Unknown builtin {callee.Def.Name}");
        }
        return _builtInCall(x, node.SourceSection, params1.ToArray(), settings1.ToArray() );

        IBaroExpression ReifyParameter(BaroParameter param)
        {
            var arg = argByParamName.GetValueOrDefault(param.Name.Name);
            if (arg is null)
            {
                if (param.DefaultValue is not null)
                {
                    return Lift(Visit(param.DefaultValue), param.SourceSection);
                }
                // TODO make errors for settings and params different
                diagnostics.Error(node, $"No value passed for parameter {param.Name}");
                return new BaroNotConnectedLiteral { SourceSection = node.SourceSection };
            }

            return Lift(Visit(arg.Expression), param.SourceSection);
        }
        
        IBaroExpression ReifySetting(BaroParameter param)
        {
            var arg = argByParamName.GetValueOrDefault(param.Name.Name);
            if (arg is null)
            {
                if (param.DefaultValue is not null)
                {
                    return ReifyToStatic(Visit(param.DefaultValue), param.SourceSection);
                }
                diagnostics.Error(node, $"No value passed for setting {param.Name}");
                return new BaroStringLiteral("") { SourceSection = node.SourceSection};
            }

            return ReifyToStatic(Visit(arg.Expression), param.SourceSection);
        }
    }
    
    private static IBaroExpression ReifyToStatic(IValue value, SourceSection at)
    {
        if (value is BaroDynamic)
            throw new BaroCompilationException($"Cannot reify value {value} to static value");
        return Lift(value, at);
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
        var argByParamName = ResolveArgs(callee.Def.Parameters, node.Arguments);
        var args = callee.Def.Parameters.Select(CalculateArgument).ToList();
        var settings = callee.Def.Settings.Select(CalculateArgument).ToList();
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
        
        IValue CalculateArgument(BaroParameter param)
        {
            var arg = argByParamName.GetValueOrDefault(param.Name.Name);
            if (arg is not null) return Visit(arg.Expression);
            if (param.DefaultValue is not null)
            {
                return Visit(param.DefaultValue);
            }
            // TODO make errors for settings and params different
            diagnostics.Error(node, $"No value passed for parameter {param.Name}");
            return new BaroNotConnected();
        }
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
            throw new BaroCompilationException(
                $"Member access on not struct target value '{r}' at {node.SourceSection}");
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
            BinaryOp.Add => Add(left, right, node),
            BinaryOp.Sub => VisitArithmeticBinaryOperation(left, right, node, (l, r) => l - r, (l, r) => l - r),
            BinaryOp.Mul => VisitArithmeticBinaryOperation(left, right, node, (l, r) => l * r, (l, r) => l * r),
            BinaryOp.Div => VisitArithmeticBinaryOperation(left, right, node, (l, r) => l / r, (l, r) => l / r),
            BinaryOp.Mod => VisitArithmeticBinaryOperation(left, right, node, (l, r) => l % r, (l, r) => l % r),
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

    private IValue Add(IValue left, IValue right, BaroBinaryOp node) =>
        VisitArithmeticBinaryOperation(left, right, node, (l, r) => l + r, (l, r) => l + r, (l, r) => l switch
        {
            BaroDynamic => r switch
            {
                BaroString =>
                    _builtInCall(Concatenation, node.SourceSection,
                        Lift(l, node.Left.SourceSection),
                        Lift(r, node.Right.SourceSection)
                    ),
                _ => null
            },
            BaroString baroString => r switch
            {
                BaroString baroStringRight => new BaroString(baroString.Value + baroStringRight.Value),
                BaroDynamic => _builtInCall(Concatenation, node.SourceSection,
                    Lift(l, node.Left.SourceSection),
                    Lift(r, node.Right.SourceSection)
                ),
                _ => null
            },
            _ => null
        });

    private static BuiltIn ToBuiltIn(BinaryOp op) => op switch
    {
        BinaryOp.Add => Adder,
        BinaryOp.Sub => Subtract,
        BinaryOp.Mul => Multiply,
        BinaryOp.Div => Divide,
        BinaryOp.Mod => Modulo,
        BinaryOp.And => And,
        BinaryOp.Or => Or,
        BinaryOp.Xor => Xor,
        BinaryOp.Greater => Greater,
        BinaryOp.Equal => BuiltIn.Equals,
        _ => throw new BaroCompilationException($"Cannot convert binary operation {nameof(op)} to builtin")
    };

    private IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, long> handleLong,
        Func<double, double, double> handleDouble) =>
        VisitArithmeticBinaryOperation(left, right, node, handleLong, handleDouble, (_, _) => null);

    public static IBaroExpression Lift(IValue value, SourceSection at)
    {
        return value switch
        {
            BaroDynamic baroDynamic => baroDynamic.Residual,
            BaroFloat baroFloat => new BaroFloatLiteral(baroFloat.Value) { SourceSection = at },
            BaroInt baroInt => new BaroIntLiteral(baroInt.Value) { SourceSection = at },
            BaroString baroString => new BaroStringLiteral(baroString.Value) { SourceSection = at },
            BaroStruct baroStruct => new BaroStructLiteral(baroStruct.Value.Select(f =>
                new BaroStructLiteral.BaroStructLiteralField(
                    new BaroIdentifier(f.Key) { SourceSection = at },
                    Lift(f.Value, at)
                )).ToList()) { SourceSection = at },
            BaroNotConnected => new BaroNotConnectedLiteral() { SourceSection = at },
            _ => throw new BaroCompilationException($"Cannot lift value {value} to IR node at {at}")
        };
    }
    
    private IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, long> handleLong, 
        Func<double, double, double> handleDouble, 
        Func<IValue, IValue, IValue?> handleExtra)
    {
        return left switch
        {
            BaroDynamic => right switch
            {
                BaroDynamic or BaroFloat or BaroInt =>
                    _builtInCall(ToBuiltIn(node.Op), node.SourceSection,
                        Lift(left, node.Left.SourceSection),
                        Lift(right, node.Right.SourceSection)
                    ),
                // TODO add operand types in error message
                _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
            },
            BaroFloat leftFloat => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftFloat.Value, rightFloat.Value)),
                BaroInt rightInt => new BaroFloat(handleDouble(leftFloat.Value, rightInt.Value)),
                BaroDynamic => _builtInCall(ToBuiltIn(node.Op), node.SourceSection,
                    Lift(left, node.Left.SourceSection),
                    Lift(right, node.Right.SourceSection)
                ),
                _ => Error(node, "Unsupported operand types")
            },
            BaroInt leftInt => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftInt.Value, rightFloat.Value)),
                BaroInt baroInt => new BaroInt(handleLong(leftInt.Value, baroInt.Value)),
                BaroDynamic => _builtInCall(ToBuiltIn(node.Op), node.SourceSection,
                    Lift(left, node.Left.SourceSection),
                    Lift(right, node.Right.SourceSection)
                ),
                _ => Error(node, "Unsupported operand types")
            },
            _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
        };
    }
    
    private IValue _builtInCall(BuiltIn name, SourceSection section, params IBaroExpression[] args) => 
        _builtInCall(name, section, args, []);

    private IValue _builtInCall(BuiltIn name, SourceSection section, IBaroExpression[] args, IBaroExpression[] settings) =>
        new BaroDynamic(
            new BaroCall(
                new BaroReference(new BaroIdentifier(name.ToString()) { SourceSection = section })
                    { SourceSection = section, Symbol = BuiltIns.ByName(name)?.Symbol! },
                settings.Select(s => new BaroCallArgument(s) { SourceSection = s.SourceSection}).ToList(),
                args.Select(a => new BaroCallArgument(a) { SourceSection = a.SourceSection }).ToList()
            ) { SourceSection = section }
        );

    public override IValue VisitBaroUnaryOp(BaroUnaryOp node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroIdentifier(BaroIdentifier node)
    {
        throw new NotImplementedException();
    }
}