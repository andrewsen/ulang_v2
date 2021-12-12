using System.Collections.Generic;
using Compiler;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing
{
    public class FileNode
    {
        public SourceHolder Source { get; init; }

        public List<INamedDataContainer> Children { get; init; } = new();
    }
}