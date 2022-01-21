using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Statements
{
    public class While : ILoop, IExpression
    {
        public CodeBlock Parent { get; }

        public Expression Condition { get; set; }
        public IExpression Body { get; set; }

        public SourcePosition Position { get; }

        public IExpression ElsePart { get; set; }

        public While(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }
}
