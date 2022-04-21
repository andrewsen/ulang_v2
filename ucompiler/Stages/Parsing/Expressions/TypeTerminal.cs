using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class TypeTerminal : Terminal
    {
        public TypeTerminal(Token token, IType type) : base(token)
        {
            Type = type;
        }
    }
}