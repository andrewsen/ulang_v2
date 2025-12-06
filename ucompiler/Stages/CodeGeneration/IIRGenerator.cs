using System.Collections.Generic;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.CodeGeneration;

public interface IIRRepresentation
{
    
}

public interface IIRGenerator
{
    void AddArrayGet();
    void AddArraySet();
    void AddAssignment(IExpressionNode lhs);
    void AddCall(Method callee);
    void AddCast(TypeTerminal type);
    void AddDup();
    void AddLoad(IExpressionNode lhs);
    void AddNew(Method callee);
    void AddNewArray(TypeTerminal typeTerminal);
    void AddOperation(OperationType operationType, bool noDupForIncDec = false);
    void AddPop();
    void AddReturn();
    IRLabel CreateLabel();
    IIRRepresentation GetResult();
    void HandleBreak();
    void HandleContinue();
    void Jump(IRLabel label);
    void JumpConditional(IRLabel exitLabel, OperationType operationType);
    void JumpEquals(IRLabel label);
    void JumpNotEquals(IRLabel label);
    void PopLoopContext();
    void PushLoopContext(IRLabel startLabel, IRLabel exitLabel);
    void PutLabel(IRLabel label);
}
