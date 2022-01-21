using System.Collections.Generic;
using Compiler;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Tokenization
{
    public class Tokenizer : ICompilationStage
    {
        public void Process(CompilerContext context)
        {
            List<ITokenStream> tokenStreams = new();
            foreach (var src in context.Sources)
            {
                SourceHolder holder = new(src);
                PreloadedTokenStream tokenStream = new(holder);
                tokenStreams.Add(tokenStream);
            }

            context.SetState<IEnumerable<ITokenStream>>(tokenStreams);
        }
    }
}