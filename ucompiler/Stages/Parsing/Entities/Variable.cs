using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class Variable : INamedEntity
    {
        public int Index { get; set; }
        public bool IsAssigned { get; set; }
        public bool IsUsed { get; set; }
        public bool IsConst { get; set; }

        public AttributeList AttributeList { get; set; } = new();

        public Token Name { get; set; }

        public TypeInfo TypeInfo { get; set; }

        public IType Type { get; set; }

        public Method Method { get; set; }

        public Expression InitExpression { get; set; }

        public SourcePosition DeclarationPosition { get; set; }

        public Variable(SourcePosition position)
        {
            DeclarationPosition = position;
            IsAssigned = false;
            IsUsed = false;
        }

        public Variable(SourcePosition position, TypeInfo type, Token name)
        {
            DeclarationPosition = position;
            IsAssigned = false;
            IsUsed = false;
            TypeInfo = type;
            Name = name;
        }

        public static bool operator !=(Variable v1, Variable v2) => !(v1 == v2);

        public static bool operator ==(Variable v1, Variable v2)
        {
            if (v1.Name != v2.Name)
                return false;
            return v1.TypeInfo.Equals(v2.TypeInfo);
        }
    }
}
