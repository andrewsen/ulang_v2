using System.Xml.Linq;
using System.Linq;
using System;
using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Tokenization;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Parsing.Expressions;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.Serialization;
using Compiler.Stages.Parsing;
using System.Reflection.Metadata;
using System.IO;

namespace Compiler.Stages.Semantics
{
    public class Analyzer : ICompilationStage
    {
        private readonly TypeRegistry typeRegistry = new();

        public void Process(CompilerContext context)
        {
            if (!context.HasState<IEnumerable<FileNode>>())
            {
                InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
            }
            var fileNodes = context.GetState<IEnumerable<FileNode>>();

            foreach (var node in fileNodes)
                LoadTypes(node);

            foreach (var node in fileNodes)
                VerifyTree(node);
        }

        private void LoadTypes(FileNode node)
        {
            foreach (var clazz in node.Children.OfType<ClassEntity>())
            {
                typeRegistry.AddClass(clazz);
            }
            // TODO: Imports also to load here
        }

        private void VerifyTree(FileNode node)
        {
            foreach (var topLevelEntity in node.Children)
            {
                if (topLevelEntity is ClassEntity clazz)
                    VerifyClass(clazz);
                else
                    InfoProvider.AddError($"Found unsupported toplevel entity `{topLevelEntity.GetType().Name}` with name `{topLevelEntity.Name}`",
                        ExceptionType.InternalError,
                        topLevelEntity.DeclarationPosition);
            }
        }

        private void VerifyClass(ClassEntity clazz)
        {
            foreach (var field in clazz.SymbolTable.Fields)
                VerifyField(field);

            foreach (var property in clazz.SymbolTable.Properties)
                VerifyProperty(property);

            foreach (var method in clazz.SymbolTable.Methods)
                VerifyMethod(method);
        }

        private void VerifyField(Field field)
        {
            field.Type = CreateTypeFromInfo(field.TypeInfo, field.DeclarationPosition);
            VerifyNotVoid(field.Type, field.DeclarationPosition, "Field type could not be void");

            if (field.EntityModifiers.HasFlag(ClassEntityModifiers.Const) && field.InitExpression is null)
            {
                InfoProvider.AddError($"Constant field `{field.Name}` should be initialized in place", ExceptionType.UninitedConstant, field.DeclarationPosition);
            }

            if (field.InitExpression is not (null or Expression))
            {
                InfoProvider.AddError($"Field `{field.Name}` initializer is not an expression", ExceptionType.UninitedConstant, field.InitExpression.Position);
            }

            if (field.InitExpression is not null)
            {
                VerifyTypesMatch(field.Type, field.InitExpression as Expression, field.Class);
            }
        }

        private void VerifyTypesMatch(IType type, Expression expression, IScope scope)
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

        private void AssignExpressionType(Expression expression, IScope scope)
        {
            if (expression.RootNode is null)
            {
                InfoProvider.AddError("Expression is empty", ExceptionType.EmptyExpression, expression.Position);
            }
            expression.RootNode = AssignNodeType(expression.RootNode, scope);
        }

        private IExpressionNode AssignNodeType(IExpressionNode node, IScope scope)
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

        private IExpressionNode AssignTerminalType(Terminal term, IScope scope)
        {
            if (term.Token.IsIdentifier())
            {
                var identifier = scope.FindDeclaration(term.Token);
                if (identifier is not null)
                {
                    return new IdentifierTerminal(term.Token, identifier);
                }

                var type = typeRegistry.FindType(term.Token);
                if (type is not null)
                {
                    return new TypeTerminal(term.Token, type);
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

        private IExpressionNode AssignUnaryOperationType(UnaryOperation unOp, IScope scope)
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

        private IExpressionNode AssignBinaryOperationType(BinaryOperation binOp, IScope scope)
        {
            if (binOp.IsAssignmentShortForm())
                binOp = ExpandShortAssignment(binOp, scope);

            binOp.Left = AssignNodeType(binOp.Left, scope);

            if (binOp.OperationType == OperationType.MemberAccess)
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

        private IScope GetScopeForMemberAccess(IExpressionNode node, IScope scope)
        {
            bool isStaticScope = node is TypeNode;

            if (node.Type is ClassType classType)
            {
                if (classType.ExactlyMatches(scope.Class))
                {
                    // TODO: If node type is parent of current scope's type - add access to protected members
                    return classType.Entity.GetLimitedScope(MemberAccessLimitation.Private, isStaticScope);
                }
                return classType.Entity.GetLimitedScope(MemberAccessLimitation.Public, isStaticScope);
            }
            return null;
        }

        private void VerifyCastable(IExpressionNode left, TypeTerminal type, SourcePosition position)
        {
            if (!left.Type.CanBeCastedTo(type.Type))
                InfoProvider.AddError($"Can't cast expression to type `{type.Token}`", ExceptionType.IllegalCast, position);
        }

        private BinaryOperation ExpandShortAssignment(BinaryOperation binOp, IScope scope)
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

            BinaryOperation rootOp = new(OperationType.Assign);
            rootOp.Left = binOp.Left;
            rootOp.Right = new BinaryOperation(expandShortAssignment(binOp.OperationType));
            rootOp.Left = binOp.Left;
            rootOp.Right = binOp.Right;
            return rootOp;
        }

        private IExpressionNode AssignFunctionCallType(FunctionCallOperation funcCall, IScope scope)
        {
            var typedParams = funcCall.ParamNodes.Select(node => AssignNodeType(node, scope)).ToList();
            funcCall.ParamNodes.Clear();
            typedParams.ForEach(p => funcCall.ParamNodes.Add(p));

            
        }

        private void VerifyAssignable(IExpressionNode node, IScope scope)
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

        private void VerifyIdentifierAssignable(IdentifierTerminal identifier, IScope scope)
        {
            switch(identifier.Identifier)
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

        private void VerifyNotVoid(IType type, SourcePosition position, string message)
        {
            if (type.IsVoid())
                InfoProvider.AddError(message, ExceptionType.VoidTypeNotAllowed, position);
        }

        private IType CreateTypeFromInfo(TypeInfo typeInfo, SourcePosition declarationPosition)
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

        private void VerifyProperty(Property property)
        {
            throw new NotImplementedException();
        }

        private void VerifyMethod(Method method)
        {
            throw new NotImplementedException();
        }
    }
}

