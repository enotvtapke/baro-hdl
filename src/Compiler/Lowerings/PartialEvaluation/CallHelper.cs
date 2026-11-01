using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class CallHelper(DiagnosticsContainer diagnostics)
{
    internal Dictionary<string, BaroCallArgument> ResolveArgs(List<BaroParameter> param, List<BaroCallArgument> args)
    {
        Dictionary<string, BaroCallArgument> res = [];
        var lastPositionalArgIndex = args.FindLastIndex(a => a.Name is null);
        for (int i = 0; i < lastPositionalArgIndex + 1; i++)
        {
            if (args[i].Name is not null && param[i].Name.Name != args[i].Name!.Name)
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

    internal IBaroExpression? BoundExpression(BaroCall call, string kind, BaroParameter param,
        Dictionary<string, BaroCallArgument> argByParamName)
    {
        var expr = argByParamName.GetValueOrDefault(param.Name.Name)?.Expression ?? param.DefaultValue;
        if (expr is null) diagnostics.Error(call, $"No value passed for {kind} {param.Name}");
        return expr;
    }
}