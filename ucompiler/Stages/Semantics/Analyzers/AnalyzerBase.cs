using System;
using System.Linq;
using Compiler;
using Compiler.Logger;
using Compiler.Stages.Parsing;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Semantics;
using Compiler.Stages.Semantics.Extensions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Semantics.Analyzers;

public abstract class AnalyzerBase
{
    protected TypeRegistry typeRegistry;
    
    protected IType CreateTypeFromInfo(TypeInfo typeInfo, SourcePosition declarationPosition)
    {
        IType targetType;
        if (typeInfo.ClassPath.Count == 1 && PrimaryType.IsPrimaryType(typeInfo.ClassPath.First()))
        {
            targetType = new PrimaryType(typeInfo.ClassPath.First());
        }
        else
        {
            var clazz = typeRegistry.ResolveClass(typeInfo.ClassPath);
            if (clazz is null)
                InfoProvider.AddError($"Undefined type `{typeInfo}`", ExceptionType.UndefinedType, declarationPosition);
            targetType = clazz;
        }

        if (typeInfo.Dimensions > 1)
            return new ArrayType(targetType, typeInfo.Dimensions);
        return targetType;
    }

    protected void VerifyTypesMatch(IType type, Expression expression, IScope scope)
    {
        if (expression.Type is null)
            AssignExpressionType(expression, scope);

        if (expression.Type.ExactlyMatches(type))
            return;

        if (expression.Type.CanBeCastedTo(type))
        {
            //expression.RootNode = CreateCastNode(expression.RootNode, type);
            return;
        }

        InfoProvider.AddError($"Type of the expression can't be casted to `{type}`", ExceptionType.IllegalType, expression.Position);
    }

    protected void AssignExpressionType(Expression expression, IScope scope)
    {
        if (expression.RootNode is null)
        {
            InfoProvider.AddError("Expression is empty", ExceptionType.EmptyExpression, expression.Position);
        }
        expression.RootNode = AssignNodeType(expression.RootNode, scope);
    }

    protected IExpressionNode AssignNodeType(IExpressionNode node, IScope scope)
    {
        return node switch
        {
            Terminal term => AssignTerminalType(term, scope),
            UnaryOperation unOp => AssignUnaryOperationType(unOp, scope),
            BinaryOperation binOp => AssignBinaryOperationType(binOp, scope),
            FunctionCallOperation funcCall => AssignFunctionCallType(funcCall, scope),
            _ => new Func<IExpressionNode>(() =>
            {
                InfoProvider.AddError($"Unknown expression node type `{node.GetType().Name}`", ExceptionType.InternalError, node.Token.Position);
                return null;
            })()
        };
    }

    protected IExpressionNode AssignTerminalType(Terminal term, IScope scope)
    {
        if (term is TypeTerminal typeTerminal)
        {
            term.Type = CreateTypeFromInfo(typeTerminal.TypeInfo, term.Token.Position);
            return term;
            //var type = typeRegistry.FindType(term.Token);
            //if (type is not null)
            //{
            //    return new TypeTerminal(term.Token, type);
            //}
        }
        if (term.Token.IsIdentifier())
        {
            var identifiers = scope.FindDeclarations(term.Token)
                .Where(e => e is Field or Variable or Property)
                .ToList();
            if (identifiers.Count == 1)
            {
                return new IdentifierTerminal(term.Token, identifiers[0]);
            }
            else if (identifiers.Count > 1)
            {
                InfoProvider.AddError($"Multiple definitions of `{term.Token}` were found", ExceptionType.AmbigiousIdentifier, term.Token.Position);
                foreach (var identifier in identifiers)
                {
                    InfoProvider.AddInfo($"\tdeclared here", ExceptionType.AdditionalInfo, identifier.DeclarationPosition);
                }
            }
            InfoProvider.AddError($"Undeclared identifier `{term.Token}`", ExceptionType.UndeclaredIdentifier, term.Token.Position);
            return null;
        }

        if (term.Token.IsConstant())
        {
            return new ConstantTerminal(term.Token);
        }

        InfoProvider.AddError($"Unrecognized terminal type `{term.Token.Type}`", ExceptionType.InternalError, term.Token.Position);
        return null;
    }

