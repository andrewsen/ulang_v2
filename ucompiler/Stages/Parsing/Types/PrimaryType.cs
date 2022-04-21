using static Compiler.Stages.Tokenization.Alphabet;

namespace Compiler.Stages.Parsing.Types
{
    public class PrimaryType : IType
    {
        public DataType Type { get; }

        public PrimaryType(string plain)
        {
            Type = FromString(plain);
        }

        public PrimaryType(DataType plain)
        {
            Type = plain;
        }

        public PrimaryType(ConstantType plain)
        {
            Type = (DataType)plain;
        }

        public static DataType FromString(string type)
        {
            return type switch
            {
                TYPE_BYTE => DataType.UI8,
                TYPE_SBYTE => DataType.I8,
                TYPE_USHORT => DataType.UI16,
                TYPE_SHORT => DataType.I16,
                TYPE_CHAR => DataType.Char,
                TYPE_UINT => DataType.UI32,
                TYPE_INT => DataType.I32,
                TYPE_ULONG => DataType.UI64,
                TYPE_LONG => DataType.I64,
                TYPE_DOUBLE => DataType.Double,
                TYPE_BOOL => DataType.Bool,
                TYPE_STRING => DataType.String,
                TYPE_OBJECT => DataType.Object,
                TYPE_VOID => DataType.Void,
                _ => DataType.Null,
            };
        }

        public static bool IsPrimaryType(string type)
        {
            return FromString(type) != DataType.Null;
        }

        public override string ToString()
        {
            return string.Format(Type.ToString().ToLower());
        }

        public bool CanCastTo(PrimaryType toPlain)
        {
            return TypeMatrices.AssignmentMatrix[(int)toPlain.Type, (int)Type] != DataType.Null;
            //return toPlain.Type > Type && toPlain.Type <= DataTypes.I64;
        }

        public bool Equals(IType other)
        {
            if (other is not PrimaryType)
                return false;
            return Type == other.Type;
        }
    }
}

