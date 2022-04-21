using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface IScope
    {
        ClassType Class { get; }

        bool HasDeclaration(Token variable);

        INamedEntity FindDeclaration(Token token);
    }
}
