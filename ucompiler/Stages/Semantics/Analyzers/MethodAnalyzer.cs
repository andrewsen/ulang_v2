using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Compiler;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Statements;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Semantics;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Semantics.Analyzers;

public class MethodAnalyzer : AnalyzerBase
{
    private readonly Method method;
    private readonly Stack<ILoop> loopStack = new();

    public MethodAnalyzer(Method method, TypeRegistry typeRegistry)
    {
        this.method = method;
        this.typeRegistry = typeRegistry;
    }

    public void Verify()
    {
        void reportEntrypointRedefinition()
        {
            InfoProvider.AddWarning("Entrypoint redefinition", ExceptionType.EntrypointRedefinition, method.Name.Position);
            InfoProvider.AddInfo("Previously defined here:", ExceptionType.None, CompilerContext.Context.Entrypoint.Name.Position);
        }

        if (method.EntityModifiers.HasFlag(ClassEntityModifiers.Static) && method.Name == "Main")
        {
            if (method.Parameters.Count == 0)
            {
                if (CompilerContext.Context.Entrypoint != null)
                {
                    reportEntrypointRedefinition();
                }
                CompilerContext.Context.Entrypoint = method;
            }
            else if (method.Parameters.Count == 1 && method.Parameters[0].Type is ArrayType arr
                && arr.Dimensions == 1 && arr.InnerType.Type == DataType.String)
            {
                if (CompilerContext.Context.Entrypoint != null)
                {
                    reportEntrypointRedefinition();
                }
                CompilerContext.Context.Entrypoint = method;
            }
        }

        foreach (var expr in method.Scope.Expressions)
        {
            VerifyExpression(expr, method.Scope);
        }
    }

    private void WithLoopContext(ILoop loop, Action action)
    {
        loopStack.Push(loop);
        action?.Invoke();
        loopStack.Pop();
    }

    private void VerifyExpression(IExpression expression, CodeBlock scope)
    {
        switch (expression)
        {
            case Expression expr:
                AnalyzeExpression(expr, scope, discardResult: true);
                break;
            case IfBlock ifExp:
                ProcessIf(ifExp, scope);
                break;
            //case ConditionalPart conditionalPart:
            //    WriteConditionalPart(conditionalPart, indent);
            //    break;
            case Break breakExp:
                ProcessBreak(breakExp, scope);
                break;
            case Continue continueExp:
                ProcessContinue(continueExp, scope);
                break;
            case While whileExp:
                ProcessWhile(whileExp, scope);
                break;
            case For forExp:
                ProcessFor(forExp, scope);
                break;
            case DoWhile doWhile:
                ProcessDoWhile(doWhile, scope);
                break;
            case VariableDeclaration decl:
                ProcessVariableDeclaration(decl, scope);
                break;
            case Return returnExp:
                ProcessReturn(returnExp, scope);
                break;
            case CodeBlock block:
                ProcessCodeBlock(block, scope);
                break;
        }
    }

    private void ProcessCodeBlock(CodeBlock block, CodeBlock _)
    {
        foreach (var expr in block.Expressions)
        {
            VerifyExpression(expr, block);
        }
    }

    private void ProcessReturn(Return returnExp, CodeBlock scope)
    {
        var methodReturnType = scope.MethodScope.Type;

        if (returnExp.Expression?.RootNode is null)
        {
            returnExp.Expression = new Expression(new VoidNode { Type = typeRegistry.FindType(Alphabet.TYPE_VOID) }, returnExp.Position);
        }
        else
        {
            AnalyzeExpression(returnExp.Expression, scope);
        }

        if (!returnExp.Expression.Type.ExactlyMatches(methodReturnType)
            && !returnExp.Expression.Type.CanBeCastedTo(methodReturnType))
        {
            InfoProvider.AddError($"Return type doesn't match method's type", ExceptionType.ReturnTypeMismatch, returnExp.Position);
        }
    }

    private void ProcessDoWhile(DoWhile doWhile, CodeBlock scope)
    {
        WithLoopContext(doWhile, () => VerifyExpression(doWhile.Body, scope));

        VerifyTypesMatch(typeRegistry.FindType(Alphabet.TYPE_BOOL), doWhile.Condition, scope);
    }

