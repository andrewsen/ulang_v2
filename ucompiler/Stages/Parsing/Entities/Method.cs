using System.Collections.Generic;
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
            return FindDeclaration(variable) is not null;
        }

        public INamedEntity FindDeclaration(Token token)
        {
            return Parameters.Find(p => p.Name == token) ?? Class.FindDeclaration(token);
        }

        protected override void Init()
        {
            base.Init();
            Scope = new CodeBlock(DeclarationPosition, this, Class);
        }
    }
}
