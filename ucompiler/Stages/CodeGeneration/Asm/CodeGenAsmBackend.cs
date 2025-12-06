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

public class CodeGenAsmBackend : ICompilationStage
{
    private CompilerContext context;
    private IModuleContext moduleContext;

    public void Process(CompilerContext context)
    {
        this.context = context;
        if (!context.HasState<IEnumerable<FileNode>>())
        {
            InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
        }
        var fileNodes = context.GetState<IEnumerable<FileNode>>();

        //moduleContext = new ModuleContext(context);
        foreach (var file in fileNodes)
        {
            foreach (var entity in file.Children)
            {
                switch (entity)
                {
                    case ClassEntity clazz:
                        ProcessClass(clazz);
                        break;
                }
            }
        }
    }

    private void ProcessClass(ClassEntity clazz)
    {
        //moduleContext.AddClass(clazz);
        foreach (var entity in clazz.SymbolTable.AllMembers)
        {
            switch (entity)
            {
                case Method method:
                    ProcessMethod(method);
                    break;
                case Property porp:
                    break;
                case Field field:
                    break;
            }
        }
    }

    private void ProcessMethod(Method method)
    {
        IIRGenerator context = new BytecodeGenerator(null);
        ProcessScope(method.Scope, context);

        Console.WriteLine($"{method.Signature}");
        Console.WriteLine("{");
        foreach (var line in context.IR)
        {
            if (!line.StartsWith("IR_"))
                Console.WriteLine($"\t{line}");
            else
                Console.WriteLine($"{line}:");
        }
        Console.WriteLine("}");
    }

    public void ProcessBlockOrExpression(IExpression expr, IIRGenerator context)
    {
        if (expr is CodeBlock blk)
            ProcessScope(blk, context);
        else if (expr is Expression e)
            ProcessExpression(e, context);
        else
            throw new NotImplementedException();
    }

    private void ProcessScope(CodeBlock scope, IIRGenerator context)
    {
        foreach(var item in scope.Expressions)
        {
            ProcessGeneralExpression(item, context);
        }
    }

    private void ProcessGeneralExpression(IExpression item, IIRGenerator context)
    {
        switch (item)
        {
            case Expression expression:
                ProcessExpression(expression, context);
                break;
            case Return ret:
                ProcessReturn(ret, context);
                break;
            case Break:
                ProcessBreak(context);
                break;
            case Continue:
                ProcessContinue(context);
                break;
            case IfBlock ifBlock:
                ProcessIf(ifBlock, context);
                break;
            case While whileLoop:
                ProcessWhile(whileLoop, context);
                break;
            case DoWhile doWhileLoop:
                ProcessDoWhile(doWhileLoop, context);
                break;
            case For forLoop:
                ProcessFor(forLoop, context);
                break;
            case VariableDeclaration decl:
                ProcessVariableDeclaration(decl, context);
                break;
            // TODO: For loop, variable declatarion
        }
    }

    private void ProcessVariableDeclaration(VariableDeclaration decl, IIRGenerator context)
    {
        if (decl.InitExptession is not null)
            ProcessExpression(decl.InitExptession, context);
    }

    private void ProcessFor(For forLoop, IIRGenerator context)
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

        var startLabel = context.CreateLabel();
        var exitLabel = context.CreateLabel();

        context.PushLoopContext(startLabel, exitLabel);

        ProcessGeneralExpression(forLoop.InitExpression, context);

        context.PutLabel(startLabel);
        AddLoad(ProcessNode(forLoop.Condition.RootNode, context), context);
        context.JumpNotEquals(exitLabel);

        ProcessBlockOrExpression(forLoop.Body, context);

        ProcessNode(forLoop.Iteration.RootNode, context);

