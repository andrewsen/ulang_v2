using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class StringConstantTerminal(Token token, int index) : ConstantTerminal(token)
    {
        public readonly int Index = index;
    }
}