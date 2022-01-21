using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface INamedDataContainer
    {
        bool HasDeclaration(Token variable);

        bool HasDeclarationRecursively(Token variable);

        INamedEntity FindDeclaration(Token token);

        INamedEntity FindDeclarationRecursively(Token token);
    }
}
