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
        foreach (var expr in method.Scope.Expressions)
        {
            VerifyExpression(expr, method.Scope);
        }
    }

    private void VerifyExpression(IExpression expression, CodeBlock scope)
    {
        switch (expression)
        {
            case Expression expr:
                AssignExpressionType(expr, scope);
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
        var methodReturnType = scope.MethodContext.Type;

        if (returnExp.Expression.RootNode is null)
        {
            returnExp.Expression.Type = typeRegistry.FindType(Alphabet.TYPE_VOID);
        }
        else
        {
            AssignExpressionType(returnExp.Expression, scope);
        }

        if (!returnExp.Expression.Type.ExactlyMatches(methodReturnType)
            && !returnExp.Expression.Type.CanBeCastedTo(methodReturnType))
        {
            InfoProvider.AddError($"Return type doesn't match method's type", ExceptionType.ReturnTypeMismatch, returnExp.Position);
        }
    }

    private void ProcessDoWhile(DoWhile doWhile, CodeBlock scope)
    {
        throw new NotImplementedException();
    }

    private void ProcessFor(For forExp, CodeBlock scope)
    {
        throw new NotImplementedException();
    }

    private void ProcessWhile(While whileExp, CodeBlock scope)
    {
        throw new NotImplementedException();
    }

    private void ProcessContinue(Continue continueExp, CodeBlock scope)
    {
        throw new NotImplementedException();
    }

    private void ProcessBreak(Break breakExp, CodeBlock scope)
    {
        throw new NotImplementedException();
    }

    private void ProcessIf(IfBlock ifExp, CodeBlock scope)
    {
        throw new NotImplementedException();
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
            AssignExpressionType(expr, scope);
            if (declaration.Variable.Type is not null)
            {
                VerifyTypesMatch(declaration.Variable.Type, expr, scope);
            }
            else
            {
                declaration.Variable.Type = expr.Type;
            }
        }

        if (declaration.Variable.Type is null)
        {
            InfoProvider.AddError(
                $"Variable {declaration.Variable.Name} must have either explicit type defined, or init expression",
                ExceptionType.VariableRedefinition,
                declaration.Position
            );
        }

        scope.Locals.Add(declaration.Variable);
    }
}