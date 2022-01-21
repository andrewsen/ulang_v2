using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Statements
{
    public class Return : IExpression
    {
        public CodeBlock Parent { get; }

        public Expression Expression { get; init; }

        public SourcePosition Position { get; }

        public Return(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }
}
