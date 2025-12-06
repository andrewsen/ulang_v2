using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration;

public class BytecodeRepresentation(byte[] bytes) : IIRRepresentation
{
    public byte[] Bytes { get; } = bytes;
}

public class BytecodeGenerator : IIRGenerator
{
    readonly private List<byte> bytecode = [];
    private readonly Stack<(IRLabel, IRLabel)> loopContext = [];
    private int irLabelCounter = 0;
    private IModuleContext moduleContext;

    public BytecodeGenerator(IModuleContext moduleContext)
    {
        this.moduleContext = moduleContext;
    }

    public IIRRepresentation GetResult()
    {
        throw new System.NotImplementedException();
    }

    public void AddOperation(OperationType operationType, bool noDupForIncDec = false)
    {
        switch (operationType)
        {
            case OperationType.MemberAccess:
                break;
            case OperationType.PreInc:
            case OperationType.PostInc:
                Add(OpCodes.INC);
                break;
            case OperationType.PreDec:
            case OperationType.PostDec:
                Add(OpCodes.DEC);
                break;
            case OperationType.UnaryPlus:
                break;
            case OperationType.UnaryMinus:
                Add(OpCodes.NEG);
                break;
            case OperationType.Add:
                Add(OpCodes.NEG);
                break;
            case OperationType.Sub:
                Add(OpCodes.NEG);
                break;
            case OperationType.Mul:
                Add(OpCodes.NEG);
                break;
            case OperationType.Div:
                Add(OpCodes.NEG);
                break;
            case OperationType.Mod:
                Add(OpCodes.NEG);
                break;
            case OperationType.BinOr:
                Add(OpCodes.OR);
                break;
            case OperationType.BinAnd:
                Add(OpCodes.AND);
                break;
            case OperationType.Xor:
                Add(OpCodes.XOR);
                break;
            case OperationType.Inv:
                Add(OpCodes.INV);
                break;
            case OperationType.ShiftLeft:
                Add(OpCodes.SHL);
                break;
            case OperationType.ShiftRight:
                Add(OpCodes.SHR);
                break;
            case OperationType.Not:
                Add(OpCodes.NOT);
                break;
            case OperationType.And:
                Add(OpCodes.AND);
                break;
            case OperationType.Or:
                Add(OpCodes.OR);
                break;
            case OperationType.Equals:
                Add(OpCodes.EQ);
                break;
            case OperationType.NotEquals:
                Add(OpCodes.NEQ);
                break;
            case OperationType.GreaterEquals:
                Add(OpCodes.GTE);
                break;
            case OperationType.LowerEquals:
                Add(OpCodes.LTE);
                break;
            case OperationType.Greater:
                Add(OpCodes.GT);
                break;
            case OperationType.Lower:
                Add(OpCodes.LT);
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
                    Add(OpCodes.LDC_CHR, constTerm.Token.Representation[0]);
                    break;
                case DataType.Bool:
                    if (constTerm.Token == Alphabet.TRUE)
                        Add(OpCodes.LDC_TRUE);
                    else
                        // TODO: Check?
                        Add(OpCodes.LDC_FALSE);
                    break;
                case DataType.Double:
                    Add(OpCodes.LDC_F64, double.Parse(constTerm.Token));
                    break;
                case DataType.I8:
                case DataType.I16:
                case DataType.I32:
                    Add(OpCodes.LDC_I32, int.Parse(constTerm.Token));
                    break;
                case DataType.I64:
                    Add(OpCodes.LDC_I64, long.Parse(constTerm.Token));
                    break;
                case DataType.UI8:
                case DataType.UI16:
                case DataType.UI32:
                    Add(OpCodes.LDC_UI32, uint.Parse(constTerm.Token));
                    break;
                case DataType.UI64:
                    Add(OpCodes.LDC_UI64, ulong.Parse(constTerm.Token));
                    break;
                case DataType.Null:
                    Add(OpCodes.LDC_NULL);
                    break;
                case DataType.String:
                    int stringRef = moduleContext.GetUserStringAddress(constTerm.Token);
                    Add(OpCodes.LDC_STR, stringRef);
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

    public void AddPop()
    {
        throw new System.NotImplementedException();
    }

    private void Add(OpCodes opCode)
    {
        bytecode.Add((byte)opCode);
    }

    private void Add(OpCodes opCode, byte[] args)
    {
        bytecode.Add((byte)opCode);
        bytecode.AddRange(args);
    }

    private void Add<T>(OpCodes opCode, T arg) where T : struct
    {
        bytecode.Add((byte)opCode);
        ReadOnlySpan<byte> argBytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref arg, 1));
        for (int i = 0; i < argBytes.Length; i++)
        {
            bytecode.Add(argBytes[i]);
        }
    }
}
