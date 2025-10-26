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

public class CodeGenBackend : ICompilationStage
{
    private CompilerContext context;

    public void Process(CompilerContext context)
    {
        this.context = context;
        if (!context.HasState<IEnumerable<FileNode>>())
        {
            InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
        }
        var fileNodes = context.GetState<IEnumerable<FileNode>>();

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
        IRContext context = new();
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

    public void ProcessBlockOrExpression(IExpression expr, IRContext context)
    {
        if (expr is CodeBlock blk)
            ProcessScope(blk, context);
        else if (expr is Expression e)
            ProcessExpression(e, context);
        else
            throw new NotImplementedException();
    }

    private void ProcessScope(CodeBlock scope, IRContext context)
    {
        foreach(var item in scope.Expressions)
        {
            ProcessGeneralExpression(item, context);
        }
    }

    private void ProcessGeneralExpression(IExpression item, IRContext context)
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

    private void ProcessVariableDeclaration(VariableDeclaration decl, IRContext context)
    {
        if (decl.InitExptession is not null)
            ProcessExpression(decl.InitExptession, context);
    }

    private void ProcessFor(For forLoop, IRContext context)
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
        context.AddLoad(ProcessNode(forLoop.Condition.RootNode, context));
        context.JumpNotEquals(exitLabel);

        ProcessBlockOrExpression(forLoop.Body, context);

        ProcessNode(forLoop.Iteration.RootNode, context);

        context.Jump(startLabel);
        context.PutLabel(exitLabel);
        context.PopLoopContext();
    }

    private void ProcessDoWhile(DoWhile doWhileLoop, IRContext context)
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

        context.AddLoad(ProcessNode(doWhileLoop.Condition.RootNode, context));
        context.JumpEquals(startLabel);

        context.PutLabel(exitLabel);
        context.PopLoopContext();
    }

    private void ProcessWhile(While whileLoop, IRContext context)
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

        context.AddLoad(ProcessNode(whileLoop.Condition.RootNode, context));
        context.JumpNotEquals(exitLabel);

        ProcessBlockOrExpression(whileLoop.Body, context);

        context.Jump(startLabel);
        context.PutLabel(exitLabel);

        context.PopLoopContext();
    }

    private void ProcessIf(IfBlock ifBlock, IRContext context)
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
            context.AddLoad(ProcessNode(ifPart.Condition.RootNode, context));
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

    private void ProcessContinue(IRContext context)
    {
        context.HandleContinue();
    }

    private void ProcessBreak(IRContext context)
    {
        context.HandleBreak();
    }

    private void ProcessReturn(Return ret, IRContext context)
    {
        if (ret.Expression is not null)
        {
            var lhs = ProcessNode(ret.Expression.RootNode, context);
            context.AddLoad(lhs);
        }
        context.AddReturn();
    }

    private void ProcessExpression(Expression expression, IRContext context)
    {
        bool noDupForIncDec = expression.RootNode is UnaryOperation unary
            && new OperationType[] { OperationType.PreInc, OperationType.PreDec, OperationType.PostInc, OperationType.PostDec }.Contains(unary.OperationType);
        ProcessNode(expression.RootNode, context, noDupForIncDec);
    }

    private IExpressionNode ProcessNode(IExpressionNode node, IRContext context, bool noDupForIncDec = false)
    {
        IExpressionNode error()
        {
            InfoProvider.AddError($"Unknown node type: `{node.Token}`", ExceptionType.InternalError, node.Token.Position);
            return null;
        }
        return node switch
        {
            BinaryOperation binOp => ParseBinaryOperation(binOp, context),
            UnaryOperation unOp => ParseUnaryOperation(unOp, context, noDupForIncDec),
            FunctionCallOperation call => ParseCallOperation(call, context),
            Terminal term => term,
            _ => error(),
        };
    }

    private IExpressionNode ParseCallOperation(FunctionCallOperation call, IRContext context)
    {
        foreach (var paramNode in call.ArgumentNodes.Reverse())
        {
            var lhs = ProcessNode(paramNode, context);
            context.AddLoad(lhs);
        }
        if (call.Callee is BinaryOperation binary)
        {
            var lhs = ProcessNode(binary.Left, context);
            context.AddLoad(lhs);
        }
        if (call is NewObjOperation)
            context.AddNew(call.ResolvedCallee);
        else
            context.AddCall(call.ResolvedCallee);
        return call;
    }

    private IExpressionNode ParseUnaryOperation(UnaryOperation unOp, IRContext context, bool noDupForIncDec = false)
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
            context.AddLoad(lhs);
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
            context.AddLoad(lhs);
        }
        return unOp;
    }

    private IExpressionNode ParseBinaryOperation(BinaryOperation binOp, IRContext context)
    {
        if (binOp.OperationType == OperationType.Cast)
        {
            var type = binOp.Left as TypeTerminal;
            context.AddCast(type);
            return binOp;
        }
        else if (binOp.OperationType != OperationType.Assign)
        {
            var lhs = ProcessNode(binOp.Left, context);
            context.AddLoad(lhs);

            var rhs = ProcessNode(binOp.Right, context);
            context.AddLoad(rhs);

            context.AddOperation(binOp.OperationType);
            return binOp;
        }
        else
        {
            var rhs = ProcessNode(binOp.Right, context);
            context.AddLoad(rhs);

            var lhs = ProcessNode(binOp.Left, context);
            context.AddAssignment(lhs);
            return lhs;
        }
    }
}

