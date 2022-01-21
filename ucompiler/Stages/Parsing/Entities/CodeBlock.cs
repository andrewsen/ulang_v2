using System.Collections.Generic;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Entities
{
    public class CodeBlock : IExpression, INamedDataContainer
    {
        public ClassEntity ClassContext { get; set; }
        public Method MethodContext { get; set; }
        public INamedDataContainer? Parent { get; set; }
        public List<Variable> Locals { get; } = new();
        public List<IExpression> Expressions { get; } = new();

        public SourcePosition Position { get; }

        public CodeBlock(SourcePosition position, ClassEntity classContext)
        {
            Position = position;
            Parent = null;
            ClassContext = classContext;
        }

        public CodeBlock(SourcePosition position, CodeBlock parent)
        {
            Position = position;
            Parent = parent;
            ClassContext = parent.ClassContext;
            MethodContext = parent.MethodContext;
        }

        public CodeBlock(SourcePosition position, INamedDataContainer parent, ClassEntity context, Method methodContext)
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
            return MethodContext.HasParameter(variable) || HasDeclarationRecursively(variable);
        }

        public bool HasDeclarationRecursively(Token variable)
        {
            return HasDeclarationLocal(variable) || (Parent != null && Parent.HasDeclarationRecursively(variable));
        }

        public bool HasDeclarationLocal(Token token)
        {
            return Locals.Exists(loc => loc.Name == token.Representation);
        }

        public INamedEntity FindDeclaration(Token token)
        {
            return FindDeclarationLocal(token) ?? MethodContext?.FindParameter(token) ?? Parent?.FindDeclarationRecursively(token);
        }

        public INamedEntity FindDeclarationRecursively(Token token)
        {
            return FindDeclarationLocal(token) ?? Parent?.FindDeclarationRecursively(token);
        }

        public INamedEntity FindDeclarationLocal(Token token)
        {
            return Locals.Find(loc => loc.Name == token.Representation);
        }
    }
}
