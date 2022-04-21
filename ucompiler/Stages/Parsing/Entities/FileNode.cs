using System.Collections.Generic;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class FileNode
    {
        public SourceHolder Source { get; init; }

        public List<ITopLevelEntity> Children { get; init; } = new();
    }
}