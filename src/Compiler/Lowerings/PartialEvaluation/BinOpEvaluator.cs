using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class BinOpEvaluator(DiagnosticsContainer diagnostics, ResidualBuilder residualBuilder)
{
    public IValue VisitBaroBinaryOp(IValue left, IValue right, BaroBinaryOp node)
    {
        if (left is BaroError) return left;
        if (right is BaroError) return right;
        // TODO complete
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
            _ => diagnostics.ErrorValue(node, $"Unsupported binary operation '{node.Op}'")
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
            _ when AsNumber(left) is { } l && AsNumber(right) is { } r => onNumbers(l, r),
            (BaroDynamic, BaroDynamic or BaroInt or BaroFloat) or (BaroInt or BaroFloat, BaroDynamic) =>
                Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };

    private IValue Logic(IValue left, IValue right, BaroBinaryOp node, Func<bool, bool, bool> onBooleans) =>
        (left, right) switch
        {
            (BaroBool l, BaroBool r) => new BaroBool(onBooleans(l.Value, r.Value)),
            (BaroDynamic, BaroDynamic or BaroBool) or (BaroBool, BaroDynamic) => Residual(node, left, right),
            _ => UnsupportedOperands(node)
        };

    private static double? AsNumber(IValue value) =>
        value switch
        {
            BaroInt integer => integer.Value,
            BaroFloat number => number.Value,
            _ => null
        };

    private IValue? DivisionByZero(BaroBinaryOp node, double divisor) =>
        divisor == 0 ? diagnostics.ErrorValue(node, "Division by zero") : null;

    // TODO add operand types in error message
    private IValue UnsupportedOperands(BaroBinaryOp node) => diagnostics.ErrorValue(node, "Unsupported operand types");

    private BaroDynamic Residual(BaroBinaryOp node, IValue left, IValue right) =>
        new(node with
        {
            Left = residualBuilder.Materialize(left, node.Left.SourceSection),
            Right = residualBuilder.Materialize(right, node.Right.SourceSection)
        });
}
