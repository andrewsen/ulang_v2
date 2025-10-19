using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Compiler.Stages;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Statements;
using System.Text;

namespace Compiler
{
    public class AstPrinter : ICompilationStage
    {
        CompilerContext context;

        public void Process(CompilerContext context)
        {
            this.context = context;
            if (!context.HasState<IEnumerable<FileNode>>())
            {
                Console.WriteLine("No AST. Nothing to print");
            }

            if (context.OutInfoFile != null)
            {
                File.WriteAllText($"{context.OutInfoFile}.ast", "");
            }

            var fileNodes = context.GetState<IEnumerable<FileNode>>();
            foreach (var fileNode in fileNodes)
            {
                PrintAst(fileNode);
            }
        }

        private void PrintAst(FileNode root)
        {
            WriteLine($"File: {root.Source.FileName}", 0);
            foreach (var container in root.Children)
            {
                if (container is ClassEntity clazz)
                    PrintClass(clazz, 2);
                else
                    WriteLine($"Unexpected top-level container: {container.GetType()}", 0);
            }
            WriteLine("", 0);
        }

        private void PrintClass(ClassEntity clazz, int indent)
        {
            WriteLine($"Class: {clazz.Name}", indent);
            WriteLine($"at: {clazz.DeclarationPosition.LineNumber}:{clazz.DeclarationPosition.LinePosition}", indent + 2);
            WriteLine("[", indent);
            WriteClassInfo(clazz, indent + 2);
            WriteLine("]", indent);
            WriteLine("{", indent);
            WriteClassEntities(clazz, indent + 2);
            WriteLine("}", indent);
        }

        private void WriteClassEntities(ClassEntity clazz, int indent)
        {
            WriteLine($"Fields:", indent);
            foreach (var field in clazz.SymbolTable.Fields)
                WriteField(field, indent + 2);

            WriteLine($"Properties:", indent);
            foreach (var property in clazz.SymbolTable.Properties)
                WriteProperty(property, indent + 2);

            WriteLine($"Methods:", indent);
            foreach (var method in clazz.SymbolTable.Methods)
                WriteMethod(method, indent + 2);
        }

        private void WriteClassInfo(ClassEntity clazz, int indent)
        {
            WriteLine($"IsDefined: {clazz.IsDefined}", indent);
            WriteLine($"Has Parent:{clazz.Parent is not null}", indent);
            if (clazz.Parent is not null)
                WriteLine($"Parent:    {clazz.Parent.Name}", indent);
            WriteLine($"Scope:     {clazz.Scope}", indent);
        }

        private void WriteField(Field field, int indent)
        {
            WriteClassMemberInfo(field, indent);
            WriteLine("Init expression:", indent);
            WriteIExpression(field.InitExpression, indent + 2);
        }

        private void WriteProperty(Property property, int indent)
        {
            WriteClassMemberInfo(property, indent);
            WriteLine($"Has getter: {property.Getter is not null}", indent);
            WriteLine($"Has setter: {property.Setter is not null}", indent);
            if (property.Getter is not null)
                WriteMethod(property.Getter, indent + 2);
            if (property.Setter is not null)
                WriteMethod(property.Setter, indent + 2);
        }

        private void WriteMethod(Method method, int indent)
        {
            WriteClassMemberInfo(method, indent);
            WriteLine($"Declaration form: {method.DeclarationForm}", indent);
            WriteLine("Signature:", indent);
            WriteLine(method.Signature, indent + 2);
            WriteLine($"Params count: {method.Parameters.Count}", indent);

            WriteCodeBlock(method.Scope, indent);
        }

        private void WriteCodeBlock(CodeBlock block, int indent)
        {
            WriteLine("{", indent);
            WriteLine($"at: {block.Position.LineNumber}:{block.Position.LinePosition}", indent + 2);
            WriteLine($"Has parent: {block.Parent is not null}", indent + 2);
            WriteLine($"Locals (count: {block.Locals.Count}):", indent);
            foreach (var local in block.Locals)
            {
                WriteVariable(local, indent + 2);
            }
            WriteLine("Body:", indent);
            WriteLine("{", indent);
            foreach (var expr in block.Expressions)
            {
                WriteIExpression(expr, indent + 2);
            }
            WriteLine("}", indent);
        }

