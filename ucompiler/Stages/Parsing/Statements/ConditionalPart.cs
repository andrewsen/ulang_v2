using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Statements
{
    public class ConditionalPart
    {
        public Expression Condition { get; set; }

        public IExpression Body { get; set; }

        public SourcePosition Position { get; }

        public ConditionalPart(SourcePosition position)
        {
            Position = position;
        }
    }
}
