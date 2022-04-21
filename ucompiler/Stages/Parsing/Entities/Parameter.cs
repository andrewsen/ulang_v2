using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Parsing.Entities
{
    public class Parameter : Variable
    {
        public Parameter(SourcePosition position, TypeInfo type, Token name)
            : base(position, type, name)
        {
        }

        public override string ToString()
        {
            return $"{TypeInfo} {Name}";
        }
    }
}
