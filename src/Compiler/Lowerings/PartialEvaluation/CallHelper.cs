using Compiler.Diagnostics;
using Compiler.Ir;

namespace Compiler.Lowerings.PartialEvaluation;

public class CallHelper(DiagnosticsContainer diagnostics)
{
    internal Dictionary<string, BaroCallArgument> ResolveArgs(
        BaroIdentifier callee,
        string kind,
        List<BaroParameter> parameters,
        List<BaroCallArgument> args
    )
    {
        Dictionary<string, BaroCallArgument> argByParamName = [];
        var positionalArgsCount = args.FindLastIndex(a => a.Name is null) + 1;
        for (var i = 0; i < positionalArgsCount; i++)
        {
            if (i >= parameters.Count)
            {
                diagnostics.Error(
                    args[i],
                    $"Too many positional arguments: {callee} takes {Count(parameters.Count, kind)} " +
                    $"but {positionalArgsCount} {(positionalArgsCount == 1 ? "was" : "were")} passed"
                );
                break;
            }

            var param = parameters[i];
            if (args[i].Name is { } name && param.Name.Name != name.Name)
            {
                diagnostics.Error(args[i],
                    "Mixing named and positional arguments is not allowed " +
                    "unless the order of the arguments matches the order of the parameters");
                continue;
            }

            Bind(kind, param.Name.Name, args[i], argByParamName);
        }

        for (var i = positionalArgsCount; i < args.Count; i++)
        {
            var name = args[i].Name!;
            if (parameters.All(p => p.Name.Name != name.Name))
            {
                var accepted = parameters.Count == 0
                    ? $"no {kind}s"
                    : string.Join(", ", parameters.Select(p => p.Name));
                diagnostics.Error(name, $"Unknown {kind} {name}: macro {callee} takes {accepted}");
                continue;
            }

            Bind(kind, name.Name, args[i], argByParamName);
        }

        return argByParamName;
    }

    private void Bind(
        string kind,
        string paramName,
        BaroCallArgument arg,
        Dictionary<string, BaroCallArgument> argByParamName
    )
    {
        if (argByParamName.TryGetValue(paramName, out var previous))
        {
            diagnostics.Error(arg, $"Argument for {kind} '{paramName}' is already passed at {previous.SourceSection}");
            return;
        }

        argByParamName[paramName] = arg;
    }

    private static string Count(int n, string noun) => $"{n} {noun}{(n == 1 ? "" : "s")}";

    internal IBaroExpression? BoundExpression(BaroCall call, string kind, BaroParameter param,
        Dictionary<string, BaroCallArgument> argByParamName)
    {
        var expr = argByParamName.GetValueOrDefault(param.Name.Name)?.Expression ?? param.DefaultValue;
        if (expr is null) diagnostics.Error(call, $"No value passed for {kind} {param.Name}");
        return expr;
    }
}
