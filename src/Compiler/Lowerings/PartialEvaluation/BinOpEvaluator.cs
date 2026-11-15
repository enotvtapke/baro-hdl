using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class BinOpEvaluator(DiagnosticsContainer diagnostics, ResidualBuilder residualBuilder)
{
    public IValue VisitBaroBinaryOp(IValue left, IValue right, BaroBinaryOp node)
    {
        // TODO complete
        return node.Op switch
        {
            BinaryOp.Add => Add(left, right, node),
            BinaryOp.Sub => VisitArithmeticBinaryOperation(left, right, node,
                (l, r) => new BaroInt(l - r), (l, r) => new BaroFloat(l - r)
            ),
            BinaryOp.Mul => VisitArithmeticBinaryOperation(left, right, node,
                (l, r) => new BaroInt(l * r), (l, r) => new BaroFloat(l * r)
            ),
            BinaryOp.Div => VisitArithmeticBinaryOperation(left, right, node,
                (l, r) => CheckZero(node, r) ?? new BaroFloat(Convert.ToDouble(l) / r),
                (l, r) => CheckZero(node, r) ?? new BaroFloat(l / r)
            ),
            BinaryOp.Mod => VisitArithmeticBinaryOperation(left, right, node,
                (l, r) => CheckZero(node, r) ?? new BaroInt(l % r),
                (l, r) => CheckZero(node, r) ?? new BaroFloat(Convert.ToDouble(l) % r)
            ),
            // BinaryOp.And => expr,
            // BinaryOp.Or => expr,
            // BinaryOp.Xor => expr,
            // BinaryOp.Greater => expr,
            // BinaryOp.GreaterEqual => expr,
            // BinaryOp.Less => expr,
            // BinaryOp.LessEqual => expr,
            // BinaryOp.Equal => expr,
            // BinaryOp.NotEqual => expr,
            _ => diagnostics.ErrorValue(node, $"Unsupported binary operation '{node.Op}'")
        };
    }

    private IValue? CheckZero(BaroBinaryOp node, double r)
    {
        if (r != 0) return null;
        return diagnostics.ErrorValue(node, "Division by zero");
    }
    
    private IValue Add(IValue left, IValue right, BaroBinaryOp node) =>
        VisitArithmeticBinaryOperation(left, right, node, (l, r) => new BaroInt(l + r), (l, r) => new BaroFloat(l + r), (l, r) => l switch
        {
            BaroDynamic => r switch
            {
                BaroString => Update(node, l, r),
                _ => null
            },
            BaroString baroString => r switch
            {
                BaroString baroStringRight => new BaroString(baroString.Value + baroStringRight.Value),
                BaroDynamic => Update(node, l, r),
                _ => null
            },
            _ => null
        });

    private IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, IValue> handleLong,
        Func<double, double, IValue> handleDouble) =>
        VisitArithmeticBinaryOperation(left, right, node, handleLong, handleDouble, (_, _) => null);

    private IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, IValue> handleLong,
        Func<double, double, IValue> handleDouble,
        Func<IValue, IValue, IValue?> handleExtra)
    {
        if (left is BaroError) return left;
        if (right is BaroError) return right;
        return left switch
        {
            BaroDynamic => right switch
            {
                BaroDynamic or BaroFloat or BaroInt => Update(node, left, right),
                // TODO add operand types in error message
                _ => handleExtra(left, right) ?? diagnostics.ErrorValue(node, "Unsupported operand types")
            },
            BaroFloat leftFloat => right switch
            {
                BaroFloat rightFloat => handleDouble(leftFloat.Value, rightFloat.Value),
                BaroInt rightInt => handleDouble(leftFloat.Value, rightInt.Value),
                BaroDynamic => Update(node, left, right),
                _ => diagnostics.ErrorValue(node, "Unsupported operand types")
            },
            BaroInt leftInt => right switch
            {
                BaroFloat rightFloat => handleDouble(leftInt.Value, rightFloat.Value),
                BaroInt baroInt => handleLong(leftInt.Value, baroInt.Value),
                BaroDynamic => Update(node, left, right),
                _ => diagnostics.ErrorValue(node, "Unsupported operand types")
            },
            _ => handleExtra(left, right) ?? diagnostics.ErrorValue(node, "Unsupported operand types")
        };
    }

    private BaroDynamic Update(BaroBinaryOp node, IValue l, IValue r)
    {
        return new BaroDynamic(node with
        {
            Left = residualBuilder.Materialize(l, node.Left.SourceSection), Right = residualBuilder.Materialize(r, node.Right.SourceSection)
        });
    }
}