using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing
{
    public interface IExpression
    {
        public SourcePosition Position { get; }
    }

    public interface INamedDataContainer
    {
        bool HasDeclaration(Token variable);

        bool HasDeclarationRecursively(Token variable);

        INamedEntity FindDeclaration(Token token);

        INamedEntity FindDeclarationRecursively(Token token);
    }

    public class Expression : IExpression
    {
        public Node ExpressionRoot { get; }
        public IExpressionNode RootNode { get; }
        public SourcePosition Position { get; }

        public Expression(SourcePosition position)
        {
            Position = position;
        }
        public Expression(IExpressionNode root)
        {
            RootNode = root;
        }

        public Expression(Node rootNode, SourcePosition position)
        {
            ExpressionRoot = rootNode;
            Position = position;
        }
    }

    public class CodeBlock : IExpression, INamedDataContainer
    {
        public ClassEntity ClassContext { get; set; }
        public Method MethodContext { get; set; }
        public INamedDataContainer Parent { get; set; }
        public List<Variable> Locals { get; } = new();
        public List<IExpression> Expressions { get; } = new();

        public SourcePosition Position { get; }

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

        public void AddLocal(Variable localVar)
        {
            MethodContext.AddLocal(localVar);
            Locals.Add(localVar);
        }
    }

    public class Node
    {
        public bool IsConst { get; init; } = false;

        public Token Token { get; init; }

        public IType Type { get; set; }

        public ValueAction ValueAction { get; set; }

        public INamedEntity RelatedNamedData { get; set; }

        public List<Node> Children { get; } = new();

        public Node Left
        {
            get
            {
                return Children.Count > 0 ? Children.Last() : null;
            }
            set
            {
                if (Children.Count > 0)
                    Children[^1] = value;
                else
                    Children.Add(value);
            }
        }

        public Node Right
        {
            get
            {
                return Children.Count > 1 ? Children[^2] : null;
            }
            set
            {
                if (Children.Count > 1)
                    Children[^2] = value;
                else if (Children.Count == 1)
                    Children.Insert(0, value);
                else
                {
                    Children.Add(value);
                    Children.Add(null);
                }
            }
        }

        public Node(Token token)
        {
            IsConst = false;
            Token = token;
            ValueAction = ValueAction.Load;
            Children = new List<Node>();
        }

        public void AddRight(Node node)
        {
            Children.Add(node);
        }
    }

    class VariableDeclaration : IExpression
    {
        public Variable Variable { get; }
        public Expression InitExptession { get; }
        public SourcePosition Position { get; }

        public VariableDeclaration(SourcePosition position, Variable variable, Expression initExptession)
        {
            Position = position;
            InitExptession = initExptession;
            Variable = variable;
        }
    }

    public class IfBlock : IExpression
    {
        public List<ConditionalPart> ConditionBlockList { get; } = new();

        public IExpression ElsePart { get; set; }

        public CodeBlock Parent { get; }

        public SourcePosition Position { get; }

        public IfBlock(SourcePosition position, CodeBlock parent)
        {
            Position = position;
            Parent = parent;
            ConditionBlockList = new List<ConditionalPart>();
        }
    }

    public class ConditionalPart
    {
        public Expression Condition { get; set; }

        public IExpression Body { get; set; }

        public SourcePosition Position { get; }

        public ConditionalPart(SourcePosition position)
        {
            Position = position;
        }
    }

    public class Return : IExpression
    {
        public CodeBlock Parent { get; }

        public Expression Expression { get; init; }

        public SourcePosition Position { get; }

        public Return(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }

    public interface ILoop
    {
        public Expression Condition { get; }

        public IExpression Body { get; }
    }

    public class For : ILoop, IExpression
    {
        public CodeBlock Parent { get; }
        public CodeBlock Scope { get; }

        public SourcePosition Position { get; }

        public IExpression InitExpression { get; set; }

        public Expression Condition { get; set; }
        public Expression Iteration { get; set; }

        public IExpression Body { get; set; }
        public IExpression ElsePart { get; set; }

        public For(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
            Scope = new CodeBlock(position, parent);
        }
    }

    public class While : ILoop, IExpression
    {
        public CodeBlock Parent { get; }

        public Expression Condition { get; set; }
        public IExpression Body { get; set; }

        public SourcePosition Position { get; }

        public IExpression ElsePart { get; set; }

        public While(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }

    public class DoWhile : ILoop, IExpression
    {
        public CodeBlock Parent { get; }

        public SourcePosition Position { get; }

        public Expression Condition { get; set; }

        public IExpression Body { get; set; }

        public DoWhile(SourcePosition position, CodeBlock parent)
        {
            Parent = parent;
            Position = position;
        }
    }

    public class Break : IExpression
    {
        public SourcePosition Position { get; }

        public Break(SourcePosition position)
        {
            Position = position;
        }
    }

    public class Continue : IExpression
    {
        public SourcePosition Position { get; }

        public Continue(SourcePosition position)
        {
            Position = position;
        }
    }
}
