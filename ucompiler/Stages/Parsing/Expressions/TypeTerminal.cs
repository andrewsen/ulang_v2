using System.Linq;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class TypeTerminal : Terminal
    {
        public TypeInfo TypeInfo { get; }
     
        // TODO: Handle class path properly
        public TypeTerminal(TypeInfo typeInfo) : base(typeInfo.ClassPath.Last())
        {
            TypeInfo = typeInfo;
        }

        //public TypeTerminal(Token token, IType type) : base(token)
        //{
        //    Type = type;
        //}
    }
}