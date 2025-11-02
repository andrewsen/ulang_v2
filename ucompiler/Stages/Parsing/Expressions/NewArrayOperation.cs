using System;
using System.Collections.Generic;
using System.IO;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions;

public class NewArrayOperation : BinaryOperation
{
    public NewArrayOperation(IExpressionNode type, IExpressionNode indexer, Token newToken)
        : base(OperationType.NewArr)
    {
        Left = type;
        Right = indexer;
    }
}