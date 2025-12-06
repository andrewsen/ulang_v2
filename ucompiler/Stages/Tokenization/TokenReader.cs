using System;
using System.Collections.Generic;
using ucompiler.Logger;

namespace Compiler.Stages.Tokenization
{
    public class TokenReader
    {

        const string UINT_SUFFIX = "u";
        const string ULONG_SUFFIX = "ul";
        const string LONG_SUFFIX = "l";
        const string FLOAT_SUFFIX = "f";
        private int pos;
        private Token cur;

        private (int Start, int Number) Line;

        private int LinePosition => pos - Line.Start;

        private readonly ReadOnlyMemory<char> contentHandle;

        private SourceHolder SourceHolder { get; }

        public Token Current => cur;

        private SourcePosition SourcePosition => new(SourceHolder, pos, Line.Number, LinePosition);

        public bool IsEof => cur.Type == TokenType.EOF;

        public TokenReader(SourceHolder holder)
        {
            SourceHolder = holder;
            contentHandle = SourceHolder.Content;
        }

        public Token Next()
        {
            if (cur?.Type == TokenType.EOF)
                return cur;

            try
            {
                return NextToken();
            }
            catch (IndexOutOfRangeException)
            {
                cur = Token.EOF;
                return cur;
            }
        }

        private Token NextToken()
        {
            string temp = "";

            var content = contentHandle.Span;

            while (" \t\n".Contains("" + content[pos])) // Throws OutOfRange
            {
                if (content[pos] == '\n')
                {
                    ++Line.Number;
                    Line.Start = ++pos;
                }
                else
                    ++pos;
            }

            if (content[pos] + "" + content[pos + 1] == "//")
            {
                while (content[pos++] != '\n')
                {
                }
                ++Line.Number;
                Line.Start = pos;
                return NextToken();
            }

            if (content[pos] + "" + content[pos + 1] == "/*")
            {
                pos += 2;
                while (content[pos] + "" + content[++pos] != "*/")
                {
                    if (content[pos] == '\n')
                    {
                        ++Line.Number;
                        Line.Start = pos + 1;
                    }
                }
                ++pos;
                return NextToken();
            }

            cur = new Token()
            {
                Type = TokenType.Unknown,
                Position = SourcePosition
            };

            if (IsValidIdentStartSymbol(content[pos]))
            {
                temp += content[pos];
                while (IsValidIdentSymbol(content[++pos]))
                    temp += content[pos];
                if (temp == "true" || temp == "false")
                {
                    cur.Type = TokenType.Constant;
                    cur.ConstType = ConstantType.Bool;
                }
                else if (temp == "null")
                {
                    cur.Type = TokenType.Constant;
                    cur.ConstType = ConstantType.Null;
                }
                else if (temp == "new")
                {
                    cur.Type = TokenType.Operator;
                    cur.Operation = Operation.From(temp);
                }
                else
                    cur.Type = TokenType.Identifier;
                cur.Representation = temp;
            }
            else if (IsDigit(content[pos]))
            {
                cur.Type = TokenType.Constant;
                switch (content[++pos])
                {
                    case 'x':
                        temp = ParseHexDigit(content);
                        break;
                    case 'o':
                        temp = ParseOctDigit(content);
                        break;
                    case 'b':
                        temp = ParseBinDigit(content);
                        break;
                    default:
                        --pos;
                        temp = ParseDecDigit(content);
                        break;
                }
                if (content[pos] + "" + content[pos + 1] == ULONG_SUFFIX)
                {
                    pos += 2;
                    cur.ConstType = ConstantType.UI64;
                }
                else if ("" + content[pos] == UINT_SUFFIX)
                {
                    ++pos;
                    cur.ConstType = ConstantType.UI32;
                }
                else if ("" + content[pos] == LONG_SUFFIX)
                {
                    ++pos;
                    cur.ConstType = ConstantType.I64;
                }
                else if ("" + content[pos] == FLOAT_SUFFIX)
                {
                    ++pos;
                    cur.ConstType = ConstantType.Double;
                }
                else if (temp.Contains("."))
                {
                    cur.ConstType = ConstantType.Double;
                }
                else
                {
                    cur.ConstType = ConstantType.I32;
                }

                if (IsValidIdentStartSymbol(content[pos]))
                {
                    InfoProvider.AddError("Illegal numeric identifier", ExceptionType.NonNumericValue, SourcePosition);
                }
                cur.Representation = temp;
            }
            else if ("{}[]():,?@".Contains("" + content[pos]))
            {
                cur.Type = TokenType.Delimiter;
                cur.Representation = "" + content[pos++];
            }
            else if (content[pos] == ';')
            {
                cur.Type = TokenType.Semicolon;
                cur.Representation = ";";
                ++pos;
            }
            else if ("+-*/.:!&|%^~<>=".Contains("" + content[pos]))
            {
                cur.Type = TokenType.Operator;
                temp += content[pos];
                string twoCharOp = content[pos] + "" + content[pos + 1];
                if (new List<string> { "++", "--", "==", "!=", "<=", ">=", "->", "<-", "=>", ">>", "<<", "||", "&&", }.Contains(twoCharOp))
                {
                    temp = twoCharOp;
                    cur.Operation = Operation.From(twoCharOp);
                    pos += 2;
                }
                else if (new List<string> { "+=", "-=", "*=", "/=", "|=", "&=", "^=", "~=", "%=" }.Contains(twoCharOp))
                {
                    temp = twoCharOp;
                    cur.Operation = Operation.From(twoCharOp);
                    pos += 2;
                }
                else if (new List<string> { ">>=", "<<=" }.Contains(twoCharOp + content[pos + 2]))
                {
                    temp = twoCharOp + content[pos + 2];
                    pos += 3;
                    cur.Operation = Operation.From(temp);
                }
                else
                {
                    cur.Operation = Operation.From(temp);
                    ++pos;
                }
                cur.Representation = temp;
            }
            else if ("" + content[pos] == "#")
            {
                cur.Type = TokenType.ImplicitIdentifier;
                cur.Representation = "#";
                ++pos;
            }
            else if (content[pos] == '"')
            {
                temp = "\"";
                while (content[++pos] != '"')
                    temp += content[pos];
                ++pos;
                cur.Representation = temp + "\"";
                cur.Type = TokenType.Constant;
                cur.ConstType = ConstantType.String;
            }
            else if (content[pos] == '\'')
            {
                temp = "'";
                while (content[++pos] != '\'')
                    temp += content[pos];
                ++pos;
                cur.Representation = temp + "'";
                cur.Type = TokenType.Constant;
                cur.ConstType = ConstantType.Char;
            }

            if (cur.Type == TokenType.Unknown)
            {
                InfoProvider.AddError($"Unknown symbol `{content[pos]}`", ExceptionType.IllegalToken, SourcePosition);
                ++pos;
            }

            return cur;
        }