    protected IExpressionNode AssignUnaryOperationType(UnaryOperation unOp, IScope scope)
    {
        unOp.Left = AssignNodeType(unOp.Left, scope);

        var resultType = TypeMatrices.OperationVectorLUT[unOp.OperationType][(int)unOp.Left.Type.Type];

        if (unOp.IsMutating())
        {
            VerifyAssignable(unOp.Left, scope);
        }

        if (resultType == DataType.Null)
        {
            InfoProvider.AddError($"`{unOp.Token}` operation can't be applied to an operand with the type `{unOp.Left.Type.Type}`",
                ExceptionType.IllegalType,
                unOp.Token.Position);
        }

        unOp.Type = new PrimaryType(resultType);

        return unOp;
    }

    protected IExpressionNode AssignBinaryOperationType(BinaryOperation binOp, IScope scope)
    {
        if (binOp.IsAssignmentShortForm())
            binOp = ExpandShortAssignment(binOp, scope);

        binOp.Left = AssignNodeType(binOp.Left, scope);

        if (binOp.OperationType != OperationType.MemberAccess)
        {
            binOp.Right = AssignNodeType(binOp.Right, scope);
        }
        else
        {
            binOp.Right = AssignNodeType(binOp.Right, GetScopeForMemberAccess(binOp.Left, scope));
        }

        var resultType = TypeMatrices.OperationMatrixLUT[binOp.OperationType][(int)binOp.Left.Type.Type, (int)binOp.Right.Type.Type];

        if (binOp.OperationType == OperationType.MemberAccess)
        {
            binOp.Type = binOp.Right.Type;
            return binOp;
        }
        else if (binOp.OperationType == OperationType.Assign)
        {
            VerifyAssignable(binOp.Left, scope);
        }
        else if (binOp.OperationType == OperationType.Cast)
        {
            if (binOp.Right is not TypeTerminal type)
            {
                InfoProvider.AddError($"Type expected, got `{binOp.Right.Token}`",
                    ExceptionType.IllegalCast,
                    binOp.Token.Position);
            }
            else
            {
                VerifyCastable(binOp.Left, type, binOp.Token.Position);
            }
        }
        else if (resultType == DataType.Null)
        {
            InfoProvider.AddError($"`{binOp.Token}` operation can't be applied to operands with types `{binOp.Left.Type.Type}` and `{binOp.Right.Type.Type}`",
                ExceptionType.IllegalType,
                binOp.Token.Position);
        }

        binOp.Type = new PrimaryType(resultType);
        return binOp;
    }

    protected IScope GetScopeForMemberAccess(IExpressionNode node, IScope scope)
    {
        bool isStaticScope = node is TypeTerminal;

        if (node.Type is ClassEntity clazz)
        {
            if (clazz.ExactlyMatches(scope.Class))
            {
                // TODO: If node type is parent of current scope's type - add access to protected members
                return clazz.GetLimitedScope(AccessModifier.Private, isStaticScope);
            }
            return clazz.GetLimitedScope(AccessModifier.Public, isStaticScope);
        }
        InfoProvider.AddError($"Can't resolve scope for member access", ExceptionType.InternalError, node.Token.Position);
        return null;
    }

    protected void VerifyCastable(IExpressionNode left, TypeTerminal type, SourcePosition position)
    {
        if (!left.Type.CanBeCastedTo(type.Type))
            InfoProvider.AddError($"Can't cast expression to type `{type.Token}`", ExceptionType.IllegalCast, position);
    }

    protected BinaryOperation ExpandShortAssignment(BinaryOperation binOp, IScope scope)
    {
        OperationType expandShortAssignment(OperationType shortAssign) => shortAssign switch
        {
            OperationType.AssignAdd => OperationType.Add,
            OperationType.AssignBinAnd => OperationType.BinAnd,
            OperationType.AssignBinOr => OperationType.BinOr,
            OperationType.AssignDiv => OperationType.Div,
            OperationType.AssignMod => OperationType.Mod,
            OperationType.AssignMul => OperationType.Mul,
            OperationType.AssignShiftLeft => OperationType.ShiftLeft,
            OperationType.AssignShiftRight => OperationType.ShiftRight,
            OperationType.AssignXor => OperationType.Xor,
            _ => throw new InternalException($"Unknown short assignment form: `{shortAssign}`", binOp.Token.Position)
        };

        BinaryOperation rootOp = new(OperationType.Assign)
        {
            Left = binOp.Left,
            Right = new BinaryOperation(expandShortAssignment(binOp.OperationType))
        };
        rootOp.Left = binOp.Left;
        rootOp.Right = binOp.Right;
        return rootOp;
    }

