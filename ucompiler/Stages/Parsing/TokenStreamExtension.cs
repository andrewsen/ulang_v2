using System;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;
using ucompiler.Logger;

namespace Compiler.Stages.Parsing
{
    public static class TokenStreamExtension
    {
        public static Token GetIdentifier(this ITokenStream toks) {
            var id = toks.Current;
            if (id.Type != TokenType.Identifier)
                InfoProvider.AddError("Identifier expected", ExceptionType.IllegalToken, toks.Current.Position);
            return id;
        }

        public static Token GetIdentifierNext(this ITokenStream toks) {
            var id = toks.Next();
            if (id.Type != TokenType.Identifier)
                InfoProvider.AddError("Identifier expected", ExceptionType.IllegalToken, toks.Current.Position);
            return id;
        }

        public static bool Is(this ITokenStream toks, string str) {
            return toks.Current == str;
        }

        public static bool Is(this ITokenStream toks, string str, TokenType tokType) {
            return toks.Current == str && toks.Current.Type == tokType;
        }

        public static bool Is(this ITokenStream toks, string str, ConstantType constType) {
            return toks.Current == str && toks.Current.ConstType == constType;
        }

        public static bool IsNext(this ITokenStream toks, string str) {
            return toks.Next() == str;
        }

        public static bool IsNext(this ITokenStream toks, string str, TokenType tokType) {
            return toks.Next() == str && toks.Current.Type == tokType;
        }

        public static bool IsNext(this ITokenStream toks, string str, ConstantType constType) {
            return toks.Next() == str && toks.Current.ConstType == constType;
        }

        public static bool LookIfNext(this ITokenStream toks, string str) {
            var res = toks.Next() == str;
            toks.PushBack();
            return res;
        }

        public static bool LookIfNext(this ITokenStream toks, string str, TokenType tokType) {
            var res = toks.Next() == str && toks.Current.Type == tokType;
            toks.PushBack();
            return res;
        }

        public static bool LookIfNext(this ITokenStream toks, string str, ConstantType constType) {
            var res = toks.Next() == str && toks.Current.ConstType == constType;
            toks.PushBack();
            return res;
        }

        public static void CheckNext(this ITokenStream toks, string str, TokenType type, ExceptionType extype) {
            if (!toks.IsNext(str, type))
            {
                toks.PushBack();
                InfoProvider.AddError($"`{str}` expected", extype, toks.Current.Position);
                toks.Skip();
            }
        }

        public static void Check(this ITokenStream toks, string str, TokenType type, ExceptionType extype) {
            if (!toks.Is(str, type))
            {
                toks.PushBack();
                InfoProvider.AddError($"`{str}` expected", extype, toks.Current.Position);
                toks.Skip();
            }
        }

        public static string CollectUntil(this ITokenStream toks, TokenType tokType, bool include = true) {
            string result = "";

            while (toks.Current.Type != tokType) {
                result += toks.Current.Representation + " ";
                toks.Next();
            }

            if (!include) {
                toks.PushBack();
                return result.TrimEnd();
            }
            return result + toks.Current.Representation;
        }

        public static string CollectNextUntil(this ITokenStream toks, TokenType tokType, bool include = true) {
            string result = "";

            while (toks.Next().Type != tokType) {
                result += toks.Current.Representation + " ";
            }

            if (!include) {
                toks.PushBack();
                return result.TrimEnd();
            }
            return result + toks.Current.Representation;
        }
    }
}

