namespace Compiler;

public class BaroCompiler
{
    public static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.Write("Path to .baro file is not specified");
            return;
        }

        new BaroDriver().Run(args[0]);
    }
}