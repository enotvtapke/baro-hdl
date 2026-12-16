using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class BinOpEvaluator(DiagnosticsContainer diagnostics, ResidualBuilder residualBuilder)
{
    public IValue VisitBaroBinaryOp(IValue left, IValue right, BaroBinaryOp node)
    {
        if (left is BaroError) return left;
        if (right is BaroError) return right;
        return node.Op switch
        {
            BinaryOp.Add => Add(left, right, node),
            BinaryOp.Sub => Arithmetic(left, right, node, (l, r) => new BaroInt(l - r), (l, r) => new BaroFloat(l - r)),
            BinaryOp.Mul => Arithmetic(left, right, node, (l, r) => new BaroInt(l * r), (l, r) => new BaroFloat(l * r)),
            BinaryOp.Div => Arithmetic(left, right, node,
                (l, r) => DivisionByZero(node, r) ?? new BaroFloat((double)l / r),
                (l, r) => DivisionByZero(node, r) ?? new BaroFloat(l / r)
            ),
            BinaryOp.Mod => Arithmetic(left, right, node,
                (l, r) => DivisionByZero(node, r) ?? new BaroInt(l % r),
                (l, r) => DivisionByZero(node, r) ?? new BaroFloat(l % r)
            ),
            BinaryOp.And => Logic(left, right, node, (l, r) => l && r),
            BinaryOp.Or => Logic(left, right, node, (l, r) => l || r),
            BinaryOp.Xor => Logic(left, right, node, (l, r) => l != r),
            BinaryOp.Equal => Equality(left, right, node, expected: true),
            BinaryOp.NotEqual => Equality(left, right, node, expected: false),
            BinaryOp.Greater => Comparison(left, right, node, (l, r) => l > r, (l, r) => l > r),
            BinaryOp.GreaterEqual => Comparison(left, right, node, (l, r) => l > r, (l, r) => l >= r),
            BinaryOp.Less => Comparison(left, right, node, (l, r) => l < r, (l, r) => l > r),
            BinaryOp.LessEqual => Comparison(left, right, node, (l, r) => l <= r, (l, r) => l > r),
            _ => throw new ArgumentOutOfRangeException(nameof(node), node.Op, "Unknown binary operation")
        };
    }

    private IValue Add(IValue left, IValue right, BaroBinaryOp node) =>
        (left, right) switch
        {
            (BaroString l, BaroString r) => new BaroString(l.Value + r.Value),
            (BaroDynamic, BaroString) or (BaroString, BaroDynamic) => Residual(node, left, right),
            _ => Arithmetic(left, right, node, (l, r) => new BaroInt(l + r), (l, r) => new BaroFloat(l + r))
        };

    private IValue Arithmetic(
        IValue left,
        IValue right,
        BaroBinaryOp node,
        Func<long, long, IValue> onIntegers,
        Func<double, double, IValue> onNumbers
    ) =>
        (left, right) switch
        {
            (BaroInt l, BaroInt r) => onIntegers(l.Value, r.Value),
            (BaroFloat l, BaroFloat r) => onNumbers(l.Value, r.Value),
            (BaroFloat l, BaroInt r) => onNumbers(l.Value, r.Value),
            (BaroInt l, BaroFloat r) => onNumbers(l.Value, r.Value),
            _ when IsSignalWithNumbers(left, right) => Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };

    private IValue Comparison(IValue left, IValue right, BaroBinaryOp node, Func<double, double, bool> onIntegers, Func<double, double, bool> onNumbers) =>
        (left, right) switch
        {
            (BaroInt l, BaroInt r) => new BaroBool(onIntegers(l.Value, r.Value)),
            (BaroFloat l, BaroFloat r) => new BaroBool(onNumbers(l.Value, r.Value)),
            (BaroFloat l, BaroInt r) => new BaroBool(onNumbers(l.Value, r.Value)),
            (BaroInt l, BaroFloat r) => new BaroBool(onNumbers(l.Value, r.Value)),
            _ when IsSignalWithNumbers(left, right) => Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };
    private IValue Logic(IValue left, IValue right, BaroBinaryOp node, Func<bool, bool, bool> onBooleans) =>
        (left, right) switch
        {
            (BaroBool l, BaroBool r) => new BaroBool(onBooleans(l.Value, r.Value)),
            (BaroDynamic, BaroDynamic or BaroBool) or (BaroBool, BaroDynamic) => Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };
    
    private IValue Equality(IValue left, IValue right, BaroBinaryOp node, bool expected)
    {
        return (left, right) switch
        {
            (BaroString l, BaroString r) => new BaroBool(l.Value == r.Value == expected),
            (BaroBool l, BaroBool r) => new BaroBool(l.Value == r.Value == expected),
            (BaroInt l, BaroInt r) => new BaroBool(l.Value == r.Value == expected),
            (BaroFloat l, BaroFloat r) => new BaroBool(CompareFloats(l.Value, r.Value) == expected),
            (BaroDynamic, _) or (_, BaroDynamic) => Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };
        
        bool CompareFloats(double l, double r)
        {
            diagnostics.Warning(node,
                "Equality comparison of floating point numbers. Possible loss of precision while rounding values"
            );
            // ReSharper disable once CompareOfFloatsByEqualityOperator
            return l == r;
        }
    }

    private static bool IsSignalWithNumbers(IValue left, IValue right) =>
        (left, right) is (BaroDynamic, BaroDynamic or BaroInt or BaroFloat) or (BaroInt or BaroFloat, BaroDynamic);

    private IValue? DivisionByZero(BaroBinaryOp node, double divisor) =>
        divisor == 0 ? diagnostics.ErrorValue(node, "Division by zero") : null;

    // TODO add operand types in error message
    private BaroError UnsupportedOperands(BaroBinaryOp node) => diagnostics.ErrorValue(node, "Unsupported operand types");

    private BaroDynamic Residual(BaroBinaryOp node, IValue left, IValue right) =>
        new(node with
        {
            Left = residualBuilder.Materialize(left, node.Left.SourceSection),
            Right = residualBuilder.Materialize(right, node.Right.SourceSection)
        });
}
