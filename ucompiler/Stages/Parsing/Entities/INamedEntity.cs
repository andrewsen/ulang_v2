using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface INamedEntity
    {
        AttributeList AttributeList { get; }

        Token Name { get; }

        TypeInfo TypeInfo { get; }

        IType Type { get; }

        SourcePosition DeclarationPosition { get; }
    }
}
