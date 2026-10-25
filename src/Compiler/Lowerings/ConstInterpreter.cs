using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Source;
using Compiler.Support;
using static Compiler.Lowerings.NameResolution.BuiltIn;

namespace Compiler.Lowerings;

public interface Value;

record BaroInt(long Value) : Value;
record BaroFloat(double Value) : Value;
record BaroString(string Value) : Value;
record BaroStruct(Dictionary<string, Value> Value) : Value;
record BaroClosure(BaroMacroDefinition Def, Env.Scope? Scope) : Value;
record BaroBuiltin(BaroBuiltInDefinition Def) : Value;

record BaroDynamic(IBaroExpression Residual) : Value;

public class Env
{
    public class Scope(Scope? parent)
    {
        public IReadOnlyDictionary<long, Value> Definitions => _definitions;

        private readonly Dictionary<long, Value> _definitions = new();
        public Scope? Parent => parent;

        public Value? Lookup(Symbol symbol) => _definitions.TryGetValue(symbol.Id, out var s) ? s : parent?.Lookup(symbol);

        public Value? LookupLocal(Symbol symbol) => _definitions.GetValueOrDefault(symbol.Id);

        public Value? Define(Symbol symbol, Value value)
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
    
    public Value? Define(Symbol symbol, Value value)
    {
        if (CurrentScope == null) throw new BaroCompilationException("Cannot declare name in top level scope");
        return CurrentScope.Define(symbol, value);
    }

    public Value? Lookup(Symbol symbol) => CurrentScope?.Lookup(symbol);

    public Value? LookupLocal(Symbol symbol) => CurrentScope?.LookupLocal(symbol);
}

public class ConstInterpreter(DiagnosticsContainer diagnostics, SymbolFactory symbols): BaroVisitor<Value>
{
    private readonly Env _env = new Env();


    public override Value VisitBaroModule(BaroModule node)
    {
        throw new NotImplementedException();
    }

    public override Value VisitBaroImport(BaroImport node)
    {
        return Unit;
    }

    public override Value VisitBaroMacroDefinition(BaroMacroDefinition node)
    {
        _env.Define(node.Symbol!, new BaroClosure(node, _env.CurrentScope));
        return Unit;
    }

    private static BaroStruct Unit => new([]);

    private Value Error(IBaroNode node, string msg)
    {
        diagnostics.Error(node, msg);
        return Unit;
    }

    public override Value VisitBaroBuiltInDefinition(BaroBuiltInDefinition node)
    {
        _env.Define(node.Symbol!, new BaroBuiltin(node));
        return Unit;
    }

    public override Value VisitBaroConstDefinition(BaroConstDefinition node)
    {
        _env.Define(node.Symbol!, Visit(node.Value));
        return Unit;
    }

    public override Value VisitBaroParameter(BaroParameter node)
    {
        return Unit;
    }

    public override Value VisitBaroBlock(BaroBlock node)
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

    public override Value VisitBaroDefineVarStatement(BaroDefineVarStatement node)
    {
        _env.Define(node.Symbol!, Visit(node.Value));
        return Unit;
    }

    public override Value VisitBaroExprStatement(BaroExprStatement node)
    {
        return Visit(node.Expr);
    }

    public override Value VisitBaroCall(BaroCall node)
    {
        var callee = Visit(node.Callee);
        // TODO handle builtins
        if (callee is not BaroClosure c)
        {
            diagnostics.Error(node, "Value is not callable");
            return Unit;
        }
        Value findValueForParam(BaroParameter param, List<BaroCallArgument> args)
        {
            // TODO complete
            throw new BaroCompilationException();
        }

        var old = _env.CurrentScope;
        _env.CurrentScope = c.Scope;
        _env.EnterScope();
        foreach (var param in c.Def.Parameters)
        {
            _env.Define(param.Symbol!, findValueForParam(param, node.Arguments));
        }
        foreach (var setting in c.Def.Settings)
        {
            _env.Define(setting.Symbol!, findValueForParam(setting, node.Settings));
        }

        var r = Visit(c.Def.Body);
        _env.ExitScope();
        _env.CurrentScope = old;
        return r;
    }

