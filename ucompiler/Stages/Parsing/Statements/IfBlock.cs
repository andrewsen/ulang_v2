using System.Collections.Generic;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Statements
{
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
}
