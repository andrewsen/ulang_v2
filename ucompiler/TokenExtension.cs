using System;

namespace Compiler
{
    public static class TokenExtension
    {
        public static string GetIdentifier(this TokenStream toks) {
            var id = toks.Current;
            if (id.Type != TokenType.Identifier)
                InfoProvider.AddError("Identifier expected", ExceptionType.IllegalToken, toks.SourcePosition);
            return id.ToString();
        }

        public static string GetIdentifierNext(this TokenStream toks) {
            var id = toks.Next();
            if (id.Type != TokenType.Identifier)
                InfoProvider.AddError("Identifier expected", ExceptionType.IllegalToken, toks.SourcePosition);
            return id.ToString();
        }

        public static bool Is(this TokenStream toks, string str) {
            return toks.Current == str;
        }

        public static bool Is(this TokenStream toks, string str, TokenType tokType) {
            return toks.Current == str && toks.Current.Type == tokType;
        }

        public static bool Is(this TokenStream toks, string str, ConstantType constType) {
            return toks.Current == str && toks.Current.ConstType == constType;
        }

        public static bool IsNext(this TokenStream toks, string str) {
            return toks.Next() == str;
        }

        public static bool IsNext(this TokenStream toks, string str, TokenType tokType) {
            return toks.Next() == str && toks.Current.Type == tokType;
        }

        public static bool IsNext(this TokenStream toks, string str, ConstantType constType) {
            return toks.Next() == str && toks.Current.ConstType == constType;
        }

        public static bool LookIfNext(this TokenStream toks, string str) {
            var res = toks.Next() == str;
            toks.PushBack();
            return res;
        }

        public static bool LookIfNext(this TokenStream toks, string str, TokenType tokType) {
            var res = toks.Next() == str && toks.Current.Type == tokType;
            toks.PushBack();
            return res;
        }

        public static bool LookIfNext(this TokenStream toks, string str, ConstantType constType) {
            var res = toks.Next() == str && toks.Current.ConstType == constType;
            toks.PushBack();
            return res;
        }

        public static void CheckNext(this TokenStream toks, string str, TokenType type, ExceptionType extype) {
            if (!toks.IsNext(str, type))
                InfoProvider.AddError("`" + str + "` expected", extype, toks.SourcePosition);
        }

        public static void Check(this TokenStream toks, string str, TokenType type, ExceptionType extype) {
            if (!toks.Is(str, type))
                InfoProvider.AddError("`" + str + "` expected", extype, toks.SourcePosition);
        }

        public static string CollectUntil(this TokenStream toks, TokenType tokType, bool include = true) {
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

        public static string CollectNextUntil(this TokenStream toks, TokenType tokType, bool include = true) {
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

        public static TypeInfo CurrentType(this TokenStream toks, TypeReaderConf conf = TypeReaderConf.None) {
            string identifier = toks.GetIdentifier();
            return readType(toks, identifier, conf);
        }

        public static TypeInfo NextType(this TokenStream toks, TypeReaderConf conf = TypeReaderConf.None) {
            string identifier = toks.GetIdentifierNext();
            return readType(toks, identifier, conf);
        }

        private static TypeInfo readType(TokenStream toks, string identifier, TypeReaderConf conf) {
            if (identifier == "void" && !conf.HasFlag(TypeReaderConf.IncludeVoid))
                InfoProvider.AddError("Unexpected `void` type", ExceptionType.IllegalType, toks.SourcePosition);
            else if (identifier == "var" && !conf.HasFlag(TypeReaderConf.IncludeVar))
                InfoProvider.AddError("Unexpected implicit type", ExceptionType.IllegalType, toks.SourcePosition);

            int dimens = 0;
            int tempPos;

            while (!toks.Eof) {
                tempPos = toks.TokenPosition;
                if (toks.IsNext("[")) {
                    dimens++;
                }
                else {
                    toks.PushBack();
                    break;
                }
                if (!conf.HasFlag(TypeReaderConf.Soft))
                    toks.CheckNext("]", TokenType.Delimiter, ExceptionType.Brace);
                else if (!toks.IsNext("]")) {
                    --dimens;
                    toks.TokenPosition = tempPos;
                    break;
                }
            }

            if (identifier == "void" && dimens > 0)
                InfoProvider.AddError("Unexpected `void` typed array", ExceptionType.IllegalType, toks.SourcePosition);
            else if (identifier == "var" && dimens > 0)
                InfoProvider.AddError("Array should have explicit type", ExceptionType.IllegalType, toks.SourcePosition);

            TypeInfo result;
            if (TypesHelper.IsPlainType(identifier))
                //result = typeTable.AddPlain(identifier);
                result = new TypeInfo(TypeInfoKind.Plain, identifier, dimens);
            else if (identifier == "var")
                //result = new ImplicitType();
                result = new TypeInfo(TypeInfoKind.Implicit, identifier, dimens);
            else
                //result = typeTable.AddClass(identifier);//new ClassType(identifier);
                result = new TypeInfo(TypeInfoKind.Complex, identifier, dimens);
            return result;
        }

        /*public static DataType GetTypeNext(TokenStream toks)
        {
            string pod = toks.Next();
            if (!isPODType(pod))
                throw new CompilerException(ExceptionType.IllegalType, "Illegal type in `foreach`", toks);
            if (toks.Next() != "[")
            {
                toks.PushBack();
                return new DataType(getPODType(pod));
            }

            int dimens = 0;
            while (toks.ToString() == "[")
            {
                ++dimens;
                checkNextToken(toks, "]");
                toks.Next();
            }

            toks.PushBack();
            return new DataType(DataTypes.Array, new DataType(getPODType(pod)), dimens); 
        }

        private void checkEos(TokenStream toks)
        {
            if (!isEos(toks))
                throw new CompilerException(ExceptionType.EosExpexted, "End of statement expected (;)", tokens);
        }

        private void checkEosNext(TokenStream toks)
        {
            if (!isEosNext(toks))
                throw new CompilerException(ExceptionType.EosExpexted, "End of statement expected (;)", tokens);
        }

        void checkNextToken(TokenStream toks, string str)
        {
            if(toks.Next() != str)
                throw new CompilerException(ExceptionType.IllegalToken, "`" + str + "` expected", toks);
        }

        private bool isEos(TokenStream toks)
        {
            if (toks.ToString() != ";" && toks.Type != TokenType.Separator)
                return false;
            return true;
        }

        private bool isEosNext(TokenStream toks)
        {
            if (toks.Next() != ";" && toks.Type != TokenType.Separator)
                return false;
            return true;
        }

        private bool isPODType(string str, bool @void = false)
        {
            if (CommandArgs.lang == SyntaxLang.English)
                switch (str)
                {
                    case "bool":
                    case "byte":
                    case "char":
                    case "short":
                    case "int":
                    case "uint":
                    case "long":
                    case "ulong":
                    case "string":
                    case "double":
                        return true;
                    case "void":
                        if (@void)
                            return true;
                        else
                            return false;
                    case "array":
                        if(CommandArgs.allowBuiltins)
                            return true;
                        else 
                            return false;
                    default:
                        return false;
                }
            else
                switch (str)
                {
                    case "буль":
                    case "байт":
                    case "зкоротке":
                    case "зціле":
                    case "ціле":
                    case "здовге":
                    case "довге":
                    case "рядок":
                    case "подвійне":
                        return true;
                    case "воід":
                        if (@void)
                            return true;
                        else
                            return false;
                    default:
                        return false;
                }
        }*/
    }
}

