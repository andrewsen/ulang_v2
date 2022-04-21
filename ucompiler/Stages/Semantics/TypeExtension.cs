using System;
using System.Globalization;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Semantics;

public static class TypeExtension
{
    public static bool IsVoid(this IType type)
    {
        return type is PrimaryType primary && primary.Type == DataType.Void;
    }

    public static bool ExactlyMatches(this IType type, IType otherType)
    {
        throw new NotImplementedException();
    }

    public static bool CanBeCastedTo(this IType type, IType otherType)
    {
        throw new NotImplementedException();
    }
}