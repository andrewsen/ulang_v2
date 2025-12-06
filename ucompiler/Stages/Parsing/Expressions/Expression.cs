using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class Expression : IExpression
    {
        public IExpressionNode RootNode { get; set; }
        public SourcePosition Position { get; }

        public IType Type => RootNode.Type;

        public bool DiscardResult { get; set; }

        public static readonly Expression Empty = new(SourcePosition.None);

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
