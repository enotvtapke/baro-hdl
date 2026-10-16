using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.Checks;

public class NoRecursionChecker(
    DiagnosticsContainer diagnostics
)
{
    private class MacroCallsFinder(DiagnosticsContainer diagnostics) : BaroTransformer
    {
        internal readonly List<(BaroCall, MacroSymbol)> Calls = [];

        public override BaroNode VisitBaroCall(BaroCall node)
        {
            if (node.Callee is BaroReference { Symbol: MacroSymbol symbol })
            {
                Calls.Add((node, symbol));
            }
            else if (node.Callee is BaroReference { Symbol: BuiltInSymbol })
            {
            }
            else
            {
                // TODO Remove when indirect calls (via macro refs) will be supported
                diagnostics.Error(node.Callee, "Expression is not callable");
            }

            return base.VisitBaroCall(node);
        }
    }

    public void Check(MacroSymbol entry)
    {
        CheckInternal(entry, null, []);
    }

    private void CheckInternal(MacroSymbol entry, BaroCall? entryCall, Stack<MacroSymbol> callStack)
    {
        if (callStack.Any(a => a.Id == entry.Id))
        {
            var importsChain = callStack.Reverse().SkipWhile(p => p.Id != entry.Id).Select(d => d.Owner.SourceSection);
            diagnostics.Error(
                entryCall is null ? entry.Owner : entryCall,
                $"Circular macro call detected, macros cannot be recursive:\n{string.Join(" -> ", importsChain)} -> {entry.Owner.SourceSection}"
            );
            return;
        }

        callStack.Push(entry);

        foreach (var (call, symbol) in ExtractMacroCalls(entry.Owner))
        {
            CheckInternal(symbol, call, callStack);
        }

        callStack.Pop();
    }

    private IEnumerable<(BaroCall, MacroSymbol)> ExtractMacroCalls(BaroMacroDefinition entry)
    {
        var macroCallsFinder = new MacroCallsFinder(diagnostics);
        macroCallsFinder.VisitBaroMacroDefinition(entry);
        return macroCallsFinder.Calls;
    }
}