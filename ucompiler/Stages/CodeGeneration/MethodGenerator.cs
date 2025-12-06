using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Compiler.Logger;
using Compiler.Stages.CodeGeneration.IR;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Statements;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration;

public class MethodGenerator(Method method, IIRGenerator irGenerator)
{
    private readonly Method method = method;
    private readonly IIRGenerator irGenerator = irGenerator;

    private IIRRepresentation Generate()
    {
        ProcessScope(method.Scope);
        return irGenerator.GetResult();
    }

    private void ProcessBlockOrExpression(IExpression expr)
    {
        if (expr is CodeBlock blk)
            ProcessScope(blk);
        else if (expr is Expression e)
            ProcessExpression(e);
        else
            throw new NotImplementedException();
    }

    private void ProcessScope(CodeBlock scope)
    {
        foreach (var item in scope.Expressions)
        {
            ProcessGeneralExpression(item);
        }
    }

    private void ProcessGeneralExpression(IExpression item)
    {
        switch (item)
        {
            case Expression expression:
                ProcessExpression(expression);
                break;
            case Return ret:
                ProcessReturn(ret);
                break;
            case Break:
                ProcessBreak();
                break;
            case Continue:
                ProcessContinue();
                break;
            case IfBlock ifBlock:
                ProcessIf(ifBlock);
                break;
            case While whileLoop:
                ProcessWhile(whileLoop);
                break;
            case DoWhile doWhileLoop:
                ProcessDoWhile(doWhileLoop);
                break;
            case For forLoop:
                ProcessFor(forLoop);
                break;
            case VariableDeclaration decl:
                ProcessVariableDeclaration(decl);
                break;
                // TODO: For loop, variable declatarion
        }
    }

    private void ProcessVariableDeclaration(VariableDeclaration decl)
    {
        if (decl.InitExptession is not null)
            ProcessExpression(decl.InitExptession);
    }

    private void ProcessFor(For forLoop)
    {
        /*
        for (               load 0
            int i = 0;      store i
                        START:
                            load i
            i;              jne EXIT
            i++
            )
        {
            doA()           call doA()
        }                   inc i
                            jmp START
                        EXIT:
        */

        var startLabel = irGenerator.CreateLabel();
        var exitLabel = irGenerator.CreateLabel();

        irGenerator.PushLoopContext(startLabel, exitLabel);

        ProcessGeneralExpression(forLoop.InitExpression);

        irGenerator.PutLabel(startLabel);
        JumpConditional(exitLabel, forLoop.Condition.RootNode);

        ProcessBlockOrExpression(forLoop.Body);

        ProcessNode(forLoop.Iteration.RootNode);

        irGenerator.Jump(startLabel);
        irGenerator.PutLabel(exitLabel);
        irGenerator.PopLoopContext();
    }

    private void ProcessDoWhile(DoWhile doWhileLoop)
    {
        /*
        do          START:
        {           
            doA()       call doA()
        }
        while(a)        load a
                        je START
        */

        var startLabel = irGenerator.CreateLabel();
        var exitLabel = irGenerator.CreateLabel();

        irGenerator.PushLoopContext(startLabel, exitLabel);

        irGenerator.PutLabel(startLabel);

        ProcessBlockOrExpression(doWhileLoop.Body);

        JumpConditional(startLabel, doWhileLoop.Condition.RootNode);

        irGenerator.PutLabel(exitLabel);
        irGenerator.PopLoopContext();
    }

    private void ProcessWhile(While whileLoop)
    {
        /*
                    START:
        while(a)        load a
        {               jne EXIT
            doA()       call doA()
                        jmp START
        }           EXIT:
        */

        var startLabel = irGenerator.CreateLabel();
        var exitLabel = irGenerator.CreateLabel();

        irGenerator.PushLoopContext(startLabel, exitLabel);

        irGenerator.PutLabel(startLabel);

        JumpConditional(exitLabel, whileLoop.Condition.RootNode);

        ProcessBlockOrExpression(whileLoop.Body);

        irGenerator.Jump(startLabel);
        irGenerator.PutLabel(exitLabel);

        irGenerator.PopLoopContext();
    }