    public override Value VisitBaroCallArgument(BaroCallArgument node)
    {
        throw new NotImplementedException();
    }

    public override Value VisitBaroStringLiteral(BaroStringLiteral node)
    {
        return new BaroString(node.Value);
    }

    public override Value VisitBaroIntLiteral(BaroIntLiteral node)
    {
        return new BaroInt(node.Value);
    }

    public override Value VisitBaroFloatLiteral(BaroFloatLiteral node)
    {
        return new BaroFloat(node.Value);
    }

    public override Value VisitBaroStructLiteral(BaroStructLiteral node)
    {
        return new BaroStruct(node.Fields.ToDictionary(k => k.Name.Name, v => Visit(v.Value)));
    }

    public override Value VisitBaroNotConnectedLiteral(BaroNotConnectedLiteral node)
    {
        throw new NotImplementedException();
    }

    public override Value VisitBaroMemberAccess(BaroMemberAccess node)
    {
        var r = Visit(node.Target);
        if (r is not BaroStruct s)
            throw new BaroCompilationException(
                $"Member access on not struct target value '{r}' at {node.SourceSection}");
        return s.Value[node.MemberName.Name];
    }

    public override Value VisitBaroWireMerge(BaroWireMerge node)
    {
        throw new NotImplementedException();
    }

    public override Value VisitBaroReference(BaroReference node)
    {
        return _env.Lookup(node.Symbol!) ?? throw new BaroCompilationException($"Unresolved reference at {node.SourceSection}");
    }

    public override Value VisitBaroBinaryOp(BaroBinaryOp node)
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

    private Value Add(Value left, Value right, BaroBinaryOp node) =>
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
                BaroString baroStringRight => new BaroString(baroString.Value + baroStringRight.Value),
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

    private Value VisitArithmeticBinaryOperation(Value left, Value right, BaroBinaryOp node,
        Func<long, long, long> handleLong,
        Func<double, double, double> handleDouble) =>
        VisitArithmeticBinaryOperation(left, right, node, handleLong, handleDouble, (_, _) => null);
    
    private Value VisitArithmeticBinaryOperation(Value left, Value right, BaroBinaryOp node,
        Func<long, long, long> handleLong, 
        Func<double, double, double> handleDouble, 
        Func<Value, Value, Value?> handleExtra)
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
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftFloat.Value, rightFloat.Value)),
                BaroInt rightInt => new BaroFloat(handleDouble(leftFloat.Value, rightInt.Value)),
                BaroDynamic rightDynamic => _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                    new BaroFloatLiteral(leftFloat.Value) { SourceSection = node.Left.SourceSection },
                    rightDynamic.Residual
                ),
                _ => Error(node, "Unsupported operand types")
            },
            BaroInt leftInt => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftInt.Value, rightFloat.Value)),
                BaroInt rightFloat => new BaroInt(handleLong(leftInt.Value, rightFloat.Value)),
                BaroDynamic rightDynamic => _builtInCall(_toBuiltIn(node.Op), node.SourceSection,
                    new BaroIntLiteral(leftInt.Value) { SourceSection = node.Left.SourceSection },
                    rightDynamic.Residual
                ),
                _ => Error(node, "Unsupported operand types")
            },
            _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
        };
    }
    
    private Value _builtInCall(BuiltIn name, SourceSection section, params IBaroExpression[] args) => 
        _builtInCall(name, section, args, []);

    private Value _builtInCall(BuiltIn name, SourceSection section, IBaroExpression[] args, IBaroExpression[] settings) =>
        new BaroDynamic(
            new BaroCall(
                new BaroReference(new BaroIdentifier(name.ToString()) { SourceSection = section })
                    { SourceSection = section, Symbol = BuiltIns.ByName(name)?.Symbol! },
                settings.Select(s => new BaroCallArgument(s) { SourceSection = s.SourceSection}).ToList(),
                args.Select(a => new BaroCallArgument(a) { SourceSection = a.SourceSection }).ToList()
            ) { SourceSection = section }
        );

    public override Value VisitBaroUnaryOp(BaroUnaryOp node)
    {
        throw new NotImplementedException();
    }

    public override Value VisitBaroIdentifier(BaroIdentifier node)
    {
        throw new NotImplementedException();
    }
}