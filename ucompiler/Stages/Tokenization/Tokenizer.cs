using Compiler;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Tokenization
{
    public class Tokenizer
    {
        private readonly SourceHolder holder;

        public Tokenizer(CompilerConfig config, SourceHolder holder)
        {
            this.holder = holder;
        }

        public ITokenStream Tokenize()
        {
            return new PreloadedTokenStream(holder);
        }
    }
}