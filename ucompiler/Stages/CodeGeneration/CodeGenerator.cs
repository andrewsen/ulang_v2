using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Compiler.Logger;
using Compiler.Stages.CodeGeneration.IR;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Statements;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration;

public class CodeGenerator : ICompilationStage
{
    private CompilerContext context;
    private int irValueCounter = 0;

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
                        ParseClass(clazz);
                        break;
                }
            }
        }
    }

    private void ParseClass(ClassEntity clazz)
    {
        DumpLine($"class {clazz.Name} .{clazz.Scope.ToString().ToLower()}", 0);
        foreach (var entity in clazz.SymbolTable.AllMembers)
        {
            switch (entity)
            {
                case Method method:
                    ParseMethod(method, 4);
                    break;
                case Property porp:
                    break;
                case Field field:
                    break;
            }
        }
    }

    private void ParseMethod(Method method, int indent)
    {
        irValueCounter = 0;
        var irCode = ParseScope(method.Scope);
        DumpLine($"{method.Signature}", indent);
        DumpLine("{", indent);
        DumpIrCode(method, irCode, indent+2);
        DumpLine("}", indent);
    }

    private void DumpIrCode(Method method, List<IROperation> irCode, int indent)
    {
        foreach (var op in irCode)
        {
            if (op is IRSwitch irSwitch)
            {
                DumpLine($"switch[{irSwitch.OpCode.AsString()}]", indent);
                DumpLine("{", indent);
                
                DumpIrCode(method, irSwitch.Operations, indent+2);

                if (irSwitch.PostCondition is not null)
                {
                    DumpLine($"}} [{irSwitch.PostCondition}]", indent);
                }
                else
                {
                    DumpLine("}", indent);
                }

            }
            else if (op is IRCondition irCond)
            {
                DumpLine($"{irCond.OpCode.AsString()}[{irCond.Result}]", indent);
                DumpLine("{", indent);
                DumpIrCode(method, irCond.Operations, indent+2);
                DumpLine("}", indent);
            }
            else
            {
                string line;
                if (op.OpCode != IROpCodes.Assign)
                {
                    line = $"{op.Result} = {op.OpCode.AsString()} ";
                }
                else
                {
                    line = $"{op.Result} = ";
                }
                line += string.Join(' ', op.Parameters.Select(p => p.ToString()));
                DumpLine(line, indent);
            }
        }
    }

    private List<IROperation> ParseScope(CodeBlock scope)
    {
        List<IROperation> irOperations = new();
        foreach(var item in scope.Expressions)
        {
            switch (item)
            {
                case Expression expression:
                    ParseExpression(expression, irOperations);
                    break;
                case Return ret:
                    ParseReturn(ret, irOperations);
                    break;
                case Break:
                    irOperations.Add(new IROperation(IROpCodes.Break, null));
                    break;
                case Continue:
                    irOperations.Add(new IROperation(IROpCodes.Continue, null));
                    break;
                case IfBlock ifBlock:
                    ParseIf(ifBlock, irOperations);
                    break;
                case While whileLoop:
                    ParseWhile(whileLoop, irOperations);
                    break;
                case DoWhile doWhileLoop:
                    ParseDoWhile(doWhileLoop, irOperations);
                    break;
                case For forLoop:
                    ParseFor(forLoop, irOperations);
                    break;
                case VariableDeclaration decl:
                    ParseVariableDeclaration(decl, irOperations);
                    break;
                // TODO: For loop, variable declatarion
            }
        }
        return irOperations;
    }

    private void ParseVariableDeclaration(VariableDeclaration decl, List<IROperation> irOperations)
    {
        if (decl.InitExptession is not null)
            ParseExpression(decl.InitExptession, irOperations);
    }

    private void ParseFor(For forLoop, List<IROperation> irOperations)
    {
        throw new NotImplementedException();
    }

    private void ParseWhile(While whileLoop, List<IROperation> irOperations)
    {
        IRSwitch irSwitch = new(IROpCodes.While);

        var conditionResult = ParseExpression(whileLoop.Condition, irSwitch.Operations);
        if (whileLoop.Body is CodeBlock block)
        {
            var blockOps = ParseScope(block);
            irSwitch.Operations.Add(new IRCondition(IROpCodes.While, conditionResult, blockOps));
        }
        else if (whileLoop.Body is Expression expr)
        {
            var blockOps = new List<IROperation>();
            ParseExpression(expr, blockOps);
            irSwitch.Operations.Add(new IRCondition(IROpCodes.While, conditionResult, blockOps));
        }
        irOperations.Add(irSwitch);
    }

    private void ParseDoWhile(DoWhile doWhileLoop, List<IROperation> irOperations)
    {
        IRSwitch irSwitch = new(IROpCodes.DoWhile);

        if (doWhileLoop.Body is CodeBlock block)
        {
            var blockOps = ParseScope(block);
            irSwitch.Operations.Add(new IRCondition(IROpCodes.DoWhile, null, blockOps));
        }
        else if (doWhileLoop.Body is Expression expr)
        {
            var blockOps = new List<IROperation>();
            ParseExpression(expr, blockOps);
            irSwitch.Operations.Add(new IRCondition(IROpCodes.DoWhile, null, blockOps));
        }
        var conditionResult = ParseExpression(doWhileLoop.Condition, irSwitch.Operations);
        irSwitch.PostCondition = conditionResult;
        irOperations.Add(irSwitch);
    }

    private void ParseIf(IfBlock ifBlock, List<IROperation> irOperations)
    {
        IRSwitch irSwitch = new(IROpCodes.If);

        var ifPart = ifBlock.ConditionBlockList.First();
        ParseSingleCondition(IROpCodes.If, ifPart, irSwitch.Operations);

        foreach (var elseIf in ifBlock.ConditionBlockList.Skip(1))
        {
            ParseSingleCondition(IROpCodes.ElseIf, elseIf, irSwitch.Operations);
        }

        if (ifBlock.ElsePart is not null)
        {
            if (ifBlock.ElsePart is CodeBlock block)
            {
                var blockOps = ParseScope(block);
                irSwitch.Operations.Add(new IRCondition(IROpCodes.Else, null, blockOps));
            }
            else if (ifBlock.ElsePart is Expression expr)
            {
                var blockOps = new List<IROperation>();
                ParseExpression(expr, blockOps);
                irSwitch.Operations.Add(new IRCondition(IROpCodes.Else, null, blockOps));
            }
        }
        irOperations.Add(irSwitch);
    }

    private void ParseSingleCondition(IROpCodes opCode, ConditionalPart conditionalPart, List<IROperation> irOperations)
    {
        var conditionResult = ParseExpression(conditionalPart.Condition, irOperations);

        if (conditionalPart.Body is CodeBlock block)
        {
            var blockOps = ParseScope(block);
            irOperations.Add(new IRCondition(opCode, conditionResult, blockOps));
        }
        else if (conditionalPart.Body is Expression expr)
        {
            var blockOps = new List<IROperation>();
            ParseExpression(expr, blockOps);
            irOperations.Add(new IRCondition(opCode, conditionResult, blockOps));
        }
    }

    private void ParseReturn(Return ret, List<IROperation> irOperations)
    {
        if (ret.Expression.RootNode is not VoidNode)
        {
            ParseExpression(ret.Expression, irOperations);
        }
        irOperations.Add(new IROperation(IROpCodes.Ret, null));
    }

    private IRValue ParseExpression(Expression expression, List<IROperation> irOperations)
    {
        return ParseNode(expression.RootNode, irOperations);
    }

    private IRValue ParseNode(IExpressionNode node, List<IROperation> irOperations)
    {
        IRValue error()
        {
            InfoProvider.AddError($"Unknown node type: `{node.Token}`", ExceptionType.InternalError, SourcePosition.None);
            return null;
        }
        return node switch
        {
            BinaryOperation binOp =>
                ParseBinaryOperation(binOp, irOperations),
            UnaryOperation unOp =>
                ParseUnaryOperation(unOp, irOperations),
            FunctionCallOperation call =>
                ParseCallOperation(call, irOperations),
            Terminal term =>
                ParseTerminal(term, irOperations),
            VoidNode => null,
            _ => error()
        };
    }

    private IRValue ParseTerminal(Terminal term, List<IROperation> irOperations)
    {
        //if (irOperations.LastOrDefault()?.OpCode == IROpCodes.Assign)
        //{
        //    return irOperations.Last().Result;
        //}
        return term switch
        {
            IdentifierTerminal identifier => new IRValue(identifier),
            //IdentifierTerminal identifier => ParseIdentifierTerminal(identifier, irOperations),
            ConstantTerminal constant => new IRValue(constant),
            TypeTerminal type => new IRValue(type),
        };
    }

    private IRValue ParseIdentifierTerminal(IdentifierTerminal identifier, List<IROperation> irOperations)
    {
        var result = CreateIRValue();
        switch (identifier.Identifier)
        {
            case Variable variable:
                irOperations.Add(new IROperation(IROpCodes.LdLoc, result, new IRValue(identifier)));
                break;
            case Field field:
                irOperations.Add(new IROperation(IROpCodes.LdFld, result, new IRValue(identifier)));
                break;
        }
        return result;
    }

    private IRValue ParseCallOperation(FunctionCallOperation call, List<IROperation> irOperations)
    {
        var arguments = call.ArgumentNodes.Select(a => ParseNode(a, irOperations)).ToList();
        var callee = ParseNode(call.Callee, irOperations);
        var result = CreateIRValue();
        arguments.Insert(0, callee);
        irOperations.Add(new IROperation(call.OperationType.ToOpCode(), result, arguments.ToArray()));
        return result;
    }

    private IRValue ParseBinaryOperation(BinaryOperation binOp, List<IROperation> irOperations)
    {
        var leftValue = ParseNode(binOp.Left, irOperations);
        var rightValue = ParseNode(binOp.Right, irOperations);
        if (binOp.OperationType != OperationType.Assign)
        {
            var result = CreateIRValue();
            irOperations.Add(new IROperation(binOp.OperationType.ToOpCode(), result, leftValue, rightValue));
            return result;
        }
        else
        {
            irOperations.Add(new IROperation(binOp.OperationType.ToOpCode(), leftValue, rightValue));
            return leftValue;
        }
    }

    private IRValue ParseUnaryOperation(UnaryOperation unOp, List<IROperation> irOperations)
    {
        // TODO: Handle inc/dec properly
        var operand = ParseNode(unOp.Left, irOperations);
        var result = CreateIRValue();
        irOperations.Add(new IROperation(unOp.OperationType.ToOpCode(), result, operand));
        return result;
    }

    private IRValue CreateIRValue()
    {
        return new IRValue(irValueCounter++);
    }

    private static void Dump(string str, int indent)
    {
        Console.Write(new string(' ', indent) + str);
    }

    private static void DumpLine(string str, int indent)
    {
        Console.WriteLine(new string(' ', indent) + str);
    }
}