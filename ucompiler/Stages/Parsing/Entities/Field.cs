using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Parsing.Entities
{
    public class Field : ClassMemberEntity
    {
        public IExpression InitExpression { get; set; }
    }
}
