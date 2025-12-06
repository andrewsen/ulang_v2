using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Parsing.Types
{
    public static class TypesHelper
    {
        public static bool Is(IType val, DataType type) {
            return val.Type == type;
        }

        public static bool IsPlainType(string type, bool includeVoid = false) {
            var dt = PrimaryType.FromString(type);
            return !(dt == DataType.Null || (dt == DataType.Void && includeVoid));
        }

        public static bool IsIntegerType(DataType type) {
            return type <= DataType.I64;
        }

        public static bool IsNumericType(DataType type) {
            return type <= DataType.Double;
        }

        public static bool IsIntegerType(IType type) {
            return type.Type <= DataType.I64;
        }

        public static bool IsNumericType(IType type)
        {
            return type.Type <= DataType.Double;
        }
        
        public static bool IsPlainType(IType type)
        {
            return type.Type <= DataType.Bool;
        }

        public static int SizeOf(DataType type) {
            switch (type) {
                case DataType.Char:
                case DataType.UI8:
                case DataType.Bool:
                case DataType.I8:
                    return 1;
                case DataType.UI16:
                case DataType.I16:
                    return 2;
                case DataType.UI32:
                case DataType.I32:
                    return 4;
                case DataType.UI64:
                case DataType.I64:
                case DataType.Double:
                    return 8;
                case DataType.String:
                    return 4;
                case DataType.Object:
                    break;
                case DataType.Array:
                case DataType.Class:
                    return 4;
            }
            throw new InternalException($"Can't get size of {type}");
        }

        public static bool SmallerEquals(DataType whatType, DataType thenType) {
            return SizeOf(whatType) <= SizeOf(thenType);
        }
    }
}