        private void WriteVariable(Variable variable, int indent)
        {
            WriteLine($"Variable '{variable.Name}'", indent);
            WriteLine($"at: {variable.DeclarationPosition.LineNumber}:{variable.DeclarationPosition.LinePosition}", indent + 2);
            WriteLine("[", indent);
            WriteLine($"Type:       {variable.TypeInfo}", indent + 2);
            WriteLine($"IsAssigned: {variable.IsAssigned}", indent + 2);
            WriteLine($"IsConst:    {variable.IsConst}", indent + 2);
            WriteLine($"IsUsed:     {variable.IsUsed}", indent + 2);
            WriteLine("]", indent);
            WriteLine("Init expression:", indent);
            WriteIExpression(variable.InitExpression, indent + 2);
        }

        private void WriteIExpression(IExpression expression, int indent)
        {
            switch (expression)
            {
                case Expression exp:
                    WriteExpression(exp, indent);
                    break;
                case IfBlock ifExp:
                    WriteIf(ifExp, indent);
                    break;
                case ConditionalPart conditionalPart:
                    WriteConditionalPart(conditionalPart, indent);
                    break;
                case Break breakExp:
                    WriteBreak(breakExp, indent);
                    break;
                case Continue continueExp:
                    WriteContinue(continueExp, indent);
                    break;
                case While whileExp:
                    WriteWhile(whileExp, indent);
                    break;
                case For forExp:
                    WriteFor(forExp, indent);
                    break;
                case DoWhile doWhile:
                    WriteDoWhile(doWhile, indent);
                    break;
                case VariableDeclaration decl:
                    WriteVariableDeclaration(decl, indent);
                    break;
                case Return returnExp:
                    WriteReturn(returnExp, indent);
                    break;
                case CodeBlock block:
                    WriteCodeBlock(block, indent);
                    break;
            }
        }

        private void WriteFor(For forExp, int indent)
        {
            WriteLine("For:", indent);
            WriteLine($"at: {forExp.Position.LineNumber}:{forExp.Position.LinePosition}", indent + 2);

            WriteLine("Scope:", indent);
            WriteCodeBlock(forExp.Scope, indent);
            WriteLine("InitExpression:", indent);
            WriteIExpression(forExp.InitExpression, indent + 2);
            WriteLine("Condition:", indent);
            WriteIExpression(forExp.Condition, indent + 2);
            WriteLine("Iteration:", indent);
            WriteIExpression(forExp.Iteration, indent + 2);
            WriteLine("Body:", indent);
            WriteIExpression(forExp.Body, indent + 2);
            WriteLine($"Has else: {forExp.ElsePart is not null}", indent);
            if (forExp.ElsePart is not null)
                WriteIExpression(forExp.ElsePart, indent + 2);
        }

        private void WriteIf(IfBlock ifExp, int indent)
        {
            WriteLine("IfBlock:", indent);
            WriteLine($"at: {ifExp.Position.LineNumber}:{ifExp.Position.LinePosition}", indent + 2);
            foreach (var conditionalPart in ifExp.ConditionBlockList)
            {
                WriteConditionalPart(conditionalPart, indent + 2);
            }
            WriteLine($"Has else: {ifExp.ElsePart is not null}", indent);
            if (ifExp.ElsePart is not null)
                WriteIExpression(ifExp.ElsePart, indent + 2);
        }

        private void WriteConditionalPart(ConditionalPart conditionalPart, int indent)
        {
            WriteLine("ConditionalPart:", indent);
            WriteLine($"at: {conditionalPart.Position.LineNumber}:{conditionalPart.Position.LinePosition}", indent + 2);
            WriteLine("Condition:", indent);
            WriteIExpression(conditionalPart.Condition, indent + 2);
            WriteLine("Body:", indent);
            WriteIExpression(conditionalPart.Body, indent + 2);
        }

        private void WriteBreak(Break breakExp, int indent)
        {
            WriteLine("Break:", indent);
            WriteLine($"at: {breakExp.Position.LineNumber}:{breakExp.Position.LinePosition}", indent + 2);
        }

        private void WriteContinue(Continue continueExp, int indent)
        {
            WriteLine("Continue:", indent);
            WriteLine($"at: {continueExp.Position.LineNumber}:{continueExp.Position.LinePosition}", indent + 2);
        }

        private void WriteWhile(While whileExp, int indent)
        {
            WriteLine("While:", indent);
            WriteLine($"at: {whileExp.Position.LineNumber}:{whileExp.Position.LinePosition}", indent + 2);
            WriteLine("Condition:", indent);
            WriteIExpression(whileExp.Condition, indent + 2);
            WriteLine("Body:", indent);
            WriteIExpression(whileExp.Body, indent + 2);
            WriteLine($"Has else: {whileExp.ElsePart is not null}", indent);
            if (whileExp.ElsePart is not null)
                WriteIExpression(whileExp.ElsePart, indent + 2);
        }

