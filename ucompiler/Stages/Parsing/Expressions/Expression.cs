using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class Expression : IExpression
    {
        public IExpressionNode RootNode { get; }
        public SourcePosition Position { get; }

        public Expression(SourcePosition position)
        {
            Position = position;
        }
        public Expression(IExpressionNode root, SourcePosition position)
        {
            RootNode = root;
            Position = position;
        }
    }
}
