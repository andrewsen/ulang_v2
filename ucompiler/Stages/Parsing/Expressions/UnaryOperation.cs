namespace Compiler.Stages.Parsing.Expressions
{
    public class UnaryOperation : OperationBase
    {
        public override int ChildCount => 1;

        public IExpressionNode Left { get; set; }

        public UnaryOperation(OperationType type)
            : base(type)
        {
        }
    }
}