        private static bool IsValidIdentStartSymbol(char ch)
        {
            return (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || ch == '_' || ch == '$';
        }

        private static bool IsValidIdentSymbol(char ch)
        {
            return IsValidIdentStartSymbol(ch) || IsDigit(ch);
        }

        private static bool IsDigit(char ch)
        {
            return ch >= '0' && ch <= '9';
        }

        private static bool IsHexDigit(char ch)
        {
            return (ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
        }

        private static bool IsOctDigit(char ch)
        {
            return ch >= '0' && ch <= '7';
        }

        private static bool IsBinDigit(char ch)
        {
            return ch == '0' || ch == '1';
        }

        private string ParseHexDigit(ReadOnlySpan<char> content)
        {
            string res = "";
            while (IsHexDigit(content[++pos]))
                res += content[pos];

            return "" + Convert.ToUInt64(res, 16);
        }

        private string ParseOctDigit(ReadOnlySpan<char> content)
        {
            string res = "";
            while (IsOctDigit(content[++pos]))
                res += content[pos];

            return "" + Convert.ToUInt64(res, 8);
        }

        private string ParseBinDigit(ReadOnlySpan<char> content)
        {
            string res = "";
            while (IsBinDigit(content[++pos]))
                res += content[pos];

            return "" + Convert.ToUInt64(res, 2);
        }

        private string ParseDecDigit(ReadOnlySpan<char> content)
        {
            string res = "";
            bool floatingPoint = false;

            if (!IsDigit(content[pos]))
                return res;
            res += content[pos++];
            while (IsDigit(content[pos]) || (content[pos] == '.' && !floatingPoint))
            {
                if (content[pos] == '.')
                    floatingPoint = true;
                res += content[pos++];
            }

            return res;
        }
    }
}