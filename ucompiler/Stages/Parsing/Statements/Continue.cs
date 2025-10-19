using System;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Statements
{

    public class Continue : IExpression
    {
        public SourcePosition Position { get; }
        public ILoop ParentLoop { get; set; }

        public Continue(SourcePosition position)
        {
            Position = position;
        }
    }
}
