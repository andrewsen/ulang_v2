using System.Collections.Generic;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Entities
{
    public class CodeBlock : IExpression, IScope
    {
        public ClassEntity ClassContext { get; set; }
        public Method MethodContext { get; set; }
        public IScope Parent { get; set; }
        public List<Variable> Locals { get; } = new();
        public List<IExpression> Expressions { get; } = new();

        public SourcePosition Position { get; }

        public CodeBlock(SourcePosition position, IScope scope, ClassEntity classContext)
        {
            Position = position;
            Parent = scope;
            ClassContext = classContext;
        }

        public CodeBlock(SourcePosition position, CodeBlock parent)
        {
            Position = position;
            Parent = parent;
            ClassContext = parent.ClassContext;
            MethodContext = parent.MethodContext;
        }

        public CodeBlock(SourcePosition position, IScope parent, ClassEntity context, Method methodContext)
        {
            Position = position;
            Parent = parent;
            ClassContext = context;
            MethodContext = methodContext;
        }

        /// <summary>
        /// Checks if variable is declared in this block
        /// </summary>
        /// <returns><c>true</c>, if local was declared here, <c>false</c> otherwise.</returns>
        /// <param name="variable">Variable to be checked</param>
        public bool HasDeclaration(Token variable)
        {
            return FindDeclaration(variable) is not null;
        }

        public INamedEntity FindDeclaration(Token token)
        {
            return Locals.Find(loc => loc.Name == token.Representation) ?? Parent.FindDeclaration(token);
        }
    }
}
