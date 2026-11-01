using Compiler.Diagnostics;
using Compiler.Ir;
using Compiler.Lowerings.NameResolution;
using Compiler.Support;
using static Compiler.Lowerings.NameResolution.BuiltIn;
using static Compiler.Lowerings.PartialEvaluation.InterpreterUtils;


namespace Compiler.Lowerings.PartialEvaluation;

public class BinaryOpInterpreter(DiagnosticsContainer diagnostics)
{
    private IValue Error(IBaroNode node, string msg)
    {
        diagnostics.Error(node, msg);
        return new BaroNotConnected();
    }
    
    internal IValue Add(IValue left, IValue right, BaroBinaryOp node) =>
        VisitArithmeticBinaryOperation(left, right, node, (l, r) => l + r, (l, r) => l + r, (l, r) => l switch
        {
            BaroDynamic => r switch
            {
                BaroString =>
                    BuiltInCall(Concatenation, node.SourceSection, Lift(l, node.Left.SourceSection), Lift(r, node.Right.SourceSection)
                    ),
                _ => null
            },
            BaroString baroString => r switch
            {
                BaroString baroStringRight => new BaroString(baroString.Value + baroStringRight.Value),
                BaroDynamic => BuiltInCall(Concatenation, node.SourceSection, Lift(l, node.Left.SourceSection), Lift(r, node.Right.SourceSection)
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

    internal IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, long> handleLong,
        Func<double, double, double> handleDouble) =>
        VisitArithmeticBinaryOperation(left, right, node, handleLong, handleDouble, (_, _) => null);
    
    internal IValue VisitArithmeticBinaryOperation(IValue left, IValue right, BaroBinaryOp node,
        Func<long, long, long> handleLong, 
        Func<double, double, double> handleDouble, 
        Func<IValue, IValue, IValue?> handleExtra)
    {
        return left switch
        {
            BaroDynamic => right switch
            {
                BaroDynamic or BaroFloat or BaroInt =>
                    BuiltInCall(ToBuiltIn(node.Op), node.SourceSection, Lift(left, node.Left.SourceSection), Lift(right, node.Right.SourceSection)
                    ),
                // TODO add operand types in error message
                _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
            },
            BaroFloat leftFloat => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftFloat.Value, rightFloat.Value)),
                BaroInt rightInt => new BaroFloat(handleDouble(leftFloat.Value, rightInt.Value)),
                BaroDynamic => BuiltInCall(ToBuiltIn(node.Op), node.SourceSection, Lift(left, node.Left.SourceSection), Lift(right, node.Right.SourceSection)
                ),
                _ => Error(node, "Unsupported operand types")
            },
            BaroInt leftInt => right switch
            {
                BaroFloat rightFloat => new BaroFloat(handleDouble(leftInt.Value, rightFloat.Value)),
                BaroInt baroInt => new BaroInt(handleLong(leftInt.Value, baroInt.Value)),
                BaroDynamic => BuiltInCall(ToBuiltIn(node.Op), node.SourceSection, Lift(left, node.Left.SourceSection), Lift(right, node.Right.SourceSection)
                ),
                _ => Error(node, "Unsupported operand types")
            },
            _ => handleExtra(left, right) ?? Error(node, "Unsupported operand types")
        };
    }
}