    private void ProcessFor(For forExp, CodeBlock _)
    {
        if (forExp.InitExpression is not null)
        {
            VerifyExpression(forExp.InitExpression, forExp.Scope);
        }

        if (forExp.Condition is not null)
        {
            AnalyzeExpression(forExp.Condition, forExp.Scope);
            VerifyTypesMatch(typeRegistry.FindType(Alphabet.TYPE_BOOL), forExp.Condition, forExp.Scope);
        }

        if (forExp.Iteration is not null)
        {
            AnalyzeExpression(forExp.Iteration, forExp.Scope, discardResult: true);
        }

        WithLoopContext(forExp, () => VerifyExpression(forExp.Body, forExp.Scope));
    }

    private void ProcessWhile(While whileExp, CodeBlock scope)
    {
        VerifyTypesMatch(typeRegistry.FindType(Alphabet.TYPE_BOOL), whileExp.Condition, scope);
        WithLoopContext(whileExp, () => VerifyExpression(whileExp.Body, scope));
    }

    private void ProcessContinue(Continue continueExp, CodeBlock _)
    {
        if (loopStack.Count == 0)
        {
            InfoProvider.AddError("`continue` is located outside of a loop", ExceptionType.ContinueOutsideLoop, continueExp.Position);
        }
        continueExp.ParentLoop = loopStack.Peek();
    }

    private void ProcessBreak(Break breakExp, CodeBlock _)
    {
        if (loopStack.Count == 0)
        {
            InfoProvider.AddError("`continue` is located outside of a loop", ExceptionType.BreakOutsideLoop, breakExp.Position);
        }
        breakExp.ParentLoop = loopStack.Peek();
    }

    private void ProcessIf(IfBlock ifExp, CodeBlock scope)
    {
        foreach (var conditionalPart in ifExp.ConditionBlockList)
        {
            AnalyzeExpression(conditionalPart.Condition, scope);
            VerifyTypesMatch(typeRegistry.FindType(Alphabet.TYPE_BOOL), conditionalPart.Condition, scope);
            VerifyExpression(conditionalPart.Body, scope);
        }

        if (ifExp.ElsePart is not null)
        {
            VerifyExpression(ifExp.ElsePart, scope);
        }
    }

    private void ProcessVariableDeclaration(VariableDeclaration declaration, CodeBlock scope)
    {
        if (scope.Locals.Any(v => v.Name == declaration.Variable.Name))
        {
            var local = scope.Locals.Find(v => v.Name == declaration.Variable.Name);
            InfoProvider.AddError($"Variable {declaration.Variable.Name} already defined", ExceptionType.VariableRedefinition, declaration.Position);
            InfoProvider.AddInfo("previously defined here:", ExceptionType.AdditionalInfo, local.DeclarationPosition);
        }

        if (declaration.Variable.TypeInfo is not null)
        {
            declaration.Variable.Type = CreateTypeFromInfo(declaration.Variable.TypeInfo, declaration.Position);
        }

        if (declaration.InitExptession is {} expr)
        {
            AnalyzeExpression(expr, scope);
            if (declaration.Variable.Type is not null)
            {
                VerifyTypesMatch(declaration.Variable.Type, expr, scope);
            }
            else
            {
                declaration.Variable.Type = expr.Type;
            }
            IExpressionNode assignNode = new BinaryOperation(OperationType.Assign)
            {
                Left = new IdentifierTerminal(declaration.Variable.Name, declaration.Variable),
                Right = declaration.InitExptession.RootNode,
                Type = declaration.Variable.Type
            };

            declaration.InitExptession.RootNode = assignNode;
        }

        if (declaration.Variable.Type is null)
        {
            InfoProvider.AddError(
                $"Variable {declaration.Variable.Name} must have either explicit type defined, or init expression",
                ExceptionType.VariableRedefinition,
                declaration.Position
            );
        }

        method.AddLocal(declaration.Variable);
        scope.Locals.Add(declaration.Variable);
    }
}