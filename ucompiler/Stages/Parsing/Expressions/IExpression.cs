using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public interface IExpression
    {
        public SourcePosition Position { get; }
    }
}
