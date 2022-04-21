using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Types
{
    public class TypeInfo
    {
        public int Dimensions { get; }

        public List<Token> ClassPath { get; }

        public TypeInfo(List<Token> classPath, int dimensions)
        {
            ClassPath = classPath;
            Dimensions = dimensions;
        }

        public override string ToString()
        {
            var fullType = string.Join(".", ClassPath.Select(p => p.Representation));
            if (Dimensions > 0)
                fullType += Enumerable.Repeat("[]", Dimensions);
            return fullType;
        }
    }
}

