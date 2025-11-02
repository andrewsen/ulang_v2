using System.Collections.Generic;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public interface IScope
    {
        ClassEntity Class { get; }

        Method MethodScope { get; }

        bool HasDeclaration(Token variable);

        IEnumerable<INamedEntity> FindDeclarations(Token token);

        IEnumerable<INamedEntity> FindDeclarationsInClassScope(Token token);
    }
}