        context.Jump(startLabel);
        context.PutLabel(exitLabel);
        context.PopLoopContext();
    }

    private void ProcessDoWhile(DoWhile doWhileLoop, IIRGenerator context)
    {
        /*
        do          START:
        {           
            doA()       call doA()
        }
        while(a)        load a
                        je START
        */

        var startLabel = context.CreateLabel();
        var exitLabel = context.CreateLabel();

        context.PushLoopContext(startLabel, exitLabel);

        context.PutLabel(startLabel);

        ProcessBlockOrExpression(doWhileLoop.Body, context);

        AddLoad(ProcessNode(doWhileLoop.Condition.RootNode, context), context);
        context.JumpEquals(startLabel);

        context.PutLabel(exitLabel);
        context.PopLoopContext();
    }

    private void ProcessWhile(While whileLoop, IIRGenerator context)
    {
        /*
                    START:
        while(a)        load a
        {               jne EXIT
            doA()       call doA()
                        jmp START
        }           EXIT:
        */

        var startLabel = context.CreateLabel();
        var exitLabel = context.CreateLabel();

        context.PushLoopContext(startLabel, exitLabel);

        context.PutLabel(startLabel);

        AddLoad(ProcessNode(whileLoop.Condition.RootNode, context), context);
        context.JumpNotEquals(exitLabel);

        ProcessBlockOrExpression(whileLoop.Body, context);

        context.Jump(startLabel);
        context.PutLabel(exitLabel);

        context.PopLoopContext();
    }

    private void ProcessIf(IfBlock ifBlock, IIRGenerator context)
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
        var nextLabel = context.CreateLabel();
        var exitLabel = context.CreateLabel();

        for (int i = 0; i < ifBlock.ConditionBlockList.Count; ++i)
        {
            var ifPart = ifBlock.ConditionBlockList[i];
            AddLoad(ProcessNode(ifPart.Condition.RootNode, context), context);
            context.JumpNotEquals(nextLabel);

            ProcessBlockOrExpression(ifPart.Body, context);

            if (i < ifBlock.ConditionBlockList.Count - 1 || ifBlock.ElsePart != null)
            {
                context.Jump(exitLabel);
            }
            context.PutLabel(nextLabel);
            nextLabel = context.CreateLabel();
        }

        if (ifBlock.ElsePart is not null)
        {
            ProcessBlockOrExpression(ifBlock.ElsePart, context);
            context.PutLabel(exitLabel);
        }
        else if (ifBlock.ConditionBlockList.Count > 1)
        {
            context.PutLabel(exitLabel);
        }
    }

    private void ProcessContinue(IIRGenerator context)
    {
        context.HandleContinue();
    }

    private void ProcessBreak(IIRGenerator context)
    {
        context.HandleBreak();
    }

    private void ProcessReturn(Return ret, IIRGenerator context)
    {
        if (ret.Expression is not null)
        {
            var lhs = ProcessNode(ret.Expression.RootNode, context);
            AddLoad(lhs, context);
        }
        context.AddReturn();
    }

    private void ProcessExpression(Expression expression, IIRGenerator context)
    {
        bool noDupForIncDec = expression.RootNode is UnaryOperation unary
            && new OperationType[] { OperationType.PreInc, OperationType.PreDec, OperationType.PostInc, OperationType.PostDec }.Contains(unary.OperationType);
        ProcessNode(expression.RootNode, context, noDupForIncDec);
    }

    private IExpressionNode ProcessNode(IExpressionNode node, IIRGenerator context, bool noDupForIncDec = false)
    {
        IExpressionNode error()
        {
            InfoProvider.AddError($"Unknown node type: `{node.Token}`", ExceptionType.InternalError, node.Token.Position);
            return null;
        }
        return node switch
        {
            NewArrayOperation newArrOp => ParseNewArrayOperation(newArrOp, context),
            BinaryOperation binOp => ParseBinaryOperation(binOp, context),
            UnaryOperation unOp => ParseUnaryOperation(unOp, context, noDupForIncDec),
            FunctionCallOperation call => ParseCallOperation(call, context),
            Terminal term => term,
            _ => error(),
        };
    }

    private IExpressionNode ParseCallOperation(FunctionCallOperation call, IIRGenerator context)
    {
        foreach (var paramNode in call.ArgumentNodes.Reverse())
        {
            var lhs = ProcessNode(paramNode, context);
            AddLoad(lhs, context);
        }
        if (call.Callee is BinaryOperation binary)
        {
            var lhs = ProcessNode(binary.Left, context);
            AddLoad(lhs, context);
        }
        if (call is NewObjOperation)
            context.AddNew(call.ResolvedCallee);
        else
            context.AddCall(call.ResolvedCallee);
        return call;
    }

    private IExpressionNode ParseNewArrayOperation(NewArrayOperation newArr, IIRGenerator context)
    {
        var rhs = ProcessNode(newArr.Right, context);
        AddLoad(rhs, context);
        context.AddNewArray(newArr.Left as TypeTerminal);

        return newArr;
    }

    private IExpressionNode ParseUnaryOperation(UnaryOperation unOp, IIRGenerator context, bool noDupForIncDec = false)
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
            var lhs = ProcessNode(unOp.Left, context);
            AddLoad(lhs, context);
            if (unOp.OperationType == OperationType.PreInc || unOp.OperationType == OperationType.PreDec)
            {
                context.AddOperation(unOp.OperationType);
                context.AddDup();
            }
            else
            {
                context.AddDup();
                context.AddOperation(unOp.OperationType);
            }
        }
        else
        {
            var lhs = ProcessNode(unOp.Left, context);
            context.AddOperation(unOp.OperationType, noDupForIncDec);
            AddLoad(lhs, context);
        }
        return unOp;
    }

    private IExpressionNode ParseBinaryOperation(BinaryOperation binOp, IIRGenerator context)
    {
        if (binOp.OperationType == OperationType.Cast)
        {
            var type = binOp.Left as TypeTerminal;
            context.AddCast(type);
            return binOp;
        }
        else if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
        {
            return binOp;
        }
        else if (binOp.OperationType != OperationType.Assign)
        {
            var lhs = ProcessNode(binOp.Left, context);
            AddLoad(lhs, context);

            var rhs = ProcessNode(binOp.Right, context);
            AddLoad(rhs, context);

            context.AddOperation(binOp.OperationType);
            return binOp;
        }
        else
        {
            var rhs = ProcessNode(binOp.Right, context);
            AddLoad(rhs, context);

            var lhs = ProcessNode(binOp.Left, context);
            AddAssignment(lhs, context);
            return lhs;
        }
    }

    private void AddAssignment(IExpressionNode node, IIRGenerator context)
    {
        if (node is not BinaryOperation binOp)
        {
            context.AddAssignment(node);
        }
        else
        {
            if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
            {
                var rhs = ProcessNode(binOp.Right, context);
                AddLoad(rhs, context);

                var lhs = ProcessNode(binOp.Left, context);
                AddLoad(lhs, context);
                context.AddArraySet();
            }
        }
    }

    private void AddLoad(IExpressionNode node, IIRGenerator context)
    {
        if (node is not BinaryOperation binOp)
        {
            context.AddLoad(node);
        }
        else
        {
            if (binOp.OperationType == OperationType.ArrayGet || binOp.OperationType == OperationType.ArrayMutate)
            {
                var rhs = ProcessNode(binOp.Right, context);
                AddLoad(rhs, context);

                var lhs = ProcessNode(binOp.Left, context);
                AddLoad(lhs, context);
                context.AddArrayGet();
            }
        }
    }
}
