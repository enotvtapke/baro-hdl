using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class UnaryOpEvaluator(DiagnosticsContainer diagnostics, ResidualBuilder residualBuilder)
{
    public IValue VisitBaroUnaryOp(IValue operand, BaroUnaryOp node) =>
        (node.Op, operand) switch
        {
            (_, BaroError) => operand,
            (UnaryOp.Not, BaroBool value) => new BaroBool(!value.Value),
            (UnaryOp.Minus, BaroInt value) => new BaroInt(-value.Value),
            (UnaryOp.Minus, BaroFloat value) => new BaroFloat(-value.Value),
            (UnaryOp.Plus, BaroInt or BaroFloat or BaroDynamic) => operand,
            (UnaryOp.Not or UnaryOp.Minus, BaroDynamic) => Residual(node, operand),
            _ => diagnostics.ErrorValue(node, "Unsupported operand type")
        };

    private BaroDynamic Residual(BaroUnaryOp node, IValue operand) =>
        new(node with { Operand = residualBuilder.Materialize(operand, node.Operand.SourceSection) });
}
