using System.Collections.Generic;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class Method : ClassMemberEntity
    {
        public DeclarationForm DeclarationForm { get; set; }
        public ParameterList Parameters { get; set; }

        public CodeBlock Scope { get; set; }

        public string Signature => $"{Type?.ToString() ?? ".ctor"} {Class.Name}::{Name} ({Parameters})";

        public Method()
        {
        }

        public INamedEntity FindParameter(string name)
        {
            return Parameters.Find(p => p.Name == name);
        }

        public bool HasParameter(string name)
        {
            return Parameters.Exists(p => p.Name == name);
        }

        protected override void Init()
        {
            base.Init();
            Scope = new CodeBlock(DeclarationPosition, Class);
        }
    }
}
