using System.Collections.Generic;
using System.IO;

namespace Compiler.Stages.Parsing.Expressions
{
    public class FunctionCallOperation : OperationBase
    {
        private readonly List<IExpressionNode> paramNodes = new();

        public IExpressionNode Callee { get; set; }

        public IEnumerable<IExpressionNode> ParamNodes => paramNodes;

        public override int ChildCount => paramNodes.Count + 1;
    
        public FunctionCallOperation()
            : base(OperationType.FunctionCall)
        {
        }

        public void AddParamNode(IExpressionNode node) => paramNodes.Add(node);
    }
}