    private void ProcessIf(IfBlock ifBlock)
    {
        /*
        if(a)           load a
                        jne NEXT_1
         doA()          call doA()
                        jmp EXIT
        else if(b)  NEXT_1:
                        load b
                        jne NEXT_2
         foB()          call doB()
                        jmp EXIT
        else if(c)  NEXT_2:
                        load c
                        jne NEXT_3
         doC()          call doB()
                        jmp EXIT
        else        NEXT_3:
         doElse():      call doElse()
                    EXIT:
        */
        var nextLabel = irGenerator.CreateLabel();
        var exitLabel = irGenerator.CreateLabel();

        for (int i = 0; i < ifBlock.ConditionBlockList.Count; ++i)
        {
            var ifPart = ifBlock.ConditionBlockList[i];
            JumpConditional(nextLabel, ifPart.Condition.RootNode);

            ProcessBlockOrExpression(ifPart.Body);

            if (i < ifBlock.ConditionBlockList.Count - 1 || ifBlock.ElsePart != null)
            {
                irGenerator.Jump(exitLabel);
            }
            irGenerator.PutLabel(nextLabel);
            nextLabel = irGenerator.CreateLabel();
        }

        if (ifBlock.ElsePart is not null)
        {
            ProcessBlockOrExpression(ifBlock.ElsePart);
            irGenerator.PutLabel(exitLabel);
        }
        else if (ifBlock.ConditionBlockList.Count > 1)
        {
            irGenerator.PutLabel(exitLabel);
        }
    }

    private void ProcessContinue()
    {
        irGenerator.HandleContinue();
    }

    private void ProcessBreak()
    {
        irGenerator.HandleBreak();
    }

    private void ProcessReturn(Return ret)
    {
        if (ret.Expression is not null)
        {
            var lhs = ProcessNode(ret.Expression.RootNode);
            AddLoad(lhs);
        }
        irGenerator.AddReturn();
    }

    private void ProcessExpression(Expression expression)
    {
        bool noDupForIncDec = expression.RootNode is UnaryOperation unary
            && new OperationType[] { OperationType.PreInc, OperationType.PreDec, OperationType.PostInc, OperationType.PostDec }.Contains(unary.OperationType);
        ProcessNode(expression.RootNode, noDupForIncDec);
    }

    private IExpressionNode ProcessNode(IExpressionNode node, bool noDupForIncDec = false)
    {
        IExpressionNode error()
        {
            InfoProvider.AddError($"Unknown node type: `{node.Token}`", ExceptionType.InternalError, node.Token.Position);
            return null;
        }
        return node switch
        {
            NewArrayOperation newArrOp => ParseNewArrayOperation(newArrOp),
            BinaryOperation binOp => ParseBinaryOperation(binOp),
            UnaryOperation unOp => ParseUnaryOperation(unOp, noDupForIncDec),
            FunctionCallOperation call => ParseCallOperation(call),
            Terminal term => term,
            _ => error(),
        };
    }

    private IExpressionNode ParseCallOperation(FunctionCallOperation call)
    {
        foreach (var paramNode in call.ArgumentNodes.Reverse())
        {
            var lhs = ProcessNode(paramNode);
            AddLoad(lhs);
        }
        if (call.Callee is BinaryOperation binary)
        {
            var lhs = ProcessNode(binary.Left);
            AddLoad(lhs);
        }
        if (call is NewObjOperation)
            irGenerator.AddNew(call.ResolvedCallee);
        else
            irGenerator.AddCall(call.ResolvedCallee);

        if (call.DiscardResult)
            AddPop();
        return call;
    }

    private IExpressionNode ParseNewArrayOperation(NewArrayOperation newArr)
    {
        var rhs = ProcessNode(newArr.Right);
        AddLoad(rhs);
        irGenerator.AddNewArray(newArr.Left as TypeTerminal);

        return newArr;
    }

