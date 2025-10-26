using System;
using System.Collections.Generic;
using System.IO;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Expressions;

public class NewObjOperation : FunctionCallOperation
{
    public NewObjOperation(FunctionCallOperation functionCall, Tokenization.Token token)
    {
        paramNodes.AddRange(functionCall.ArgumentNodes);
        Callee = functionCall.Callee;
        ResolvedCallee = functionCall.ResolvedCallee as Constructor;
        Token = token;
        Type = functionCall.Type;
        OperationType = OperationType.NewObj;
    }
}