        private void WriteDoWhile(DoWhile doWhile, int indent)
        {
            WriteLine("DoWhile:", indent);
            WriteLine($"at: {doWhile.Position.LineNumber}:{doWhile.Position.LinePosition}", indent + 2);
            WriteLine("Condition:", indent);
            WriteIExpression(doWhile.Condition, indent + 2);
            WriteLine("Body:", indent);
            WriteIExpression(doWhile.Body, indent + 2);
        }

        private void WriteVariableDeclaration(VariableDeclaration decl, int indent)
        {
            WriteLine("Declaration:", indent);
            WriteLine($"at: {decl.Position.LineNumber}:{decl.Position.LinePosition}", indent + 2);
            WriteLine("Variable:", indent + 2);
            WriteVariable(decl.Variable, indent + 2);
            WriteLine("Init expression:", indent + 2);
            if (decl.InitExptession is not null)
                WriteExpression(decl.InitExptession, indent + 4);
            else
                WriteLine("none", indent + 4);
        }

        private void WriteReturn(Return returnExp, int indent)
        {
            WriteLine("Return:", indent);
            WriteLine($"at: {returnExp.Position.LineNumber}:{returnExp.Position.LinePosition}", indent + 2);
            if (returnExp.Expression is not null)
                WriteExpression(returnExp.Expression, indent + 2);
        }

        private void WriteExpression(Expression exp, int indent)
        {
            WriteNode(exp.RootNode, indent);
        }

        private void WriteNode(IExpressionNode node, int indent)
        {
            switch (node)
            {
                case Terminal term:
                    WriteTerminal(term, indent);
                    break;
                case UnaryOperation unOp:
                    WriteUnaryOperation(unOp, indent);
                    break;
                case BinaryOperation binOp:
                    WriteBinaryOperation(binOp, indent);
                    break;
                case FunctionCallOperation call:
                    WriteFunctionCallOperation(call, indent);
                    break;
            }
        }

        private void WriteFunctionCallOperation(FunctionCallOperation call, int indent)
        {
            WriteLine("C:", indent);
            WriteNode(call.Callee, indent + 2);
            WriteLine($"P (count: {call.ArgumentNodes.ToList().Count}):", indent + 1);
            foreach (var param in call.ArgumentNodes)
            {
                WriteNode(param, indent + 2);
            }
        }

        private void WriteBinaryOperation(BinaryOperation binOp, int indent)
        {
            WriteLine($"B: {binOp.Token}", indent);
            WriteLine("L:", indent + 1);
            WriteNode(binOp.Left, indent + 2);
            WriteLine("R:", indent + 1);
            WriteNode(binOp.Right, indent + 2);
        }

        private void WriteUnaryOperation(UnaryOperation unOp, int indent)
        {
            WriteLine($"U: {unOp.Token}", indent);
            WriteLine("L:", indent + 1);
            WriteNode(unOp.Left, indent + 2);
        }

        private void WriteTerminal(Terminal term, int indent)
        {
            WriteLine($"T: {term.Token}", indent);
        }

        private void WriteClassMemberInfo(ClassMemberEntity member, int indent)
        {
            WriteLine($"{member.GetType().Name} '{member.Name}'", indent);
            WriteLine($"at: {member.DeclarationPosition.LineNumber}:{member.DeclarationPosition.LinePosition}", indent + 2);
            WriteLine("[", indent);
            WriteLine($"Type:     {member.TypeInfo}", indent + 2);
            WriteLine($"IsStatic: {member.EntityModifiers.HasFlag(ClassEntityModifiers.Static)}", indent + 2);
            WriteLine($"IsConst:  {member.EntityModifiers.HasFlag(ClassEntityModifiers.Const)}", indent + 2);
            WriteLine($"IsNative: {member.EntityModifiers.HasFlag(ClassEntityModifiers.Native)}", indent + 2);
            WriteLine($"IsCtor:   {member.EntityModifiers.HasFlag(ClassEntityModifiers.Constructor)}", indent + 2);
            WriteLine("]", indent);
        }

        private void Write(string message, int indent)
        {
            Console.Write(new string(' ', indent) + message);
        }

        private void WriteLine(string message, int indent)
        {
            var line = new string(' ', indent) + message;
            Console.WriteLine(line);

            var outFile = context?.OutInfoFile;
            if (!string.IsNullOrEmpty(outFile))
            {
                File.AppendAllText($"{outFile}.ast", line + Environment.NewLine);
            }
        }
    }
}
