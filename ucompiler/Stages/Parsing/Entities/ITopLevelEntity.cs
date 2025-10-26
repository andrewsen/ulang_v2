using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface ITopLevelEntity
    {
        Token Name { get; }
        SourcePosition DeclarationPosition { get; }
    }
}
