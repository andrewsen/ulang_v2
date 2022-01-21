using System.Collections.Generic;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Types
{
    public class TypeInfoBuilder
    {
        private readonly List<Token> classPath = new();

        private int dimens = 0;

        public TypeInfoBuilder()
        {
        }

        public void AddClassPath(Token token)
        {
            classPath.Add(token);
        }

        public void AddDimension()
        {
            ++dimens;
        }

        public TypeInfo Build()
        {
            return new TypeInfo(classPath, dimens);
        }
    }
}

