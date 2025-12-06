using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public interface IExpressionNode
    {
        int ChildCount { get; }

        IType Type { get; set; }

        Token Token { get; }
        bool DiscardResult { get; set; }
    }
}