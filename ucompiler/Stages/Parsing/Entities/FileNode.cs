using System.Collections.Generic;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class FileNode
    {
        public SourceHolder Source { get; init; }

        public List<INamedDataContainer> Children { get; init; } = new();
    }
}