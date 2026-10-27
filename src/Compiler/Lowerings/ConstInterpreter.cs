using System.Reflection.Metadata;
using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Lowerings.NameResolution.BuiltIn;

namespace Compiler.Lowerings;

public interface IValue;

// TODO I should probably store baro IR nodes inside everything with a source section
record BaroInt(long Value, SourceSection Section) : IValue;
record BaroFloat(double Value, SourceSection Section) : IValue;
record BaroString(string Value, SourceSection Section) : IValue;
record BaroNotConnected(SourceSection Section) : IValue;
record BaroStruct(Dictionary<string, IValue> Value, SourceSection Section) : IValue;
record BaroClosure(BaroMacroDefinition Def, Env.Scope? Scope) : IValue;
record BaroBuiltin(BaroBuiltInDefinition Def) : IValue;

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

public class ConstInterpreter(DiagnosticsContainer diagnostics, SymbolFactory symbols): BaroVisitor<IValue>
{
    private readonly Env _env = new Env();

    public override IValue VisitBaroModule(BaroModule node)
    {
        foreach (var nodeGlobalDefinition in node.GlobalDefinitions)
        {
            Visit(nodeGlobalDefinition);
        }
        _env.Define(node.Main.Symbol!, new BaroClosure(node.Main, _env.CurrentScope));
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

    private static BaroStruct Unit => new([], Constants.SyntheticSourceSection);

    private IValue Error(IBaroNode node, string msg)
    {
        diagnostics.Error(node, msg);
        return Unit;
    }

    public override IValue VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        _env.Define(node.Symbol!, new BaroBuiltin(node));
        return Unit;
    }

    public override IValue VisitBaroConstDefinition(BaroConstDefinition node)
    {
        _env.Define(node.Symbol!, Visit(node.Value));
        return Unit;
    }

    public override IValue VisitBaroParameter(BaroParameter node)
    {
        return Unit;
    }

