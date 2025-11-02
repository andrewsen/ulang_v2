using System.Collections.Generic;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using System.Linq;
using System;
using System.Diagnostics;
using Compiler.Logger;

namespace Compiler.Stages.Parsing.Entities
{
    public class CodeBlock : IExpression, IScope
    {
        public ClassEntity Class { get; set; }

        public IScope Parent { get; set; }
        public Method MethodScope => Parent?.MethodScope;
        public List<Variable> Locals { get; } = new();
        public List<IExpression> Expressions { get; } = new();

        public SourcePosition Position { get; }

        public CodeBlock(SourcePosition position, IScope scope, ClassEntity classContext)
        {
            Position = position;
            Parent = scope;
            Class = classContext;
            Debug.Assert(Class is not null, "Class context must be assigned");
        }

        public CodeBlock(SourcePosition position, CodeBlock parent)
        {
            Position = position;
            Parent = parent;
            Class = parent.Class;
            Debug.Assert(Class is not null, "Class context must be assigned");
        }

        /// <summary>
        /// Checks if variable is declared in this block
        /// </summary>
        /// <returns><c>true</c>, if local was declared here, <c>false</c> otherwise.</returns>
        /// <param name="variable">Variable to be checked</param>
        public bool HasDeclaration(Token variable)
        {
            return FindDeclarations(variable) is not null;
        }

        public IEnumerable<INamedEntity> FindDeclarations(Token token)
        {
            return Enumerable.Concat(
                Locals.FindAll(loc => loc.Name == token.Representation),
                Parent.FindDeclarations(token));
        }
        
        public IEnumerable<INamedEntity> FindDeclarationsInClassScope(Token token)
        {
            return Class.FindDeclarations(token);
        }
    }
}
