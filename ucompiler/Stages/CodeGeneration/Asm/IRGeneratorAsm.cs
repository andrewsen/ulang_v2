using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.CodeGeneration;

public class IRGeneratorAsm : IIRGenerator
{
    readonly private List<string> asm = [];
    private readonly Stack<(IRLabel, IRLabel)> loopContext = [];
    private int irLabelCounter = 0;
    private IModuleContext moduleContext;

    public IRGeneratorAsm(IModuleContext moduleContext)
    {
        this.moduleContext = moduleContext;
    }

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
            case OperationType.ArrayGet:
            //    break;
            case OperationType.ArrayMutate:
                //asm.Add("ld_elem");
                break;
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
                    //var stringRef = moduleContext.GetUserStringRef((constTerm as StringConstantTerminal).Index);
                    asm.Add($"ld_str {constTerm.Token}");
                    break;
            }
        }
        else if (lhs is IdentifierTerminal identifier)
        {
            if (identifier.Identifier is Field f)
            {
                if (f.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
                {
                    asm.Add($"ld_sfld {f.Class.Name}::{f.Index}");
                }
                else
                {
                    asm.Add($"ld_fld {f.Class.Name}::{f.Index}");
                }
            }
            else if (identifier.Identifier is Parameter)
            {
                asm.Add($"ld_arg {identifier.Identifier.Index}");
            }
            else if (identifier.Identifier is Variable)
            {
                asm.Add($"ld_loc {identifier.Identifier.Index}");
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
                if (f.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
                {
                    asm.Add($"st_sfld {f.Class.Name}::{f.Index}");
                }
                else
                {
                    asm.Add($"st_fld {f.Class.Name}::{f.Index}");
                }
            }
            else if (identifier.Identifier is Parameter)
            {
                asm.Add($"st_arg {identifier.Identifier.Index}");
            }
            else if (identifier.Identifier is Variable)
            {
                asm.Add($"st_loc {identifier.Identifier.Index}");
            }
            else
            {
                InfoProvider.AddError($"Unexpected identifier type `{identifier.Token}`", ExceptionType.UnexpectedOperation, identifier.Token.Position);
            }
        }
    }

    public void AddCall(Method callee)
    {
        asm.Add($"call {callee.Class.Name}::{callee.Index}");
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
        asm.Add($"new {callee.Class.Name}::{callee.Index}");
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

    public void AddNewArray(TypeTerminal typeTerminal)
    {
        asm.Add($"newarr {typeTerminal.Type}");
    }

    public void AddArrayGet()
    {
        asm.Add("ld_elem");
    }

    public void AddArraySet()
    {
        asm.Add("st_elem");
    }
}
