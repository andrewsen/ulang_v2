using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Semantics
{
    public interface ITypeTable
    {
        PlainType AddPlain(DataType type);

        ClassType AddClass(string name);

        ArrayType AddArray(IType inner, int dimensions);
    }
}

