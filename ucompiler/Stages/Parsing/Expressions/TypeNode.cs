using System.Linq;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    // public class TypeNode : IExpressionNode
    // {
    //     public int ChildCount => 0;

    //     public TypeInfo TypeInfo { get; init; }

    //     public IType Type { get; set; }

    //     public Token Token => TypeInfo.ClassPath.Last();

    //     public TypeNode(TypeInfo info)
    //     {
    //         TypeInfo = info;
    //     }
    // }

    public class VoidNode : IExpressionNode
    {
        public int ChildCount => 0;

        public IType Type { get; set; }

        public Token Token => Token.Empty;
    }
}