using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Parsing.Expressions
{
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
}
