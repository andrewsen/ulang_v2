namespace Compiler.Stages.CodeGeneration.IR;

public enum OpCodes
{
    Add,
    Sub,
    Div,
    Mul,
}

public enum IROpCodes
{
    Ret,
    Equals,
    Add,
    And,
    LdElem,
    StElem,
    Assign,
    BinAnd,
    BinOr,
    Cast,
    PreDec,
    Div,
    Call,
    Greater,
    GreaterEquals,
    PreInc,
    Inv,
    Lower,
    LowerEquals,
    Member,
    Mod,
    Mul,
    NewArr,
    NewObj,
    Not,
    NotEquals,
    Or,
    PostDec,
    PostInc,
    ShiftLeft,
    ShiftRight,
    Sub,
    UnaryMinus,
    UnaryPlus,
    Unknown,
    Break,
    Continue,
    If,
    ElseIf,
    Else,
    While,
    DoWhile,
    LdLoc,
    LdFld
}

public static class OperationTypeExtension
{
    public static IROpCodes ToOpCode(this OperationType operationType)
    {
        return operationType switch
        {
            OperationType.Add => IROpCodes.Add,
            OperationType.And => IROpCodes.And,
            OperationType.ArrayGet => IROpCodes.LdElem,
            OperationType.ArrayMutate => IROpCodes.StElem,
            OperationType.Assign => IROpCodes.Assign,
            OperationType.BinAnd => IROpCodes.BinAnd,
            OperationType.BinOr => IROpCodes.BinOr,
            OperationType.Cast => IROpCodes.Cast,
            OperationType.PreDec => IROpCodes.PreDec,
            OperationType.Div => IROpCodes.Div,
            OperationType.Equals => IROpCodes.Equals,
            OperationType.FunctionCall => IROpCodes.Call,
            OperationType.Greater => IROpCodes.Greater,
            OperationType.GreaterEquals => IROpCodes.GreaterEquals,
            OperationType.PreInc => IROpCodes.PreInc,
            OperationType.Inv => IROpCodes.Inv,
            OperationType.Lower => IROpCodes.Lower,
            OperationType.LowerEquals => IROpCodes.LowerEquals,
            OperationType.MemberAccess => IROpCodes.Member,
            OperationType.Mod => IROpCodes.Mod,
            OperationType.Mul => IROpCodes.Mul,
            //OperationType.New => IROpCodes.New,
            OperationType.NewArr => IROpCodes.NewArr,
            OperationType.NewObj => IROpCodes.NewObj,
            OperationType.Not => IROpCodes.Not,
            OperationType.NotEquals => IROpCodes.NotEquals,
            OperationType.Or => IROpCodes.Or,
            OperationType.PostDec => IROpCodes.PostDec,
            OperationType.PostInc => IROpCodes.PostInc,
            OperationType.ShiftLeft => IROpCodes.ShiftLeft,
            OperationType.ShiftRight => IROpCodes.ShiftRight,
            OperationType.Sub => IROpCodes.Sub,
            OperationType.UnaryMinus => IROpCodes.UnaryMinus,
            OperationType.UnaryPlus => IROpCodes.UnaryPlus,
            _ => IROpCodes.Unknown,
        };
    }

    public static string AsString(this IROpCodes opcode)
    {
        return opcode.ToString().ToLower();
    }
}