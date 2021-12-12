using System;

namespace Compiler.Stages.Tokenization
{
    public record SourcePosition
    {
        public SourceHolder SourceHolder { get; init; }
        public int LineNumber { get; init; }
        public int LinePosition { get; init; }
        public int FilePosition { get; init; }
        public ReadOnlySpan<char> Line => SourceHolder.GetLineFromToken(FilePosition);

        public SourcePosition(SourceHolder holder, int position, int lineNumber, int linePosition)
        {
            LineNumber = lineNumber;
            LinePosition = linePosition;
            FilePosition = position;
            SourceHolder = holder;
        }

        public override string ToString()
        {
            var prettyPosition = $"{SourceHolder.FileName}:{LineNumber}\n"
                + $"{Line.ToString()}\n"
                + new string('~', LinePosition-1) + "^";
            return prettyPosition;
        }
    }
}