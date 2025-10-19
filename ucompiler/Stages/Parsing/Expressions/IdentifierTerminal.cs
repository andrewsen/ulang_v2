using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public class IdentifierTerminal : Terminal
    {
        public IdentifierTerminal(Token token, INamedEntity entity) : base(token)
        {
            Identifier = entity;
        }

        public INamedEntity Identifier { get; }

        public override IType Type => Identifier.Type;
    }
}