    public override IValue VisitBaroBlock(BaroBlock node)
    {
        _env.EnterScope();
        foreach (var nodeStatement in node.Statements)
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
        _env.EnterScope();
        var argByParamName = ResolveArgs(callee.Def.Parameters, node.Arguments);
        var params1 = callee.Def.Parameters.Select(ReifyParameter);
        var settings1 = callee.Def.Settings.Select(ReifySetting);

        _env.ExitScope();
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
                    return Reify(Visit(param.DefaultValue));
                }
                // TODO make errors for settings and params different
                diagnostics.Error(node, $"No value passed for parameter {param.Name}");
                return new BaroNotConnectedLiteral { SourceSection = node.SourceSection };
            }

            return Reify(Visit(arg.Expression));
        }
        
        IBaroExpression ReifySetting(BaroParameter param)
        {
            var arg = argByParamName.GetValueOrDefault(param.Name.Name);
            if (arg is null)
            {
                if (param.DefaultValue is not null)
                {
                    return ReifyToStatic(Visit(param.DefaultValue));
                }
                diagnostics.Error(node, $"No value passed for setting {param.Name}");
                return new BaroStringLiteral("") { SourceSection = node.SourceSection};
            }

            return ReifyToStatic(Visit(arg.Expression));
        }
    }
    
    public static IBaroExpression ReifyToStatic(IValue value)
    {
        return value switch
        {
            BaroFloat baroFloat => new BaroFloatLiteral(baroFloat.Value) { SourceSection = baroFloat.Section },
            BaroInt baroInt => new BaroIntLiteral(baroInt.Value) { SourceSection = baroInt.Section },
            BaroString baroString => new BaroStringLiteral(baroString.Value) { SourceSection = baroString.Section },
            _ => throw new BaroCompilationException($"Cannot reify value {value} to static value")
        };
    }

    public static IBaroExpression Reify(IValue value)
    {
        return value switch
        {
            BaroDynamic baroDynamic => baroDynamic.Residual,
            BaroFloat baroFloat => MemCall(new BaroFloatLiteral(baroFloat.Value) { SourceSection = baroFloat.Section }),
            BaroInt baroInt => MemCall(new BaroIntLiteral(baroInt.Value) { SourceSection = baroInt.Section }),
            BaroNotConnected baroNotConnected => new BaroNotConnectedLiteral { SourceSection = baroNotConnected.Section},
            BaroString baroString => MemCall(new BaroStringLiteral(baroString.Value) { SourceSection = baroString.Section }),
            BaroStruct baroStruct => new BaroStructLiteral(
                baroStruct.Value.Select(f =>
                    new BaroStructLiteral.BaroStructLiteralField(
                        new BaroIdentifier(f.Key) { SourceSection = baroStruct.Section },
                        Reify(f.Value)
                    )
                ).ToList()) { SourceSection = baroStruct.Section },
            _ => throw new BaroCompilationException($"Cannot reify value {value}")
        };
    }

    private static BaroCall MemCall(IBaroExpression expr)
    {
        return new BaroCall(
            new BaroReference(new BaroIdentifier("Memory") { SourceSection = expr.SourceSection })
                { SourceSection = expr.SourceSection, Symbol = BuiltIns.ByName(Memory)?.Symbol! },
            [
                new BaroCallArgument(expr)
                    { SourceSection = expr.SourceSection }
            ],
            []
        ) { SourceSection = expr.SourceSection };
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
        return new BaroNotConnected(node.SourceSection);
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
            return new BaroNotConnected(node.SourceSection);
        }
    }

    public override IValue VisitBaroCallArgument(BaroCallArgument node)
    {
        throw new NotImplementedException();
    }

    public override IValue VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return new BaroString(node.Value, node.SourceSection);
    }

    public override IValue VisitBaroIntLiteral(BaroIntLiteral node)
    {
        return new BaroInt(node.Value, node.SourceSection);
    }

    public override IValue VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        return new BaroFloat(node.Value, node.SourceSection);
    }

    public override IValue VisitBaroStructLiteral(BaroStructLiteral node)
    {
        return new BaroStruct(node.Fields.ToDictionary(k => k.Name.Name, v => Visit(v.Value)), node.SourceSection);
    }

    public override IValue VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        return new BaroNotConnected(node.SourceSection);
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

    public override IValue VisitBaroReference(BaroReference node)
    {
        if (node.Symbol is BuiltInSymbol bs)
        {
            return new BaroBuiltin(bs.Owner);
        }
        return _env.Lookup(node.Symbol!) ?? throw new BaroCompilationException($"Unresolved reference {node.Name} at {node.SourceSection}");
    }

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
            BaroDynamic baroDynamic => r switch
            {
                BaroString baroString =>
                    _builtInCall(Concatenation, node.SourceSection,
                        baroDynamic.Residual,
                        new BaroStringLiteral(baroString.Value) { SourceSection = node.Right.SourceSection }
                    ),
                _ => null
            },
            BaroString baroString => r switch
            {
                BaroString baroStringRight => new BaroString(baroString.Value + baroStringRight.Value, node.SourceSection),
                BaroDynamic baroDynamic => _builtInCall(Concatenation, node.SourceSection,
                    new BaroStringLiteral(baroString.Value) { SourceSection = node.Left.SourceSection },
                    baroDynamic.Residual
                ),
                _ => null
            },
            _ => null
        });

    private BuiltIn _toBuiltIn(BinaryOp op) => op switch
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
    
    private IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, long> handleLong, 
        Func<double, double, double> handleDouble, 
        Func<IValue, IValue, IValue?> handleExtra)
    {
        return left switch
        {
            BaroDynamic leftDynamic => right switch
            {
                BaroDynamic rightDynamic =>
                    _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                        leftDynamic.Residual,
                        rightDynamic.Residual
                    ),
                BaroFloat rightFloat =>
                    _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                        leftDynamic.Residual,
                        new BaroFloatLiteral(rightFloat.Value) { SourceSection = node.Right.SourceSection }
                    ),
                BaroInt rightInt =>
                    _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                        leftDynamic.Residual,
                        new BaroIntLiteral(rightInt.Value) { SourceSection = node.Right.SourceSection }
                    ),
                _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
            },
            BaroFloat leftFloat => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftFloat.Value, rightFloat.Value), node.SourceSection),
                BaroInt rightInt => new BaroFloat(handleDouble(leftFloat.Value, rightInt.Value), node.SourceSection),
                BaroDynamic rightDynamic => _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                    new BaroFloatLiteral(leftFloat.Value) { SourceSection = node.Left.SourceSection },
                    rightDynamic.Residual
                ),
                _ => Error(node, "Unsupported operand types")
            },
            BaroInt leftInt => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftInt.Value, rightFloat.Value), node.SourceSection),
                BaroInt rightFloat => new BaroInt(handleLong(leftInt.Value, rightFloat.Value), node.SourceSection),
                BaroDynamic rightDynamic => _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                    new BaroIntLiteral(leftInt.Value) { SourceSection = node.Left.SourceSection },
                    rightDynamic.Residual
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