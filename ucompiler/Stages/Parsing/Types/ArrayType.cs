namespace Compiler.Stages.Parsing.Types
{
    public class ArrayType : IType
    {
        public int Dimensions { get; }
        public IType InnerType { get; }

        public DataType Type => DataType.Array;

        // public IType GetElementType(ITypeTable typeTable)
        // {
        //     if (Dimensions == 1)
        //         return InnerType;
        //     if (typeTable is null)
        //         return new ArrayType(InnerType, Dimensions - 1);
        //     return typeTable.AddArray(InnerType, Dimensions - 1);
        // }

        public ArrayType(IType inner, int dimens)
        {
            InnerType = inner;
            Dimensions = dimens;
        }

        public override string ToString()
        {
            string dimens = "";
            for (int i = 0; i < Dimensions; ++i)
                dimens += "[]";
            return string.Format(InnerType.ToString() + dimens);
        }

        public bool Equals(IType other)
        {
            if (other is not ArrayType array)
                return false;
            return array.Dimensions == Dimensions && array.InnerType.Equals(InnerType);
        }
    }
}

