using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public interface IExpression
    {
        public SourcePosition Position { get; }
    }
}
