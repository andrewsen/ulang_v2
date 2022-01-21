using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Statements
{
    public interface ILoop
    {
        public Expression Condition { get; }

        public IExpression Body { get; }
    }
}
