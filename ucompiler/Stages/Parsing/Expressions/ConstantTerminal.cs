using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class ConstantTerminal : Terminal
    {
        public ConstantTerminal(Token token) : base(token)
        {
            Type = new PrimaryType(Token.ConstType);
        }
    }
}