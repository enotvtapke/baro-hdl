namespace Compiler.Support;

public class BaroCompilationException : Exception
{
    public BaroCompilationException()
    {
    }

    public BaroCompilationException(string message) : base(message)
    {
    }

    public BaroCompilationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}