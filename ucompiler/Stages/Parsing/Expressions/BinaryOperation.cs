namespace Compiler.Stages.Parsing.Expressions
{
    public class BinaryOperation : OperationBase
    {
        public override int ChildCount => 2;

        public IExpressionNode Left { get; set; }
        public IExpressionNode Right { get; set; }

        public BinaryOperation(OperationType type)
            : base(type) {
        }
    }
}