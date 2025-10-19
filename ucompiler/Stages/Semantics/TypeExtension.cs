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
        // Compare by reference here, should be reliable, but have to check
        return type.Equals(otherType);
    }

    public static bool CanBeCastedTo(this IType type, IType otherType)
    {
        if (type.ExactlyMatches(otherType))
            return true;

        if (TypeMatrices.ImplicitCastMatrix[(int)type.Type, (int)otherType.Type] != DataType.Null)
            return true;
        return false;
    }
}