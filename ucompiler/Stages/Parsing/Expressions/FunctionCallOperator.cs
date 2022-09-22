using System.Collections.Generic;
using System.IO;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Expressions
{
    public class FunctionCallOperation : OperationBase
    {
        private readonly List<IExpressionNode> paramNodes = new();

        public IExpressionNode Callee { get; set; }

        public IList<IExpressionNode> ArgumentNodes => paramNodes;

        public override int ChildCount => paramNodes.Count + 1;

        public Method ResolvedCallee { get; set; }

        public FunctionCallOperation()
            : base(OperationType.FunctionCall)
        {
        }

        public void AddParamNode(IExpressionNode node) => paramNodes.Add(node);
    }
}