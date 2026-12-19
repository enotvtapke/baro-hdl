using Antlr4.Runtime;
using Compiler.Diagnostics;
using Compiler.Source;

namespace Compiler.Parser;

public sealed class DiagnosticsErrorListener(DiagnosticsContainer diagnostics, SourceModule sourceModule)
    : IAntlrErrorListener<int>, IAntlrErrorListener<IToken>
{
    public int ErrorCount { get; private set; }

    public void SyntaxError(
        TextWriter output, IRecognizer recognizer, int offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e
    )
    {
        var lexer = (Lexer)recognizer;
        Report(line, charPositionInLine, lexer.TokenStartCharIndex, lexer.CharIndex, msg);
    }

    public void SyntaxError(
        TextWriter output, IRecognizer recognizer, IToken offendingSymbol,
        int line, int charPositionInLine, string msg, RecognitionException e
    )
    {
        Report(line, charPositionInLine, offendingSymbol.StartIndex, offendingSymbol.StopIndex, msg);
    }

    private void Report(int line, int column, int startOffset, int endOffset, string msg)
    {
        ErrorCount++;
        diagnostics.Error(new SourceSection(line, column, startOffset, endOffset, sourceModule), msg);
    }
}
