using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Parsing.Expressions
{
    public class TypeNode : IExpressionNode
    {
        public int ChildCount => 0;

        public TypeInfo TypeInfo { get; init; }

        public TypeNode(TypeInfo info)
        {
            TypeInfo = info;
        }
    }
}