using System;
using System.IO;

namespace Compiler.Stages.Tokenization
{
    public class SourceHolder
    {
        private readonly string content;

        public string Path { get; }

        public string FileName { get; }

        public ReadOnlyMemory<char> Content => content.AsMemory();

        public SourceHolder(string path)
        {
            Path = path;
            FileName = System.IO.Path.GetFileName(path);

            content = File.ReadAllText(path);
        }

        public ReadOnlySpan<char> GetLineFromToken(int tokenPosition)
        {
            int lineStartPos = 0;
            int lineEndPos = 0;
            for (int current = tokenPosition; current >= 0 && current < content.Length - 1; --current)
            {
                if (content[current] == '\r' || content[current] == '\n')
                {
                    lineStartPos = current + 1;
                    break;
                }
            }

            for (int current = tokenPosition; current < content.Length; ++current)
            {
                if (content[current] == '\r' || content[current] == '\n')
                {
                    lineEndPos = current;
                    break;
                }
            }

            return content.AsSpan(lineStartPos, lineEndPos-lineStartPos);
        }
    }
}