    private IExpressionNode ParseUnaryOperation(UnaryOperation unOp, bool noDupForIncDec = false)
    {
        // i++:
        // load i
        // dup?
        // inc
        // store i

        // ++i:
        // load i
        // inc
        // dup?
        // store i

        // TODO: Handle properly
        bool incDec = new OperationType[] { OperationType.PreInc, OperationType.PreDec, OperationType.PostInc, OperationType.PostDec }.Contains(unOp.OperationType);

        if (incDec)
        {
            var lhs = ProcessNode(unOp.Left);
            AddLoad(lhs);
            if (unOp.OperationType == OperationType.PreInc || unOp.OperationType == OperationType.PreDec)
            {
                irGenerator.AddOperation(unOp.OperationType);
                if (!unOp.DiscardResult)
                    irGenerator.AddDup();
                AddAssignment(lhs);
                // TODO: Need to clean up stack if not used, not putting DUP
            }
            else
            {
                if (!unOp.DiscardResult)
                    irGenerator.AddDup();
                // TODO: Need to clean up stack if not used, not putting DUP
                irGenerator.AddOperation(unOp.OperationType);
                AddAssignment(lhs);
            }
        }
        else
        {
            var lhs = ProcessNode(unOp.Left);
            irGenerator.AddOperation(unOp.OperationType, noDupForIncDec);
            AddLoad(lhs);
        }
        return unOp;
    }

    private IExpressionNode ParseBinaryOperation(BinaryOperation binOp)
    {
        if (binOp.OperationType == OperationType.Cast)
        {
            var type = binOp.Left as TypeTerminal;
            irGenerator.AddCast(type);
            return binOp;
        }
        else if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
        {
            return binOp;
        }
        else if (binOp.OperationType != OperationType.Assign)
        {
            var lhs = ProcessNode(binOp.Left);
            AddLoad(lhs);

            var rhs = ProcessNode(binOp.Right);
            AddLoad(rhs);

            irGenerator.AddOperation(binOp.OperationType);
            return binOp;
        }
        else
        {
            var rhs = ProcessNode(binOp.Right);
            AddLoad(rhs);

            var lhs = ProcessNode(binOp.Left);
            AddAssignment(lhs);
            return lhs;
        }
    }

    private void AddAssignment(IExpressionNode node)
    {
        if (node is not BinaryOperation binOp)
        {
            irGenerator.AddAssignment(node);
        }
        else
        {
            if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
            {
                var rhs = ProcessNode(binOp.Right);
                AddLoad(rhs);

                var lhs = ProcessNode(binOp.Left);
                AddLoad(lhs);
                irGenerator.AddArraySet();
            }
        }
    }

    private void AddLoad(IExpressionNode node)
    {
        if (node is not BinaryOperation binOp)
        {
            irGenerator.AddLoad(node);
        }
        else
        {
            if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
            {
                var rhs = ProcessNode(binOp.Right);
                AddLoad(rhs);

                var lhs = ProcessNode(binOp.Left);
                AddLoad(lhs);
                irGenerator.AddArrayGet();
            }
        }
    }

    private void AddPop()
    {
        irGenerator.AddPop();
    }

    private void JumpConditional(IRLabel exitLabel, IExpressionNode rootNode, bool negateCondition)
    {
        if (rootNode is BinaryOperation binOp && IsComparisonOperation(rootNode))
        {
            var lhs = ProcessNode(binOp.Left);
            AddLoad(lhs);

            var rhs = ProcessNode(binOp.Right);
            AddLoad(rhs);
            irGenerator.JumpConditional(exitLabel, binOp.OperationType);
        }
        else
        {
            AddLoad(ProcessNode(rootNode));
            if (negateCondition)
                irGenerator.JumpNotEquals(exitLabel);
            else
                irGenerator.JumpEquals(exitLabel);
        }
    }

    private bool IsComparisonOperation(IExpressionNode rootNode)
    {
        if (rootNode is not BinaryOperation binOp)
            return false;

        return new OperationType[]
        {
            OperationType.Equals,
            OperationType.NotEquals,
            OperationType.Lower,
            OperationType.LowerEquals,
            OperationType.Greater,
            OperationType.GreaterEquals,
        }.Contains(binOp.OperationType);
    }
}
