using System.Collections.Generic;
using System.IO;

namespace Compiler.Stages.Parsing.Expressions
{
    public class FunctionCallOperator : Operation
    {
        private readonly List<IExpressionNode> paramNodes = new();

        public IExpressionNode Callee { get; set; }

        public IEnumerable<IExpressionNode> ParamNodes => paramNodes;

        public override int ChildCount => paramNodes.Count + 1;
    
        public FunctionCallOperator()
            : base(OperationType.FunctionCall)
        {
        }

        public void AddParamNode(IExpressionNode node) => paramNodes.Add(node);
    }
}