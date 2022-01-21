using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Statements
{
    public class VariableDeclaration : IExpression
    {
        public Variable Variable { get; }
        public Expression InitExptession => Variable.InitExpression;
        public SourcePosition Position { get; }

        public VariableDeclaration(SourcePosition position, Variable variable, Expression initExptession)
        {
            Position = position;
            Variable = variable;
            if (initExptession is not null)
            {
                Variable.IsAssigned = true;
                Variable.InitExpression = initExptession;
            }
        }
    }
}
