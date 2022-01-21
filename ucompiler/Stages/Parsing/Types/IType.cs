using System;

namespace Compiler.Stages.Parsing.Types
{
    public interface IType : IEquatable<IType>
    {
        DataType Type { get; }
    }
}

