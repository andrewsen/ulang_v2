using System;
using Compiler.Logger;
using Compiler.Stages.Tokenization;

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
                InfoProvider.AddError($"`{str}` expected", extype, toks.Current.Position);
        }

        public static void Check(this ITokenStream toks, string str, TokenType type, ExceptionType extype) {
            if (!toks.Is(str, type))
                InfoProvider.AddError($"`{str}` expected", extype, toks.Current.Position);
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

        public static TypeInfo CurrentType(this ITokenStream toks, TypeReaderConf conf = TypeReaderConf.None) {
            string identifier = toks.GetIdentifier();
            return ReadType(toks, identifier, conf);
        }

        public static TypeInfo NextType(this ITokenStream toks, TypeReaderConf conf = TypeReaderConf.None) {
            string identifier = toks.GetIdentifierNext();
            return ReadType(toks, identifier, conf);
        }

        private static TypeInfo ReadType(ITokenStream toks, string identifier, TypeReaderConf conf) {
            if (identifier == "void" && !conf.HasFlag(TypeReaderConf.IncludeVoid))
                InfoProvider.AddError("Unexpected `void` type", ExceptionType.IllegalType, toks.Current.Position);
            else if (identifier == Alphabet.VAR && !conf.HasFlag(TypeReaderConf.IncludeVar))
                InfoProvider.AddError("Unexpected implicit type", ExceptionType.IllegalType, toks.Current.Position);

            int dimens = 0;

            while (!toks.IsEof) {
                if (toks.IsNext("[")) {
                    dimens++;
                }
                else {
                    toks.PushBack();
                    break;
                }
                if (conf.HasFlag(TypeReaderConf.Soft))
                {
                    if (!toks.IsNext("]"))
                    {
                        --dimens;
                        toks.PushBack();
                        break;
                    }
                }
                else 
                    toks.CheckNext("]", TokenType.Delimiter, ExceptionType.Brace);
            }

            if (identifier == "void" && dimens > 0)
                InfoProvider.AddError("Unexpected `void` typed array", ExceptionType.IllegalType, toks.Current.Position);
            else if (identifier == Alphabet.VAR && dimens > 0)
                InfoProvider.AddError("Array should have explicit type", ExceptionType.IllegalType, toks.Current.Position);

            TypeInfo result;
            if (TypesHelper.IsPlainType(identifier))
                result = new TypeInfo(TypeInfoKind.Plain, identifier, dimens);
            else if (identifier == Alphabet.VAR)
                result = new TypeInfo(TypeInfoKind.Implicit, identifier, dimens);
            else
                result = new TypeInfo(TypeInfoKind.Complex, identifier, dimens);
            return result;
        }
    }
}

