using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class Method : ClassMemberEntity, IScope
    {
        public DeclarationForm DeclarationForm { get; set; }
        public ParameterList Parameters { get; set; }

        public CodeBlock Scope { get; set; }

        public string Signature => $"{TypeInfo?.ToString() ?? ".ctor"} {Class.Name}::{Name} ({Parameters})";

        public Method()
        {
        }

        public bool HasDeclaration(Token variable)
        {
            return FindDeclarations(variable) is not null;
        }

        public IEnumerable<INamedEntity> FindDeclarations(Token token)
        {
            return Enumerable.Concat(
                Parameters.FindAll(p => p.Name == token),
                Class.FindDeclarations(token)
            );
        }

        protected override void Init()
        {
            base.Init();
            Scope = new CodeBlock(DeclarationPosition, this, Class);
        }
    }
}
