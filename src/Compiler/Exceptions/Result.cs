using System.Diagnostics;

namespace Compiler.Exceptions;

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
}

public sealed record Fail<T>(Exception Value) : Result<T>;

public sealed record Success<T>(T Value) : Result<T>;