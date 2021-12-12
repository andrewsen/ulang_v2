using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class Terminal : IExpressionNode
    {
        public int ChildCount => 0;

        public Token Token { get; init; }

        public Terminal(Token token) {
            Token = token;
        }
    }
}