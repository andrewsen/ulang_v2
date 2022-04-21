using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface ITopLevelEntity
    {
        string Name { get; }
        SourcePosition DeclarationPosition { get; }
    }
}
