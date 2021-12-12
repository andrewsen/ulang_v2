using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Compiler.Stages.Tokenization
{
    public class PreloadedTokenStream : ITokenStream
    {
        private readonly TokenReader reader;
        private readonly List<Token> tokens = new();
        private int position = -1;

        public SourceHolder SourceHolder { get; }

        public bool IsEof => Current == Token.EOF;

        public Token Current => tokens[position];

        public PreloadedTokenStream(SourceHolder holder)
        {
            SourceHolder = holder;
            reader = new TokenReader(SourceHolder);
            LoadTokens();
        }

        private void LoadTokens()
        {
            while(reader.Next() != Token.EOF)
            {
                tokens.Add(reader.Current);
            }
            tokens.Add(Token.EOF);
        }

        public Token Next()
        {
            Skip();
            return Current;
        }

        public Token Previous()
        {
            if (position > 0)
                return tokens[position - 1];
            return tokens[0];
        }

        public ITokenStream PushBack()
        {
            position = Math.Max(position - 1, 0);
            return this;
        }

        public ITokenStream Skip()
        {
            position = Math.Min(position + 1, tokens.Count - 1);
            return this;
        }

        public ITokenStream Skip(int count)
        {
            position = Math.Min(position + count, tokens.Count - 1);
            return this;
        }
    }
}