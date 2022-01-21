using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Statements
{
    public class For : ILoop, IExpression
    {
        public CodeBlock Parent { get; }
        public CodeBlock Scope { get; }

        public SourcePosition Position { get; }

        public IExpression InitExpression { get; set; }

        public Expression Condition { get; set; }
        public Expression Iteration { get; set; }

        public IExpression Body { get; set; }
        public IExpression ElsePart { get; set; }

        public For(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
            Scope = new CodeBlock(position, parent);
        }
    }
}
