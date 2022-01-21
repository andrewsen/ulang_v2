namespace Compiler.Stages.Parsing.Types
{
    public class PlainType : IType
    {
        public DataType Type { get; }

        public PlainType(string plain)
        {
            Type = FromString(plain);
        }

        public PlainType(DataType plain)
        {
            Type = plain;
        }

        public PlainType(ConstantType plain)
        {
            Type = (DataType)plain;
        }

        public static DataType FromString(string type)
        {
            return type switch
            {
                "byte" => DataType.UI8,
                "sbyte" => DataType.I8,
                "ushort" => DataType.UI16,
                "short" => DataType.I16,
                "char" => DataType.Char,
                "uint" => DataType.UI32,
                "int" => DataType.I32,
                "ulong" => DataType.UI64,
                "long" => DataType.I64,
                "double" => DataType.Double,
                "bool" => DataType.Bool,
                "string" => DataType.String,
                "object" => DataType.Object,
                //case "null":     // TODO: Hmmm...
                //    return DataTypes.Null;
                //case "array":    // TODO: Hmmm...[2]
                //    return DataTypes.Array;
                "void" => DataType.Void,
                // TODO: Hmmm...[3]
                _ => DataType.Null,
            };
        }

        public override string ToString()
        {
            return string.Format(Type.ToString().ToLower());
        }

        public bool CanCastTo(PlainType toPlain)
        {
            return TypeMatrices.AssignmentMatrix[(int)toPlain.Type, (int)Type] != DataType.Null;
            //return toPlain.Type > Type && toPlain.Type <= DataTypes.I64;
        }

        public bool Equals(IType other)
        {
            if (other is not PlainType)
                return false;
            return Type == other.Type;
        }
    }
}

