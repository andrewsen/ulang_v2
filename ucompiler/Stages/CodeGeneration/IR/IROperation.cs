using System.Collections.Generic;

namespace Compiler.Stages.CodeGeneration.IR;

public class IROperation
{
    public IROpCodes OpCode { get; }

    public IRValue Result { get; protected set; }

    public IRValue[] Parameters { get; }

    public IROperation(IROpCodes opcode, IRValue result, params IRValue[] parameters)
    {
        OpCode = opcode;
        Result = result;
        Parameters = parameters;
    }
}

public class IRSwitch : IROperation
{
    public List<IROperation> Operations { get; } = new();
    public IRValue PostCondition { get => Result; set => Result = value; }

    public IRSwitch(IROpCodes opcode) : base(opcode, null)
    {

    }
}

public class IRCondition : IROperation
{
    public List<IROperation> Operations { get; }

    public IRCondition(IROpCodes opcode, IRValue result, List<IROperation> body) : base(opcode, result)
    {
        Operations = body;
    }
}