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

        public TypeInfoBuilder AddClassPath(Token token)
        {
            classPath.Add(token);
            return this;
        }

        public TypeInfoBuilder AddDimension()
        {
            ++dimens;
            return this;
        }

        public TypeInfo Build()
        {
            return new TypeInfo(classPath, dimens);
        }
    }
}

