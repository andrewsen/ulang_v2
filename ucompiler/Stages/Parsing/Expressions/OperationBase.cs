using System;
using System.Linq;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Expressions
{
    public abstract class OperationBase : IExpressionNode
    {

        public abstract int ChildCount { get; }

        public Token Token
        {
            get;
            protected set;
        }

        public OperationType OperationType
        {
            get;
            set;
        }
        public IType Type { get; set; }
        public bool DiscardResult { get; set; }

        public OperationBase(OperationType type)
        {
            OperationType = type;
        }

        public bool IsMutating()
        {
            return OperationType switch
            {
                OperationType.PreInc or
                OperationType.PreDec or
                OperationType.PostInc or
                OperationType.PostDec => true,
                _ => IsAnyAssignment()
            };
        }

        public bool IsAnyAssignment()
        {
            return OperationType.Assign <= OperationType && OperationType <= OperationType.AssignShiftRight;
        }

        public bool IsAssignmentShortForm()
        {
            return OperationType.Assign < OperationType && OperationType <= OperationType.AssignShiftRight;
        }

        public static OperationBase From(Token token, bool isUnaryOrPrefix = false)
        {
            OperationBase operation = token.ToString() switch
            {
                "new" => new UnaryOperation(OperationType.New),
                "." => new BinaryOperation(OperationType.MemberAccess),
                "+" when isUnaryOrPrefix => new UnaryOperation(OperationType.UnaryPlus),
                "+" => new BinaryOperation(OperationType.Add),
                "-" when isUnaryOrPrefix => new UnaryOperation(OperationType.UnaryMinus),
                "-" => new BinaryOperation(OperationType.Sub),
                "*" => new BinaryOperation(OperationType.Mul),
                "/" => new BinaryOperation(OperationType.Div),
                "%" => new BinaryOperation(OperationType.Mod),
                "|" => new BinaryOperation(OperationType.BinOr),
                "&" => new BinaryOperation(OperationType.BinAnd),
                "(" => new FunctionCallOperation(),
                "!" => new UnaryOperation(OperationType.Not),
                "~" => new UnaryOperation(OperationType.Inv),
                "^" => new BinaryOperation(OperationType.Xor),
                "=" => new BinaryOperation(OperationType.Assign),
                "[" => new BinaryOperation(OperationType.ArrayGet),
                "++" when isUnaryOrPrefix => new UnaryOperation(OperationType.PreInc),
                "++" => new UnaryOperation(OperationType.PostInc),
                "--" when isUnaryOrPrefix => new UnaryOperation(OperationType.PreDec),
                "--" => new UnaryOperation(OperationType.PostDec),
                "==" => new BinaryOperation(OperationType.Equals),
                "!=" => new BinaryOperation(OperationType.NotEquals),
                "<=" => new BinaryOperation(OperationType.LowerEquals),
                ">=" => new BinaryOperation(OperationType.GreaterEquals),
                "<" => new BinaryOperation(OperationType.Lower),
                ">" => new BinaryOperation(OperationType.Greater),
                ">>" => new BinaryOperation(OperationType.ShiftRight),
                "<<" => new BinaryOperation(OperationType.ShiftLeft),
                "||" => new BinaryOperation(OperationType.Or),
                "&&" => new BinaryOperation(OperationType.And),
                "+=" => new BinaryOperation(OperationType.AssignAdd),
                "-=" => new BinaryOperation(OperationType.AssignSub),
                "*=" => new BinaryOperation(OperationType.AssignMul),
                "/=" => new BinaryOperation(OperationType.AssignDiv),
                "|=" => new BinaryOperation(OperationType.AssignBinOr),
                "&=" => new BinaryOperation(OperationType.AssignBinAnd),
                "^=" => new BinaryOperation(OperationType.AssignXor),
                "%=" => new BinaryOperation(OperationType.AssignMod),
                "<<=" => new BinaryOperation(OperationType.AssignShiftLeft),
                ">>=" => new BinaryOperation(OperationType.AssignShiftRight),
                "as" => new BinaryOperation(OperationType.Cast),
                _ => throw new Exception(),
            };
            operation.Token = token;

            return operation;
        }
    }
}