using System.Collections.Generic;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using System.Linq;
using System;
using Compiler.Logger;

namespace Compiler.Stages.Parsing.Entities
{
    public class CodeBlock : IExpression, IScope
    {
        public ClassEntity Class { get; set; }
        public Method MethodContext => FindMethodScope();

        public IScope Parent { get; set; }
        public List<Variable> Locals { get; } = new();
        public List<IExpression> Expressions { get; } = new();

        public SourcePosition Position { get; }

        public CodeBlock(SourcePosition position, IScope scope, ClassEntity classContext)
        {
            Position = position;
            Parent = scope;
            Class = classContext;
        }

        public CodeBlock(SourcePosition position, CodeBlock parent)
        {
            Position = position;
            Parent = parent;
            Class = parent.Class;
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

        private Method FindMethodScope()
        {
            if (Parent is Method method)
                return method;
            if (Parent is CodeBlock block)
                return block.FindMethodScope();

            InfoProvider.AddFatal("Could not find method owning the block of code", ExceptionType.InternalError, Position);
            return null;
        }
    }
}
