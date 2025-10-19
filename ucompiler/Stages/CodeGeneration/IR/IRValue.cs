using Compiler.Logger;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration.IR;

public class IRValue
{
    public int Id { get; }
    public IdentifierTerminal Identifier { get; }
    public ConstantTerminal Constant { get; }
    public TypeTerminal Type { get; }

    public IRValueType IRType { get; }

    public IRValue(int id)
    {
        IRType = IRValueType.Temp;
        this.Id = id;
    }

    public IRValue(IdentifierTerminal identifier)
    {
        IRType = IRValueType.Identifier;
        Identifier = identifier;
    }

    public IRValue(ConstantTerminal constant)
    {
        IRType = IRValueType.Constant;
        Constant = constant;
    }

    public IRValue(TypeTerminal type)
    {
        IRType = IRValueType.Type;
        Type = type;
    }

    public override string ToString()
    {
        var error = () =>
        { 
            InfoProvider.AddError($"Unknown IR value type: `{IRType}`", ExceptionType.InternalError, SourcePosition.None);
            return string.Empty;
        };
        return IRType switch
        {
            IRValueType.Temp => $"t.{Id}",
            IRValueType.Constant => Constant.Token,
            IRValueType.Identifier => Identifier.Token,
            IRValueType.Type => Type.Token,
            _ => error(),
        };
    }
}
