namespace Compiler.Stages.Parsing.Types
{
    public class ImplicitType : IType
    {
        public DataType Type => throw new InternalException("Trying to get type of implicit");

        public bool Equals(IType other)
        {
            return false;
        }
    }
}