public class IRContext
{
    readonly private List<string> asm = [];
    private readonly Stack<(IRLabel, IRLabel)> loopContext = [];
    private int irLabelCounter = 0;

    public IEnumerable<string> IR => asm;

    public void AddOperation(OperationType operationType, bool noDupForIncDec = false)
    {
        switch (operationType)
        {
            case OperationType.MemberAccess:
                break;
            case OperationType.PreInc:
            case OperationType.PostInc:
                asm.Add("inc");
                break;
            case OperationType.PreDec:
            case OperationType.PostDec:
                asm.Add("dec");
                break;
            case OperationType.UnaryPlus:
                break;
            case OperationType.UnaryMinus:
                asm.Add("neg");
                break;
            case OperationType.Add:
                asm.Add("add");
                break;
            case OperationType.Sub:
                asm.Add("sub");
                break;
            case OperationType.Mul:
                asm.Add("mul");
                break;
            case OperationType.Div:
                asm.Add("div");
                break;
            case OperationType.Mod:
                asm.Add("mod");
                break;
            case OperationType.BinOr:
                asm.Add("or");
                break;
            case OperationType.BinAnd:
                asm.Add("and");
                break;
            case OperationType.Xor:
                asm.Add("xor");
                break;
            case OperationType.Inv:
                asm.Add("inv");
                break;
            case OperationType.ShiftLeft:
                asm.Add("shl");
                break;
            case OperationType.ShiftRight:
                asm.Add("shr");
                break;
            case OperationType.Not:
                asm.Add("not");
                break;
            case OperationType.And:
                asm.Add("and");
                break;
            case OperationType.Or:
                asm.Add("or");
                break;
            case OperationType.Equals:
                asm.Add("eq");
                break;
            case OperationType.NotEquals:
                asm.Add("ne");
                break;
            case OperationType.GreaterEquals:
                asm.Add("geq");
                break;
            case OperationType.LowerEquals:
                asm.Add("leq");
                break;
            case OperationType.Greater:
                asm.Add("ge");
                break;
            case OperationType.Lower:
                asm.Add("le");
                break;
            // case OperationType.Cast:
            //     break;
            //case OperationType.ArrayGet:
            //    break;
            // case OperationType.ArrayMutate:
            //     break;
            // case OperationType.Getter:
            //     break;
            // case OperationType.Setter:
            //     break;
            // case OperationType.New:
            //     break;
            // case OperationType.NewObj:
            //     break;
            // case OperationType.NewArr:
            //     break;
            // case OperationType.Assign:
            //     break;
            // case OperationType.AssignAdd:
            //     break;
            // case OperationType.AssignSub:
            //     break;
            // case OperationType.AssignMul:
            //     break;
            // case OperationType.AssignDiv:
            //     break;
            // case OperationType.AssignMod:
            //     break;
            // case OperationType.AssignBinOr:
            //     break;
            // case OperationType.AssignBinAnd:
            //     break;
            // case OperationType.AssignXor:
            //     break;
            // case OperationType.AssignShiftLeft:
            //     break;
            // case OperationType.AssignShiftRight:
            //     break;
            // case OperationType.FunctionCall:
            //     break;
            // case OperationType.MemberAccess:
            //     break;
            default:
                InfoProvider.AddError($"Unexpected operation `{operationType}`", ExceptionType.UnexpectedOperation, null);
                break;
        }
    }

