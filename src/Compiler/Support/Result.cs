using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Compiler.Support;

public abstract record Result<T>
{
    public TR Either<TR>(Func<Exception, TR> onFail, Func<T, TR> onSuccess)
    {
        return this switch
        {
            Fail<T> l => onFail(l.Value),
            Success<T> r => onSuccess(r.Value),
            _ => throw new UnreachableException()
        };
    }
    
    public void Either(Action<Exception> onFail, Action<T> onSuccess)
    {
        switch (this)
        {
            case Fail<T> l: onFail(l.Value); break;
            case Success<T> r: onSuccess(r.Value); break;
            default: throw new UnreachableException();
        }
    }
    
    public bool TryGetValue([MaybeNullWhen(false)] out T value, [MaybeNullWhen(true)] out Exception error)
    {
        switch (this)
        {
            case Success<T> s:
                value = s.Value;
                error = null;
                return true;
            case Fail<T> f:
                value = default;
                error = f.Value;
                return false;
            default:
                throw new UnreachableException();
        }
    }
}

public sealed record Fail<T>(Exception Value) : Result<T>;

public sealed record Success<T>(T Value) : Result<T>;