    protected IExpressionNode AssignFunctionCallType(FunctionCallOperation funcCall, IScope scope)
    {
        // TODO: Add indirect function call support
        if (funcCall.Callee is not Terminal)
        {
            InfoProvider.AddError("Indirect function calls are not supported currently", ExceptionType.NotImplemented, funcCall.Callee.Token.Position);
        }

        var typedArgs = funcCall.ArgumentNodes
            .Select(node => AssignNodeType(node, scope))
            .ToList();

        funcCall.ArgumentNodes.Clear();
        typedArgs.ForEach(p => funcCall.ArgumentNodes.Add(p));

        var foundMethods = scope.FindDeclarations(funcCall.Callee.Token)
            .OfType<Method>()
            .ToList();

        var methodsMatch = foundMethods.Where(m => m.ExactlyMatchesArguments(typedArgs)).ToList();

        if (methodsMatch.Count == 0)
        {
            methodsMatch = foundMethods.Where(m => m.MatchesArgumentsByCast(typedArgs)).ToList();
        }

        if (methodsMatch.Count > 1)
        {
            InfoProvider.AddError(
                $"Ambigious overload found on invocation {funcCall.Callee.Token}",
                ExceptionType.AmbigiousOverload,
                funcCall.Callee.Token.Position);
            foreach (var overloadedMehod in methodsMatch)
            {
                InfoProvider.AddInfo($"From here: {overloadedMehod.Signature}", ExceptionType.AdditionalInfo, overloadedMehod.DeclarationPosition);
            }
        }

        if (methodsMatch.FirstOrDefault() is { } m)
        {
            funcCall.ResolvedCallee = m;
            funcCall.Type = m.Type;
            return funcCall;
        }

        // No method found
        // TODO: Add some method stub to continue gracefully?
        return funcCall;
    }

    protected void VerifyAssignable(IExpressionNode node, IScope scope)
    {
        if (node is IdentifierTerminal identifier)
        {
            VerifyIdentifierAssignable(identifier, scope);
        }
        else if (node is BinaryOperation op)
        {
            if (op.OperationType != OperationType.MemberAccess)
            {
                InfoProvider.AddError($"`{op.Token}` can't be on a left side of assignment operator",
                    ExceptionType.InvalidAssignment,
                    op.Token.Position);
            }
            else if (op.Right is IdentifierTerminal member)
            {
                VerifyIdentifierAssignable(member, scope);
            }
            else
            {
                InfoProvider.AddError($"`{op.Right.Token}` can't be on a left side of assignment operator",
                    ExceptionType.InvalidAssignment,
                    op.Right.Token.Position);
            }
        }
    }

    protected void VerifyIdentifierAssignable(IdentifierTerminal identifier, IScope scope)
    {
        switch (identifier.Identifier)
        {
            case Variable variable when variable.IsConst:
                InfoProvider.AddError($"Variable `{variable.Name}` is const and can't be assigned",
                    ExceptionType.InvalidAssignment,
                    identifier.Token.Position);
                break;
            case Method:
                InfoProvider.AddError($"Value can't be assigned to a method",
                    ExceptionType.InvalidAssignment,
                    identifier.Token.Position);
                break;
            case Property prop when prop.Getter is not null:
                InfoProvider.AddError($"Property `{prop.Name}` is read only",
                    ExceptionType.InvalidAssignment,
                    identifier.Token.Position);
                break;
            case Field field when field.EntityModifiers.HasFlag(ClassEntityModifiers.Const):
                InfoProvider.AddError($"Field `{field.Name}` is const and can't be assigned",
                    ExceptionType.InvalidAssignment,
                    identifier.Token.Position);
                break;
        }
    }

    protected void VerifyNotVoid(IType type, SourcePosition position, string message)
    {
        if (type.IsVoid())
            InfoProvider.AddError(message, ExceptionType.VoidTypeNotAllowed, position);
    }
}