    public void AddLoad(IExpressionNode lhs)
    {
        if (lhs is ConstantTerminal constTerm)
        {
            switch (constTerm.Type.Type)
            {
                case DataType.Char:
                    asm.Add($"ld_char '{constTerm.Token}'");
                    break;
                case DataType.Bool:
                    asm.Add($"ld_{constTerm.Token}");
                    break;
                case DataType.Double:
                    asm.Add($"ld_f {constTerm.Token}");
                    break;
                case DataType.I8:
                case DataType.I16:
                case DataType.I32:
                case DataType.I64:
                    asm.Add($"ld_i {constTerm.Token}");
                    break;
                case DataType.UI8:
                case DataType.UI16:
                case DataType.UI32:
                case DataType.UI64:
                    asm.Add($"ld_i {constTerm.Token}");
                    break;
                case DataType.Null:
                    asm.Add($"ld_null");
                    break;
                case DataType.String:
                    asm.Add($"ld_str {constTerm.Token}");
                    break;
            }
        }
        else if (lhs is IdentifierTerminal identifier)
        {
            if (identifier.Identifier is Field f)
            {
                asm.Add($"ld_fld {f.Class.Name}::{f.Name}");
            }
            else if (identifier.Identifier is Parameter)
            {
                asm.Add($"ld_arg {identifier.Identifier.Name}");
            }
            else if (identifier.Identifier is Variable)
            {
                asm.Add($"ld_loc {identifier.Identifier.Name}");
            }
            else
            {
                InfoProvider.AddError($"Unexpected identifier type `{identifier.Token}`", ExceptionType.UnexpectedOperation, identifier.Token.Position);
            }
        }
    }

    public void AddAssignment(IExpressionNode lhs)
    {
        if (lhs is IdentifierTerminal identifier)
        {
            if (identifier.Identifier is Field f)
            {
                asm.Add($"st_fld {f.Class.Name}::{f.Name}");
            }
            else if (identifier.Identifier is Parameter)
            {
                asm.Add($"st_arg {identifier.Identifier.Name}");
            }
            else if (identifier.Identifier is Variable)
            {
                asm.Add($"st_loc {identifier.Identifier.Name}");
            }
            else
            {
                InfoProvider.AddError($"Unexpected identifier type `{identifier.Token}`", ExceptionType.UnexpectedOperation, identifier.Token.Position);
            }
        }
    }

    public void AddCall(Method callee)
    {
        asm.Add($"call {callee.Signature}");
    }

    public void AddReturn()
    {
        asm.Add("ret");
    }

    public IRLabel CreateLabel()
    {
        return new IRLabel(irLabelCounter++);
    }

    public void PutLabel(IRLabel label)
    {
        asm.Add($"{label.Name}");
    }

    public void PushLoopContext(IRLabel startLabel, IRLabel exitLabel)
    {
        loopContext.Push((startLabel, exitLabel));
    }

    public void PopLoopContext()
    {
        loopContext.Pop();
    }

    public void HandleBreak()
    {
        var label = loopContext.Peek().Item2;
        Jump(label);
    }

    public void HandleContinue()
    {
        var label = loopContext.Peek().Item1;
        Jump(label);
    }

    public void Jump(IRLabel label)
    {
        asm.Add($"jmp {label}");
    }

    public void JumpNotEquals(IRLabel label)
    {
        asm.Add($"jne {label}");
    }

    public void JumpEquals(IRLabel label)
    {
        asm.Add($"je {label}");
    }

    public void AddDup()
    {
        asm.Add("dup");
    }

    public void AddNew(Method callee)
    {
        asm.Add($"new {callee.Signature}");
    }

    public void AddCast(TypeTerminal type)
    {
        var dataType = type.Type.Type;
        switch (dataType)
        {
            case DataType.Char:
                asm.Add("conv chat");
                break;
            case DataType.UI8:
                asm.Add("conv ui8");
                break;
            case DataType.UI16:
                asm.Add("conv ui16");
                break;
            case DataType.UI32:
                asm.Add("conv ui32");
                break;
            case DataType.UI64:
                asm.Add("conv ui64");
                break;
            case DataType.I8:
                asm.Add("conv i8");
                break;
            case DataType.I16:
                asm.Add("conv i16");
                break;
            case DataType.I32:
                asm.Add("conv i32");
                break;
            case DataType.I64:
                asm.Add("conv i64");
                break;
            case DataType.Double:
                asm.Add("conv double");
                break;
            case DataType.String:
                asm.Add("conv string");
                break;
            case DataType.Bool:
                asm.Add("conv bool");
                break;
            default:
                InfoProvider.AddError($"Unsupported conversion to `{type.TypeInfo}`", ExceptionType.IllegalCast, type.Token.Position);
                break;
        }
    }
}

public class IRLabel(int id)
{
    public string Name => $"IR_{id}";

    public override string ToString()
    {
        return Name;
    }
}