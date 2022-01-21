using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Statements
{
    public class DoWhile : ILoop, IExpression
    {
        public CodeBlock Parent { get; }

        public SourcePosition Position { get; }

        public Expression Condition { get; set; }

        public IExpression Body { get; set; }

        public DoWhile(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }
}
