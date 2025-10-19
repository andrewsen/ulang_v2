using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Statements
{
    public class Break : IExpression
    {
        public SourcePosition Position { get; }
        public ILoop ParentLoop { get; set; }

        public Break(SourcePosition position)
        {
            Position = position;
        }
    }
}
