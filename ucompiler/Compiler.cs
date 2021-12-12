using System.Security.AccessControl;
using System.Security.Principal;
using System.Reflection.Metadata;
using System.Security.Authentication.ExtendedProtection;
using System;
using System.Linq;
using System.IO;

using static Compiler.Stages.Tokenization.Alphabet;
using System.Collections.Generic;
using System.Security.Cryptography;
using Compiler.Stages.Tokenization;

namespace Compiler
{
    public class Compiler
    {
        public CompilerConfig Config;
        private AttributeList boundAttributes = new();
        private DirectiveList directiveList = new();
        private MetadataList metadataList = new();
        private TypeTable typeTable = new();
        private ClassList classList = new();

        public ClassList ClassList => classList;

        private List<Token> defaultSyncList = new()
        {
            new Token { Representation = SEMICOLON, Type = TokenType.Semicolon },
            new Token { Representation = BLOCK_C, Type = TokenType.Delimiter },
        };

        private List<string> keywords = new()
        {
            VAR, IF, ELSE, FOR, WHILE, FOREACH, DO, BREAK, CONTINUE, RETURN, SWITCH, CASE,
            DEFATULT, IMPORT, CLASS, STATIC, NATIVE, CONST, PUBLIC, PRIVATE, PROTECTED, NEW, IS, AS
        };

        public Compiler(CompilerConfig config) {
            Config = config;

            // TODO: Add plain types
            typeTable.GenerateTypeTable(new IType[] {
                new PlainType(DataTypes.Bool),
                new PlainType(DataTypes.Char),
                new PlainType(DataTypes.UI8),
                new PlainType(DataTypes.I8),
                new PlainType(DataTypes.UI16),
                new PlainType(DataTypes.I16),
                new PlainType(DataTypes.UI32),
                new PlainType(DataTypes.I32),
                new PlainType(DataTypes.UI64),
                new PlainType(DataTypes.I64),
                new PlainType(DataTypes.Double),
                new PlainType(DataTypes.String),
            });
        }

        public void Compile()
        {
            foreach (var src in Config.Sources) {
                var sourceHolder = new SourceHolder(src);
                var tokenizer = new Tokenizer(Config, sourceHolder);
                var tokenStream = tokenizer.Tokenize();

                var parser = new Parser(Config, sourceHolder);
                var root = parser.Parse(tokenStream);

                // codeGen
            }
        }

        public void CompileOld() {

            foreach (var src in Config.Sources) {
                // Parsing classes and their content (fields, props, methods)
                parseGlobalScope(src);
            }

            foreach (var clazz in classList) {
                compileClass(clazz);
            }

            foreach (var src in Config.Sources) {
                // Compiling 
                // TODO: Rework it
                compileFile(src);
            }

            //IRCodeGenerator gen = new IRCodeGenerator(Config, directiveList, metadataList, classList);
            //gen.Generate();
            var asmGen = new CodeGenSourceBackend(Config, directiveList, metadataList, classList);
            asmGen.Generate();
        }

        private void compileClass(ClassType clazz) {
            foreach (var method in clazz.SymbolTable.Methods) {
                //evalMethod(method);
            }
        }

        private void parseGlobalScope(string src) {
            // FIXME: Only for testing
            TokenStream gStream = new TokenStream(File.ReadAllText(src), src);
            //TokenStream gStream = new TokenStream(src, "<testing>");

            while (!gStream.NextEof()) {
                // On most top level we have only attributres, classes and imports
                Token token = gStream.Current;
                switch (token) {
                    case ATTR:
                        parseAttribute(gStream);
                        break;
                    case IMPORT:
                        parseImport(gStream);
                        break;
                    case PUBLIC:
                        parseClass(gStream, AccessModifier.Public);
                        break;
                    case PRIVATE:
                    case CLASS:
                        parseClass(gStream, AccessModifier.Private);
                        break;
                }
            }
        }

        private void parseAttribute(TokenStream gStream) {
            if (!gStream.LookIfNext(ATTR)) {
                return;
            }

            gStream.Next();

            AttributeReader reader = new AttributeReader(gStream);

            var attr = reader.Read();

            switch (attr.Name) {
                case "AllowBuiltins":
                    Config.AllowBuiltins = true;
                    break;
                case "AddMeta":
                case "Info":
                case "Define": {
                        if ((attr.Data.Count > 2 || attr.Data.Count < 1 || !(attr.Data[0].Value is string)) && !attr.Data[0].IsOptional) {
                            InfoProvider.AddError("@AddMeta: Incorrect data", ExceptionType.AttributeException, gStream.SourcePosition);
                            //throw new AttributeException("AddMeta", "Incorrect data");
                        }

                        Metadata md = new Metadata();
                        if (attr.Data[0].IsOptional) {
                            md.Key = attr.Data[0].Key;
                            md.Value = attr.Data[0].Value;
                            md.Type = attr.Data[0].Type;
                        }
                        else {
                            md.Key = attr.Data[0].Value as string;
                            if (attr.Data.Count == 2) {
                                md.Value = attr.Data[1].Value;
                                md.Type = attr.Data[1].Type;
                            }
                            else
                                md.Type = DataTypes.Void;
                        }
                        var mlist = from m in metadataList
                                    where m.Key == md.Key
                                    select m;
                        if (mlist.ToList().Count != 0)
                            InfoProvider.AddError("Meta key " + md.Key + " exists", ExceptionType.MetaKeyExists, gStream.SourcePosition);
                        //throw new CompilerException(ExceptionType.MetaKeyExists, "Meta key " + md.key + " in module " + CommandArgs.source + " exists", tokens);

                        metadataList.Add(md);
                    }
                    break;
                case "Module":
                    if (attr.Data.Count != 1 && !(attr.Data[0].Value is string))
                        InfoProvider.AddError("@Module: Incorrect name", ExceptionType.AttributeException, gStream.SourcePosition);
                    //throw new AttributeException("Module", "Incorrect module name");
                    if (Config.OutBinaryFile == null)
                        Config.OutBinaryFile = (attr.Data[0].Value as string) + ".vas"; // TODO: FIXME
                    break;
                case "RuntimeInternal":
                    if (attr.Data.Count != 0)
                        InfoProvider.AddError("@RuntimeInternal: Too many arguments", ExceptionType.AttributeException, gStream.SourcePosition);
                    //throw new AttributeException("RuntimeInternal", "Too many arguments");
                    if (!attr.Binded)
                        InfoProvider.AddError("@RuntimeInternal must be binded to method (check `;`)", ExceptionType.AttributeException, gStream.SourcePosition);
                    //throw new AttributeException("RuntimeInternal", "`@RuntimeInternal` must be binded to function (check `;`)");
                    boundAttributes.Add(attr);
                    break;
                case "Entry":
                    if (attr.Data.Count != 0)
                        InfoProvider.AddError("@Entry: Too many arguments", ExceptionType.AttributeException, gStream.SourcePosition);
                    //throw new AttributeException("Entry", "Too many arguments");
                    if (!attr.Binded)
                        InfoProvider.AddError("@Entry must be binded to method (check `;`)", ExceptionType.AttributeException, gStream.SourcePosition);
                    //throw new AttributeException("Entry", "`@Entry` must be binded to function (check `;`)");
                    boundAttributes.Add(attr);
                    break;
                case "Debug:Set": {
                        // Making fallthru if debug option is disabled
                        if (!Config.DebugBuild)
                            goto default; // YAAAY ;D

                        if ((attr.Data.Count > 2 || attr.Data.Count < 1 || !(attr.Data[0].Value is string)) && !attr.Data[0].IsOptional) {
                            InfoProvider.AddError("@Debug:Set: Incorrect data", ExceptionType.AttributeException, gStream.SourcePosition);
                            //throw new AttributeException("Debug:Set", "Incorrect data");
                        }
                        RuntimeMetadata md = new RuntimeMetadata();
                        md.Prefix = attr.Name;
                        if (attr.Data[0].IsOptional) {
                            md.Key = attr.Data[0].Key;
                            md.Value = attr.Data[0].Value;
                            md.Type = attr.Data[0].Type;
                        }
                        else {
                            md.Key = attr.Data[0].Value as string;
                            if (attr.Data.Count == 2) {
                                md.Value = attr.Data[1].Value;
                                md.Type = attr.Data[1].Type;
                            }
                            else
                                md.Type = DataTypes.Void;
                        }
                        var mlist = from m in metadataList
                                    where m.Key == md.Key
                                    select m;
                        if (mlist.ToList().Count != 0) {
                            foreach (var m in mlist) {
                                metadataList.Remove(m);
                            }
                        }

                        metadataList.Add(md);
                    }
                    break;
                default:
                    InfoProvider.AddWarning("Unknown attribute `@" + attr.Name + "`", ExceptionType.AttributeException, gStream.SourcePosition);
                    break;
            }
        }

        private void parseImport(TokenStream gStream) {
            throw new NotImplementedException();
        }

        private void parseClass(TokenStream gStream, AccessModifier classScope) {
            var className = gStream.GetIdentifierNext();
            ClassType clazz = searchComplexType(className);

            if (clazz == null) {
                clazz = new ClassType(className) {
                    IsDefined = true,
                    DeclarationPosition = gStream.SourcePosition,
                    Scope = classScope,
                    AttributeList = boundAttributes
                };

                classList.Add(clazz);
            }
            else if (clazz.IsDefined) {
                InfoProvider.AddError($"Class with name `{className}` already defined here `{clazz.DeclarationPosition}`",
                                      ExceptionType.ClassRedefinition, gStream.SourcePosition);
            }
            else {
                classList.Add(clazz);
                clazz.IsDefined = true;
            }

            boundAttributes.Clear();

            // TODO: Inheritance here

            parseClassBody(gStream, clazz);
        }

        private void parseClassBody(TokenStream gStream, ClassType clazz) {
            gStream.CheckNext(BLOCK_O, TokenType.Delimiter, ExceptionType.Brace);

            while (!gStream.LookIfNext(BLOCK_C, TokenType.Delimiter)) {

                var entry = readCommonClassEntry(clazz, gStream);
                var typeName = gStream.GetIdentifierNext();
                
                gStream.Next();

                IClassElement parsedClassEntry;

                if (gStream.Is(PAR_O, TokenType.Delimiter)) {
                    // Ctor
                    entry.Name = typeName;
                    parsedClassEntry = parseConstructor(entry, gStream);
                }
                else {
                    gStream.PushBack();
                    
                    // Field or Prop or Method
                    entry.Type = parseType(gStream);
                    entry.Name = gStream.Current;
                    parsedClassEntry = parseFieldOrPropertyOrMethod(entry, gStream);
                }

                clazz.AddEntry(parsedClassEntry);

                /*
                if (gStream.Is(BLOCK_O) || gStream.Is(SHORT_FUNC_DECL)) {
                    // Property
                    if (entry.HasVoidType)
                        InfoProvider.AddError("Void type not allowed for properties", ExceptionType.IllegalType, gStream.SourcePosition);
                    if (entry.Modifiers.HasFlag(ClassEntryModifiers.Native))
                        InfoProvider.AddError("Properties can't be native", ExceptionType.IllegalModifier, gStream.SourcePosition);

                    Property property = parseProperty(entry, gStream);

                    clazz.SymbolTable.Add(property);
                }
                else if (gStream.Is(PAR_O)) {
                    // Method
                    if (entry.Modifiers.HasFlag(ClassEntryModifiers.Const))
                        InfoProvider.AddError("Methods can't be const", ExceptionType.IllegalModifier, gStream.SourcePosition);
                    if (entry.Modifiers.HasFlag(ClassEntryModifiers.Native) && !entry.Modifiers.HasFlag(ClassEntryModifiers.Static))
                        InfoProvider.AddError("Native methods must be declared as `static`", ExceptionType.IllegalModifier, gStream.SourcePosition);

                    Method method = parseMethod(entry, gStream);

                    clazz.SymbolTable.Add(method);
                }
                else {
                    // Field
                    if (entry.HasVoidType)
                        InfoProvider.AddError("Void type not allowed for fields", ExceptionType.IllegalType, gStream.SourcePosition);
                    if (entry.Modifiers.HasFlag(ClassEntryModifiers.Native))
                        InfoProvider.AddError("Fields can't be native", ExceptionType.IllegalModifier, gStream.SourcePosition);

                    Field field = parseField(entry, gStream);

                    clazz.SymbolTable.Add(field);
                }

                if (gStream.IsNext(BLOCK_C))
                    break;

                gStream.PushBack();
                */
            }
        }

        private IClassElement parseFieldOrPropertyOrMethod(CommonClassEntry entry, TokenStream stream) {
            stream.Next();

            if (stream.Is(ASSIGN, TokenType.Operator) || stream.Is(SEMICOLON, TokenType.Semicolon)) {
                // Field
                return parseField(entry, stream);
            }
            else if (stream.Is(BLOCK_O, TokenType.Delimiter)) {
                // Property
                return parseProperty(entry, stream);

            }
            else if (stream.Is(PAR_O, TokenType.Delimiter)) {
                // Method
                return parseMethod(entry, stream);
            }
            return null;
        }

        private Field parseField(CommonClassEntry entry, TokenStream gStream) {
            Field field = new Field();

            if (entry.Modifiers.HasFlag(ClassEntityModifiers.Native)) {
                InfoProvider.AddError("Fields can't be native", ExceptionType.IllegalModifier, gStream.SourcePosition);
            }
            if (gStream.Is(SEMICOLON) && entry.Modifiers.HasFlag(ClassEntityModifiers.Const)) {
                InfoProvider.AddError("Const field must be initialized immediately", ExceptionType.UninitedConstant, gStream.SourcePosition);
            }

            field.FromClassEntry(entry);

            if (gStream.Is(ASSIGN)) {
                field.InitialExpressionPosition = gStream.TokenPosition;
                gStream.Next();
                field.InitExpression = parseExpression(gStream);
                // TODO: Check semicolon
            }
            return field;
        }

        private Property parseProperty(CommonClassEntry entry, TokenStream gStream) {
            Property property = new Property();
            property.FromClassEntry(entry);

            // Readonly property (starts with '->')
            if (gStream.Is(SHORT_FUNC_DECL)) {
                // Short readonly properties must contain expression, not block
                Method getter = new Method();
                getter.FromClassEntry(entry);
                getter.Scope.Expressions.Add(parseExpression(gStream));

                property.Getter = getter;
            }
            else if (gStream.Is(BLOCK_O)) {
                while (!gStream.Eof) {
                    if (gStream.Next() == GETTER_DECL) {
                        if (property.Getter != null)
                            InfoProvider.AddError("Getter for this property already exists", ExceptionType.MultipleGetters, gStream.SourcePosition);
                        property.Getter = parsePropertyFunction(entry, gStream);
                    }
                    else if (gStream.Is(SETTER_DECL)) {
                        if (property.Setter != null)
                            InfoProvider.AddError("Setter for this property already exists", ExceptionType.MultipleSetters, gStream.SourcePosition);
                        property.Setter = parsePropertyFunction(entry, gStream);
                    }
                    else if (gStream.Is(BLOCK_C))
                        break;
                    else
                        InfoProvider.AddError("Unexpected symbol", ExceptionType.UnexpectedToken, gStream.SourcePosition);
                    // TODO: Reporting illegal token
                }
            }
            return property;
        }

        private Method parsePropertyFunction(CommonClassEntry entry, TokenStream gStream) {
            Method function = new Method();
            function.FromClassEntry(entry);

            if (gStream.Next() == BLOCK_O) {
                gStream.Next();
                parseBlock(function.Scope, gStream);
            }
            else {
                function.Scope.Expressions.Add(parseExpression(gStream));
            }

            return function;
        }

        private IClassElement parseConstructor(CommonClassEntry entry, TokenStream stream) {
            var ctor = new Constructor();
            ctor.FromClassEntry(entry);
            ctor.SetParameters(parseArgumentList(stream));
            stream.CheckNext(BLOCK_O, TokenType.Delimiter, ExceptionType.UnexpectedToken);
            stream.Next();

            parseBlock(ctor.Scope, stream);

            return ctor;
        }

        private Method parseMethod(CommonClassEntry entry, TokenStream gStream) {
            var method = new Method();
            method.FromClassEntry(entry);

            method.SetParameters(parseArgumentList(gStream));

            if (gStream.Next() == SHORT_FUNC_DECL) {
                method.DeclarationForm = DeclarationForm.Short;
                // Saving method start token (points after '->' symbol)
                
                gStream.Next();
                method.Scope.Expressions.Add(parseExpression(gStream));
            }
            else if (gStream.Is(BLOCK_O)) {
                method.DeclarationForm = DeclarationForm.Full;
                // Saving method start token (points on '{' symbol)

                gStream.Next();
                parseBlock(method.Scope, gStream);
            }
            else {
                InfoProvider.AddError("Unexpected symbol", ExceptionType.UnexpectedToken, gStream.SourcePosition);
            }

            return method;
        }

        private ParameterList parseArgumentList(TokenStream stream) {
            var list = new ParameterList();

            stream.Next(); // Skip `(`
            while (!stream.Is(PAR_C)) {
                var type = parseType(stream);
                var name = stream.GetIdentifierToken();

                list.Add(new Parameter(type, name));

                if (!stream.Next().IsOneOf(PAR_C, COMMA)) {
                    InfoProvider.AddError("Unexpected token in method argument list", ExceptionType.UnexpectedToken, stream.SourcePosition);
                }
            }

            return list;
        }

        private CommonClassEntry readCommonClassEntry(ClassType clazz, TokenStream gStream) {
            CommonClassEntry entry = new CommonClassEntry();

            parseAttribute(gStream);

            entry.AttributeList = boundAttributes;
            entry.AccessModifier = readAccessModifier(gStream);
            entry.DeclarationPosition = gStream.SourcePosition;
            entry.Modifiers |= readStatic(gStream) | readConst(gStream) | readNative(gStream) /*| readOverride()*/ ;
            entry.Class = clazz;

            // Search | Predefine strategy
            /*entry.Type = searchOrPredefineType(gStream.CurrentType(TypeReaderConf.IncludeVoid));

            if (gStream.Next().Type == TokenType.Identifier)
                entry.Name = gStream.Current;
            else if (gStream.Is(PAR_O, TokenType.Delimiter)) {
                if (entry.Type.Type != DataTypes.Class)
                    InfoProvider.AddError("Constructor name must be same with class name", ExceptionType.ConstructorName, gStream.SourcePosition);

                var classType = entry.Type as ClassType;
                if (classType.Name != clazz.Name)
                    InfoProvider.AddError("Constructor name must be same with class name", ExceptionType.ConstructorName, gStream.SourcePosition);

                entry.Name = clazz.Name;
                entry.Type = null;
                entry.Modifiers |= ClassEntryModifiers.Constructor;
                gStream.PushBack();
            }*/

            boundAttributes.Clear();

            return entry;
        }

        private AccessModifier readAccessModifier(TokenStream gStream) {
            var token = gStream.Next();
            AccessModifier modifier = AccessModifier.Private;
            switch (token.ToString()) {
                case PUBLIC:
                    modifier = AccessModifier.Public;
                    break;
                case PROTECTED:
                    modifier = AccessModifier.Protected;
                    break;
                case PRIVATE:
                    modifier = AccessModifier.Private;
                    break;
                default:
                    gStream.PushBack();
                    break;
            }
            return modifier;
        }

        private ClassEntityModifiers readStatic(TokenStream gStream) {
            var token = gStream.Next();
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == STATIC) {
                modifiers |= ClassEntityModifiers.Static;
            }
            else {
                gStream.PushBack();
            }

            return modifiers;
        }

        private ClassEntityModifiers readConst(TokenStream gStream) {
            var token = gStream.Next();
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == CONST) {
                modifiers |= ClassEntityModifiers.Const;
            }
            else {
                gStream.PushBack();
            }

            return modifiers;
        }

        private ClassEntityModifiers readNative(TokenStream gStream) {
            var token = gStream.Next();
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == NATIVE) {
                modifiers |= ClassEntityModifiers.Native;
            }
            else {
                gStream.PushBack();
            }

            return modifiers;
        }

        /*private void evalMethod(Method method) {
            if (method.DeclarationForm == DeclarationForm.Full) {
                method.Body = parseBlock(new CodeBlock(method.Class, method.Class, method), method.BodyStream);
                method.Body.Parent = method.Class;
                method.Body.ClassContext = method.Class;
                new IRCodeGenerator(method).Generate();
            }
            else
                InfoProvider.AddError("Short form is unsupported now", ExceptionType.NotImplemented, method.DeclarationPosition);
        }*/

        private CodeBlock parseBlock(CodeBlock parent, TokenStream lStream) {
            CodeBlock block = new CodeBlock(parent);

            while (!lStream.Eof) {
                var entryToken = lStream.Next();

                if (!(entryToken.IsIdentifier() || entryToken.IsSemicolon() || entryToken.IsOp() || (entryToken.IsOneOf(TokenType.Delimiter, BLOCK_C))))
                    InfoProvider.AddError("Identifier, control keyword, type or block expected", ExceptionType.IllegalToken, lStream.SourcePosition);

                switch (entryToken.Representation) {
                    case IF:
                        parseIfBlock(block, lStream);
                        break;
                    case FOR:
                        parseFor(block, lStream);
                        break;
                    case WHILE:
                        parseWhile(block, lStream);
                        break;
                    case DO:
                        ParseDoWhile(block, lStream);
                        break;
                    case BREAK:
                        parseBreak(block, lStream);
                        break;
                    case CONTINUE:
                        parseContinue(block, lStream);
                        break;
                    case SWITCH:
                        throw new InternalException("Unimplemented yet");
                    case FOREACH:
                        throw new InternalException("Unimplemented yet");
                    case VAR:
                    case VAL:
                        parseDeclaration(block, lStream);
                        break;
                    case RETURN:
                        // TODO: Andrew Senko: Add control flow control (lol)
                        evalReturn(block, lStream);
                        break;
                    case BLOCK_O:
                        parseBlock(parent, lStream);
                        break;
                    case BLOCK_C:
                        return block;
                    case ELSE:
                        InfoProvider.AddError("Unbound `else` statement", ExceptionType.UnboundElse, lStream.SourcePosition);
                        break;
                    case CASE:
                        InfoProvider.AddError("Unbound `case` statement", ExceptionType.UnboundCase, lStream.SourcePosition);
                        break;
                    case DEFATULT:
                        InfoProvider.AddError("Unbound `default` statement", ExceptionType.UnboundDefault, lStream.SourcePosition);
                        break;
                    default:
                        parseStatement(block, lStream);
                        break;
                }
            }

            return block;
        }

        private IExpression evalBlockOrStatement(CodeBlock parent, TokenStream lStream) {
            if (lStream.Is(BLOCK_O, TokenType.Delimiter))
                return parseBlock(parent, lStream);
            return evalExpression(parent, lStream);
        }

        private void parseIfBlock(CodeBlock parent, TokenStream lStream) {
            IfBlock ifBlock = new IfBlock(parent);
            //ifBlock.MasterIf = evalConditionalPart(parent, lStream);
            //evalIfTail(ifBlock, parent, lStream);

            ifBlock.ElsePart = parseIf(ifBlock.ConditionBlockList, parent, lStream);

            parent.Expressions.Add(ifBlock);
        }

        private IExpression parseIf(List<ConditionalPart> conditionBlockList, CodeBlock parent, TokenStream stream) {
            ConditionalPart ifPart = new ConditionalPart();

            // Now token stream points on next token `if` (should be `(` token)
            if (!stream.IsNext(PAR_O, TokenType.Delimiter)) {
                InfoProvider.AddError("`(` expected after `if` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, stream.SourcePosition);
                stream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            stream.Next();
            var condition = parseExpression(stream);

            ifPart.Condition = condition;

            ifPart.Body = evalBlockOrStatement(parent, stream);

            conditionBlockList.Add(ifPart);

            if (stream.Is(ELSE)) {
                if (stream.IsNext(IF))
                    return parseIf(conditionBlockList, parent, stream);
                else
                    return parseElse(parent, stream);
            }

            return null;
        }

        IExpression parseElse(CodeBlock parent, TokenStream stream) {
            if (stream.Is(BLOCK_O))
                return parseBlock(parent, stream);
            return parseExpression(stream);
        }

        private void parseFor(CodeBlock parent, TokenStream lStream) {
            For forStatement = new For(parent);
            var position = lStream.SourcePosition;

            // Now token stream points on next token `if` (should be `(` token)
            if (!lStream.IsNext(PAR_O, TokenType.Delimiter)) {
                InfoProvider.AddError("`(` expected after `for` keyword as a beginning of init statement", ExceptionType.MissingParenthesis, lStream.SourcePosition);
                lStream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // for (<init>; <condition>; <increment>) <body>

            // <init>;
            var init = evalLocalVarDeclaration(forStatement.Scope, lStream.Pass());
            var condition = evalExpression(forStatement.Scope, lStream.Pass());

            //if (condition.ExpressionRoot.Type.Type != DataTypes.Bool)
            //    InfoProvider.AddError("Condition in `for` clause should have boolean type, but it does not", ExceptionType.IllegalType, position);

            forStatement.Condition = condition;
            forStatement.Iteration = evalExpression(forStatement.Scope, lStream.Pass(), ParsingPolicy.Both);

            forStatement.Body = evalBlockOrStatement(parent, lStream.Pass());

            if (lStream.IsNext(ELSE, TokenType.Identifier))
                forStatement.ElsePart = evalBlockOrStatement(parent, lStream);
            parent.Expressions.Add(forStatement);
        }

        private void parseWhile(CodeBlock parent, TokenStream lStream) {
            While whileStatement = new While(parent);
            var position = lStream.SourcePosition;

            // Now token stream points on next token `if` (should be `(` token)
            if (!lStream.IsNext(PAR_O, TokenType.Delimiter)) {
                InfoProvider.AddError("`(` expected after `while` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, lStream.SourcePosition);
                lStream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            var condition = evalExpression(parent, lStream.Pass(), ParsingPolicy.Both);

            if (condition.ExpressionRoot.Type.Type != DataTypes.Bool)
                InfoProvider.AddError("Condition in `while` clause should have boolean type, but it does not", ExceptionType.IllegalType, position);

            whileStatement.Condition = condition;

            whileStatement.Body = evalBlockOrStatement(parent, lStream.Pass());

            if (lStream.IsNext(ELSE, TokenType.Identifier))
                whileStatement.ElsePart = evalBlockOrStatement(parent, lStream.Pass());

            parent.Expressions.Add(whileStatement);
        }

        private void ParseDoWhile(CodeBlock parent, TokenStream lStream) {
            DoWhile whileStatement = new DoWhile(parent);
            var position = lStream.SourcePosition;

            lStream.CheckNext(BLOCK_O, TokenType.Delimiter, ExceptionType.Brace);

            whileStatement.Body = parseBlock(parent, lStream);

            lStream.CheckNext(WHILE, TokenType.Identifier, ExceptionType.KeywordExpected);

            // Now token stream points on next token `if` (should be `(` token)
            if (!lStream.IsNext(PAR_O, TokenType.Delimiter)) {
                InfoProvider.AddError("`(` expected after `while` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, lStream.SourcePosition);
                lStream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            var condition = evalExpression(parent, lStream.Pass(), ParsingPolicy.Both);

            if (condition.ExpressionRoot.Type.Type != DataTypes.Bool)
                InfoProvider.AddError("Condition in `while` clause should have boolean type, but it does not", ExceptionType.IllegalType, position);

            whileStatement.Condition = condition;
            lStream.CheckNext(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            parent.Expressions.Add(whileStatement);

            // No `else` case for now. Sorry :(
            //lStream.Next();
            //if (lStream.IsNext(ELSE, TokenType.Identifier))
            //    whileStatement.ElsePart = evalBlockOrStatement(parent, lStream);
        }

        private void parseBreak(CodeBlock parent, TokenStream lStream) {
            lStream.CheckNext(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            parent.Expressions.Add(new Break());
        }

        private void parseContinue(CodeBlock parent, TokenStream lStream) {
            lStream.CheckNext(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            parent.Expressions.Add(new Continue());
        }

        private void evalReturn(CodeBlock parent, TokenStream lStream) {
            Return retStatement = new Return(parent);
            var position = lStream.SourcePosition;

            lStream.Next();
            var expr = evalExpression(parent, lStream);

            var retType = parent.MethodContext.Type;
            if (!retType.Equals(expr.ExpressionRoot.Type)) {
                var result = tryCreateImplicitCast(expr.ExpressionRoot, retType);
                if (result == null)
                    InfoProvider.AddFatal($"Can't cast return type {expr.ExpressionRoot.Type} to method's type {retType}",
                                          ExceptionType.IllegalType, position);
                expr.ExpressionRoot = result;
            }

            retStatement.Expression = expr;
            parent.Expressions.Add(retStatement);
        }

        public void parseDeclaration(CodeBlock parent, TokenStream stream) {
            if (!stream.Current.IsOneOf(VAR, VAL))
                InfoProvider.AddError("`var` or `val` expected in local variable declaration", ExceptionType.UnexpectedToken, stream.Current.Position);
            
            Variable localVar = new Variable()
            {
                IsConst = stream.Is(VAL)
            };
            
            Expression initExpression = null;

            if (!stream.Next().IsIdentifier())
                InfoProvider.AddError("Identifier expected in variable declaration", ExceptionType.IdentifierExpected, stream.Current.Position);

            localVar.Name = stream.Current;
            
            if (stream.IsNext(COLON)) {
                stream.Next();
                localVar.Type = parseType(stream);
            }

            if (stream.Current.IsOp(OperationType.Assign)) {
                stream.Next();
                initExpression = parseExpression(stream);
            }

            parent.Expressions.Add(new VariableDeclaration(localVar, initExpression));
        }

        public void parseStatement(CodeBlock parent, TokenStream stream) {
            var expr = evalExpression(parent, stream);
            parent.Expressions.Add(expr);
        }

        private Expression evalExpression(CodeBlock parent, TokenStream lStream, ParsingPolicy parsingPolicy = ParsingPolicy.SyncTokens) {
            return parseExpression(lStream);
            /*var pos = lStream.SourcePosition;
            var expr = buildPostfixForm(lStream, parsingPolicy);

            if (expr.Count == 0)
                return new Expression(new Node(null) { Type = typeTable.AddPlain(DataTypes.Void) }, pos);

            var rootNode = expressionToAST(expr);

            // If errors were detected during syntax alanysis - handle it and stop compilation
            if (InfoProvider.HasErrors)
                InfoProvider.InvokeErrorHandler();
            assignTypes(rootNode, parent);

            var result = new Expression(rootNode, pos);
            return result;*/
        }

        private Variable evalLocalVarDeclaration(CodeBlock parent, TokenStream lStream) {
            var declPosition = lStream.SourcePosition;
            var type = searchType(lStream.CurrentType(TypeReaderConf.IncludeVar));
            if (type == null)
                InfoProvider.AddFatal($"Type `{lStream.Current}` not found", ExceptionType.UndefinedType, lStream.SourcePosition);

            var name = lStream.GetIdentifierNext();

            checkNamingUsage(lStream.Current, parent);

            //if (type is ClassType clazz)
            //{
            //    type = classList.Find(clazz.Name, lStream.SourcePosition);
            //}
            //else if (type is ArrayType array && array.Inner is ClassType innerClazz)
            //{
            //    array.Inner = classList.Find(innerClazz.Name, lStream.SourcePosition);
            //}

            Variable local = new Variable(parent.MethodContext) {
                Name = name,
                Type = type,
                DeclarationPosition = declPosition,
            };

            return local;
        }

        private void checkNamingUsage(Token nameToken, CodeBlock parent) {
            if (!nameToken.IsIdentifier())
                InfoProvider.AddFatal($"Identifier expected as variable name", ExceptionType.NamingViolation, nameToken.Position);
            else if (keywords.Contains(nameToken.Representation))
                InfoProvider.AddFatal($"Forbidden to use reserved words as identifiers", ExceptionType.NamingViolation, nameToken.Position);
            else if (parent.HasDeclaration(nameToken)) {
                var previousDecl = parent.FindDeclaration(nameToken);
                InfoProvider.AddError($"Identifier is already in use. Redefinition of {previousDecl.DeclarationPosition}", ExceptionType.VariableRedefinition, nameToken.Position);
            }
        }

        public Expression parseExpression(TokenStream stream) {
            Expression expression = new Expression(parseAssignment(stream));
            stream.Next();
            return expression;
        }

        public IExpressionNode parseAssignment(TokenStream stream) {
            var childOp = parseOr(stream);

            BinaryOperation op = null;
            if (stream.Current.IsOneOf(TokenType.Operator, ASSIGN, ADD_ASSIGN, SUB_ASSIGN, MUL_ASSIGN, DIV_ASSIGN,
                MOD_ASSIGN, AND_ASSIGN, OR_ASSIGN, XOR_ASSIGN, SHL_ASSIGN, SHR_ASSIGN)) {
                
                op = Operation.From(stream.Current) as BinaryOperation;
                stream.Next();

                op.Left = childOp;
                op.Right = parseAssignment(stream);
            }            

            return op ?? childOp;
        }

        public IExpressionNode parseBinaryOperation(TokenStream stream, Func<TokenStream, IExpressionNode> nextOperation, params string[] expectedOperators) {
            var childOp = nextOperation(stream);

            BinaryOperation op = null;
            while (stream.Current.IsOneOf(TokenType.Operator, expectedOperators)) {
                if (op != null) {
                    childOp = op;
                }

                op = Operation.From(stream.Current) as BinaryOperation;
                stream.Next();

                op.Left = childOp;
                op.Right = nextOperation(stream);
            }            

            return op ?? childOp;
        }

        public IExpressionNode parseOr(TokenStream stream) => parseBinaryOperation(stream, parseAnd, OR);

        public IExpressionNode parseAnd(TokenStream stream) => parseBinaryOperation(stream, parseBitOr, AND);

        public IExpressionNode parseBitOr(TokenStream stream) => parseBinaryOperation(stream, parseBitXor, BIT_OR);

        public IExpressionNode parseBitXor(TokenStream stream) => parseBinaryOperation(stream, parseBitAnd, XOR);

        public IExpressionNode parseBitAnd(TokenStream stream) => parseBinaryOperation(stream, parseEquality, BIT_AND);

        public IExpressionNode parseEquality(TokenStream stream) => parseBinaryOperation(stream, parseComparison, EQUALS, NOT_EQUALS);

        public IExpressionNode parseComparison(TokenStream stream) => parseBinaryOperation(stream, parseShift, LESS, LESS_EQ, GREATER, GREATER_EQ);

        public IExpressionNode parseShift(TokenStream stream) => parseBinaryOperation(stream, parseAddSub, SHL, SHR);

        public IExpressionNode parseAddSub(TokenStream stream) => parseBinaryOperation(stream, parseMulDivMod, ADD, SUB);

        public IExpressionNode parseMulDivMod(TokenStream stream) => parseBinaryOperation(stream, parseUnary, MUL, DIV, MOD);
        public IExpressionNode parseUnary(TokenStream stream) {
            UnaryOperation op = null, rootOp = null;

            while (stream.Current.IsOneOf(TokenType.Operator, NOT, INV, PLUS, MINUS, PRE_INC, PRE_DEC /*, CAST*/)) {
                if (op != null) {
                    var newOp = Operation.From(stream.Current, true) as UnaryOperation;
                    op.Left = newOp;
                    op = newOp;
                }
                else {
                    rootOp = op = Operation.From(stream.Current, true) as UnaryOperation;
                }
                stream.Next();
            }

            if(rootOp != null) {
                op.Left = parseCast(stream);
                return rootOp;
            }

            return parseCast(stream);
        }

        public IExpressionNode parseCast(TokenStream stream) {
            var childOp = parsePrimary(stream);

            BinaryOperation op = null;
            while (stream.Current.IsOneOf(TokenType.Identifier, AS)) {
                if (op != null) {
                    childOp = op;
                }
                
                op = Operation.From(stream.Current) as BinaryOperation;
                stream.Next();

                op.Left = childOp;
                op.Right = new TypeNode(parseType(stream));
            }

            return op ?? childOp;
        }

        public TypeInfo parseType(TokenStream stream) {
            var typeInfoBuilder = new TypeInfoBuilder();

            typeInfoBuilder.AddClassPath(stream.GetIdentifierToken());

            while (stream.IsNext(MEMBER)) {
                typeInfoBuilder.AddClassPath(stream.GetIdentifierTokenNext());
            }

            if (stream.Is(INDEXER_O)) {
                stream.CheckNext(INDEXER_C, TokenType.Delimiter, ExceptionType.Brace);
                typeInfoBuilder.AddDimension();

                while (stream.IsNext(INDEXER_O)) {
                    stream.CheckNext(INDEXER_C, TokenType.Delimiter, ExceptionType.Brace);
                    typeInfoBuilder.AddDimension();
                }
            }

            return typeInfoBuilder.Build();
        }

        public IExpressionNode parsePrimary(TokenStream stream) {
            Operation op = null;

            IExpressionNode childOp = null;
            if (stream.Is(NEW)) {
                var newOp = Operation.From(stream.Current) as UnaryOperation;

                stream.Next();
                // TODO: Cover arrays and nested types
                var typeName = parseIdentifierOrConstant(stream);
                var indexerOrCall = parseIndexerOrCall(stream, typeName) as Operation;

                if (indexerOrCall == null) {
                    InfoProvider.AddError("Constructor call or indexer expression expected after `new` operator", ExceptionType.UnexpectedOperation, stream.SourcePosition);
                }

                newOp.Left = indexerOrCall;

                op = newOp;
            }
            else {
                childOp = parseIdentifierOrExpression(stream);
            }

            while (stream.Current.IsOneOf(PAR_O, INDEXER_O, MEMBER, POST_INC, POST_DEC)) {
                if (op != null) {
                    childOp = op;
                }

                if (parseIndexerOrCall(stream, childOp) is Operation indexerOrCall)
                {
                    op = indexerOrCall;
                    continue;
                }

                switch (stream.Current.ToString()) {
                    case INDEXER_O:
                    {
                        var indexer = Operation.From(stream.Current) as BinaryOperation;
                        indexer.Left = childOp;

                        stream.Next();
                        indexer.Right = parseAssignment(stream);
                        stream.Check(INDEXER_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                        stream.Next();

                        op = indexer;
                        break;
                    }
                    case PAR_O:
                    {
                        var funcCall = Operation.From(stream.Current) as FunctionCallOperator;
                        funcCall.Callee = childOp;

                        stream.Next();
                        while (!stream.Eof && !stream.Is(PAR_C)) {
                            funcCall.AddParamNode(parseAssignment(stream));
                            stream.Next();
                            if (!stream.Current.IsOneOf(COMMA, PAR_C)) {
                                InfoProvider.AddError("`,` or `)` expected in function call", ExceptionType.IllegalToken, stream.SourcePosition);
                            }
                        }
                        stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                        stream.Next();

                        op = funcCall;
                        break;
                    }
                    case MEMBER:
                    {
                        var memberAccess = Operation.From(stream.Current) as BinaryOperation;
                        stream.Next();

                        memberAccess.Left = childOp;
                        memberAccess.Right = parseIdentifierOrConstant(stream);

                        op = memberAccess;
                        break;
                    }
                    case POST_INC:
                    case POST_DEC:
                    {
                        var unary = Operation.From(stream.Current) as UnaryOperation;
                        stream.Next();

                        unary.Left = childOp;

                        op = unary;
                        break;
                    }
                    // TODO: Parse other ops
                }
            }
            return op ?? childOp;
        }

        public IExpressionNode parseIndexerOrCall(TokenStream stream, IExpressionNode childNode) {
            Operation node = null;
            if (stream.Is(INDEXER_O))
            {
                var indexer = Operation.From(stream.Current) as BinaryOperation;
                indexer.Left = childNode;

                stream.Next();
                indexer.Right = parseAssignment(stream);
                stream.Check(INDEXER_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Next();

                node = indexer;
            }
            else if (stream.Is(PAR_O))
            {
                var funcCall = Operation.From(stream.Current) as FunctionCallOperator;
                funcCall.Callee = childNode;

                stream.Next();
                while (!stream.Eof && !stream.Is(PAR_C)) {
                    funcCall.AddParamNode(parseAssignment(stream));
                    stream.Next();
                    if (!stream.Current.IsOneOf(COMMA, PAR_C)) {
                        InfoProvider.AddError("`,` or `)` expected in function call", ExceptionType.IllegalToken, stream.SourcePosition);
                    }
                }
                stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Next();

                node = funcCall;
            }
            return node;
        }

        public IExpressionNode parseIdentifierOrExpression(TokenStream stream) {
            if (stream.Is(PAR_O)) {
                stream.Next();
                var childExpr = parseAssignment(stream);
                stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Next();
                return childExpr;
            }

            return parseIdentifierOrConstant(stream);
        }

        public IExpressionNode parseIdentifierOrConstant(TokenStream stream) {
            var token = stream.Current;
            if (token.IsIdentifier() || token.IsConstant()) {
                stream.Next();
                return new Terminal(token);
            }

            InfoProvider.AddError("Identifier or constant expected", ExceptionType.UnexpectedToken, stream.SourcePosition);
            return new Terminal(Token.Empty);
        }
        /*
        public List<Token> buildPostfixForm(TokenStream stream, ParsingPolicy parsingPolicy = ParsingPolicy.SyncTokens, List<Token> syncTokens = null) {
            // TODO: Andrew Senko: Add unary +/- support

            List<Token> resultingExpression = new List<Token>();
            Stack<int> functionArgCounter = new Stack<int>();
            Stack<Token> opStack = new Stack<Token>();
            Token lastToken = Token.EOF;

            int bracketsCount = 0;

            // Lol below
            syncTokens = syncTokens ?? defaultSyncList;

            /// <summary>
            /// Satisfieses the policy.
            /// </summary>
            /// <returns><c>true</c>, if policy was satisfiesed, <c>false</c> otherwise.</returns>
            /// <param name="token">Token.</param>
            bool satisfiesPolicy(Token token) {
                if (token == Token.EOF)
                    return false;
                switch (parsingPolicy) {
                    case ParsingPolicy.Brackets:
                        return bracketsCount >= 0;
                    case ParsingPolicy.SyncTokens:
                        return !syncTokens.Any(t => t.Representation == token.Representation && t.Type == token.Type);
                    case ParsingPolicy.Both:
                        return bracketsCount >= 0 && !syncTokens.Any(t => t.Representation == token.Representation && t.Type == token.Type);
                }
                throw new ArgumentOutOfRangeException(nameof(parsingPolicy), "Invalid parsing policy");
            }

            while (satisfiesPolicy(stream.Current)) {
                var token = stream.Current;
                if (token.IsConstant() || token.IsIdentifier()) {
                    if (lastToken.IsOneOf(TokenType.Delimiter, PAR_C, INDEXER_C))
                        InfoProvider.AddError("Unexpected identifier after brace", ExceptionType.Brace, stream.SourcePosition);
                    if (lastToken.IsConstant() || lastToken.IsIdentifier())
                        InfoProvider.AddError("Unexpected identifier", ExceptionType.BadExpression, stream.SourcePosition);
                    resultingExpression.Add(token);
                    lastToken = token;
                }
                else if (token.IsOp()) {
                    // Determine if it is prefix or postfix 
                    if (token.Operation.Is(OperationType.Inc, OperationType.Dec)) {
                        if (lastToken == Token.EOF || lastToken.IsOp() || lastToken.IsOneOf(TokenType.Delimiter, INDEXER_O, PAR_O)) {
                            token.Operation.IsPrefix = true;
                            token.Operation.Priority++;
                        }
                        else if (lastToken.IsIdentifier() || lastToken.IsOneOf(TokenType.Delimiter, INDEXER_C)) {
                            token.Operation.IsPostfix = true;
                            token.Operation.Association = Association.Right;
                        }
                        else {
                            InfoProvider.AddFatal($"Unexpected token `{stream.Current}`", ExceptionType.UnexpectedToken, stream.SourcePosition);
                        }
                    }
                    else if (token.Operation.Is(OperationType.New)) {
                        var sourcePosition = stream.SourcePosition;
                        var tokenPosition = stream.TokenPosition;
                        var type = searchType(stream.NextType(TypeReaderConf.Soft));
                        if (type == null)
                            InfoProvider.AddFatal($"Type `{stream.Current}` not found", ExceptionType.UndefinedType, stream.SourcePosition);

                        if (stream.IsNext(PAR_O, TokenType.Delimiter)) {
                            if (!(type is ClassType))
                                InfoProvider.AddError("Operator `new` not appliable to this type", ExceptionType.IllegalType, sourcePosition);
                            token.Operation.Type = OperationType.NewObj;
                            stream.TokenPosition = tokenPosition; // Next token will be identifier - constructor call
                        }
                        else if (stream.Is(INDEXER_O, TokenType.Delimiter)) {
                            stream.PushBack();
                            token.Operation.Type = OperationType.NewArr;
                            token.Representation = "new[]";
                            resultingExpression.Add(new TypedToken(type) { Position = sourcePosition });
                        }
                    }
                    else if (token.Operation.Is(OperationType.Add, OperationType.Sub) 
                            && (lastToken == Token.EOF || lastToken.IsOp() || lastToken.IsOneOf(TokenType.Delimiter, INDEXER_O, PAR_O))) {
                        token.Operation = Operation.From(token.Operation.View, true);
                    }
                    
                    if (lastToken.IsOp() && !token.Operation.IsPrefix) {
                        InfoProvider.AddFatal($"Unexpected token `{stream.Current}`", ExceptionType.UnexpectedToken, stream.SourcePosition);
                    }

                    while (opStack.Count > 0 && opStack.Peek().IsOp()) {
                        if ((token.Operation.Association == Association.Left && token.Operation.Priority <= opStack.Peek().Operation.Priority)
                           || (token.Operation.Association == Association.Right && token.Operation.Priority <= opStack.Peek().Operation.Priority)) {
                            resultingExpression.Add(opStack.Pop());
                        }
                        else
                            break;
                    }
                    opStack.Push(token);
                    lastToken = token;
                }
                else if (token == INDEXER_O) {
                    if (lastToken.IsOp() && !lastToken.IsOp(OperationType.NewArr))
                        InfoProvider.AddError("Unexpected `[`", ExceptionType.Brace, stream.SourcePosition);
                    opStack.Push(token);
                    lastToken = token;
                }
                else if (token == INDEXER_C) {
                    // a = b[c + 4];
                    // a b[c + 4] - 6 =
                    // a b c 4 + [] 6 - =
                    if (lastToken.IsOp())
                        InfoProvider.AddError("Unexpected `]`", ExceptionType.Brace, stream.SourcePosition);

                    while (opStack.Count > 0 && opStack.Peek() != INDEXER_O) {
                        if (opStack.Peek() == PAR_O)
                            InfoProvider.AddError("`)` is missed", ExceptionType.MissingParenthesis, stream.SourcePosition);
                        resultingExpression.Add(opStack.Pop());
                    }
                    if (opStack.Count == 0)
                        InfoProvider.AddError("`[` is missed", ExceptionType.Brace, stream.SourcePosition);
                    else
                        opStack.Pop();
                    token.Representation = "[]";
                    token.Type = TokenType.Operator;
                    token.Operation = Operation.From("[]");
                    resultingExpression.Add(token);
                    lastToken = token;
                }
                else if (token == PAR_O) {
                    bracketsCount++;
                    // Process as function
                    // x = fun(1, g(5, y*(3-i), 8));

                    // x = f(1, 2+3, a*(b-c), true);
                    // x f ()=

                    if (lastToken.IsIdentifier()) {
                        // Function call operator
                        var callToken = new Token();
                        callToken.Representation = "()";
                        callToken.Type = TokenType.Operator;
                        callToken.Operation = Operation.From("()");

                        // Counting function arguments by commas
                        var lookupStream = stream.Fork();
                        if (lookupStream.IsNext(PAR_C, TokenType.Delimiter))
                            callToken.Operation.ArgumentCount = 0;
                        else {
                            callToken.Operation.ArgumentCount = 1;
                            int callBracketsCount = 1;
                            while (!lookupStream.Eof && callBracketsCount > 0) {
                                if (lookupStream.IsNext(PAR_C, TokenType.Delimiter))
                                    callBracketsCount--;
                                else if (lookupStream.Is(PAR_O))
                                    callBracketsCount++;
                                else if (callBracketsCount == 1 && lookupStream.Is(COMMA, TokenType.Delimiter))
                                    callToken.Operation.ArgumentCount++;
                            }
                        }
                        if (opStack.Count != 0 && !opStack.Peek().IsOp(OperationType.NewObj)) {
                            while (opStack.Count > 0 && opStack.Peek().IsOp()) {
                                if ((callToken.Operation.Association == Association.Left && callToken.Operation.Priority <= opStack.Peek().Operation.Priority)
                                    || (callToken.Operation.Association == Association.Right && callToken.Operation.Priority <= opStack.Peek().Operation.Priority)) {
                                    resultingExpression.Add(opStack.Pop());
                                }
                                else
                                    break;
                            }
                        }

                        opStack.Push(callToken);
                        functionArgCounter.Push(0);
                    }
                    else if (!lastToken.IsOp() && !lastToken.IsOneOf(TokenType.Delimiter, PAR_O, INDEXER_O)) {
                        InfoProvider.AddError("Unexpected `(`", ExceptionType.Brace, stream.SourcePosition);
                    }

                    opStack.Push(token);
                    lastToken = token;
                }
                else if (token == PAR_C) {
                    bool isFuncCall = false;
                    bracketsCount--;
                    if (bracketsCount < 0 && (parsingPolicy == ParsingPolicy.Both || parsingPolicy == ParsingPolicy.Brackets))
                        break;

                    if ((lastToken.IsOp() && lastToken.Operation.Type != OperationType.FunctionCall)
                        || (lastToken.IsOneOf(TokenType.Delimiter, PAR_O)
                            && (opStack.Count > 1 && opStack.Skip(1).First().Operation?.Type != OperationType.FunctionCall))) {
                        // FIXME: Rework this check
                        InfoProvider.AddError("Unexpected `)`", ExceptionType.Brace, stream.SourcePosition);
                    }

                    while (opStack.Count > 0 && opStack.Peek() != PAR_O) {
                        var op = opStack.Peek(); // TODO: Verify
                        if (op.Operation.Type == OperationType.FunctionCall) {
                            isFuncCall = true;
                        }
                        else {
                            isFuncCall = false;
                        }
                        resultingExpression.Add(opStack.Pop());
                    }
                    
                    if (opStack.Count == 0 && !isFuncCall) {
                        InfoProvider.AddError("`(` is missed", ExceptionType.MissingParenthesis, stream.SourcePosition);
                    }
                    else {
                        opStack.Pop();
                    }
                }
                else if (token == COMMA) {
                    if (!(lastToken.IsConstant() || lastToken.IsIdentifier() || lastToken == PAR_C || lastToken == INDEXER_C))
                        InfoProvider.AddError("Unexpected comma", ExceptionType.UnexpectedComma, stream.SourcePosition);
                    functionArgCounter.Push(functionArgCounter.Pop() + 1);
                    while (opStack.Count != 0 && opStack.Peek() != PAR_O)
                        resultingExpression.Add(opStack.Pop());
                    lastToken = token;
                    //isUnary = true;
                }

                token = stream.Next();
                if (token == BLOCK_C) {
                    InfoProvider.AddError("Semicolon expected", ExceptionType.SemicolonExpected, lastToken.TailPosition);
                }
            }
            while (opStack.Count > 0) {
                var op = opStack.Pop();
                if (op == PAR_O)
                    InfoProvider.AddError("`)` is missed", ExceptionType.MissingParenthesis, stream.SourcePosition);
                if (op == INDEXER_O)
                    InfoProvider.AddError("`]` is missed", ExceptionType.Brace, stream.SourcePosition);
                resultingExpression.Add(op);
            }
            return resultingExpression;
        }

        public Node expressionToAST(List<Token> expr) {
            var root = makeASTNode(new Stack<Token>(expr));

            if (root.Token.Type == TokenType.OperatorAssign) {
                var newRoot = new Node(new Token {
                    Type = TokenType.Operator,
                    Representation = "=",
                    Operation = Operation.From("="),
                    Position = root.Token.Position,
                });

                newRoot.Left = root.Left;
                newRoot.Right = root;
                root.Token = new Token {
                    Type = TokenType.Operator,
                    Representation = root.Token.Representation.TrimEnd('='),
                    Operation = Operation.From(root.Token.Representation.TrimEnd('=')),
                };
                root = newRoot;
            }

            if (root.Token.IsOp(OperationType.Assign))
                root.ValueAction = ValueAction.Store;

            return root;
        }

        private Node makeASTNode(Stack<Token> polish) {
            if (polish.Count == 0)
                return null;
            var tok = polish.Pop();

            Node result = new Node(tok);
            if (tok.IsOp()) {
                if (tok.Operation.IsUnary) {
                    result.Left = makeASTNode(polish);
                    if (result.Left == null)
                        InfoProvider.AddError($"Argument of {tok} is missing", ExceptionType.BadExpression, tok.Position);
                }
                else if (!tok.Operation.IsUnary && tok.Operation.Type != OperationType.FunctionCall) {
                    result.Right = makeASTNode(polish);
                    result.Left = makeASTNode(polish);
                    if (result.Left == null && result.Right == null)
                        InfoProvider.AddError($"Both arguments of {tok} is missing", ExceptionType.BadExpression, tok.Position);
                    else if (result.Left == null || result.Right == null)
                        InfoProvider.AddError($"Argument of {tok} is missing", ExceptionType.BadExpression, tok.Position);
                    else if (tok.Operation.Type == OperationType.Assign && result.Left.Token.IsConstant())
                        InfoProvider.AddError("rvalue can't be on left side of assignment operator", ExceptionType.lValueExpected, tok.Position);
                }
                else // if(tok.Operation.Type == OperationType.FunctionCall)
                {
                    int argCount = tok.Operation.ArgumentCount + 1;
                    while (argCount-- != 0)
                        result.AddRight(makeASTNode(polish));
                    if (result.Left == null)
                        InfoProvider.AddError("No function name defined", ExceptionType.FunctionName, tok.Position);
                    else if (!result.Left.Token.IsIdentifier() && !result.Left.Token.IsOp(OperationType.MemberAccess))
                        InfoProvider.AddError("Identifier expected as function name", ExceptionType.FunctionName, tok.Position);
                }

                if (tok.IsOp(OperationType.Assign))
                    result.ValueAction = ValueAction.Load | ValueAction.Store;
                else
                    result.ValueAction = ValueAction.Load;
            }

            return result;
        }

        private void assignTypes(Node node, CodeBlock parent, List<Node> paramList = null) {
            // TODO: Andrew Senko: Add declaration checks
            List<Node> methodArgs = new List<Node>();
            if (node.Token.IsOp(OperationType.FunctionCall)) {
                for (int i = 0; i < node.Children.Count - 1; ++i) {
                    var child = node.Children[i];
                    assignTypes(child, parent);
                    methodArgs.Add(child);
                    //node.Type = CombineType(node.Type, child.Type);
                }
                var invokable = node.Left;

                // Find a method
                assignTypes(invokable, parent, methodArgs);

                var method = invokable.RelatedNamedData as Method;
                int argc = node.Children.Count - 1;
                for (int i = 0; i < argc; ++i) {
                    var child = node.Children[i];
                    var parameter = method.VisibleParameters[argc - i - 1];

                    // Casting if not equal types
                    if (!parameter.Type.Equals(child.Type)) {
                        if (child.Token.IsConstant()) {
                            child.Type = parameter.Type;
                            child.Token.ConstType = (ConstantType)parameter.Type.Type;
                        }
                        else {
                            //Node converter = new Node(new Token { Type = TokenType.Operator, Operation = Operation.Cast, Position = node.Children[i].Token.Position });
                            //converter.Type = parameter.Type;
                            //converter.Left = child;
                            //node.Children[i] = converter;
                        }
                    }
                }
                node.Type = invokable.Type;
            }
            else if (node.Token.IsOp(OperationType.NewObj)) {
                if (node.Children.Count != 1 || !node.Left.Token.IsOp(OperationType.FunctionCall))
                    InfoProvider.AddFatal("Constructor call expected in `new` statement", ExceptionType.ConsructorExpected, node.Token.Position);

                var constructorNode = node.Left;

                for (int i = 0; i < constructorNode.Children.Count - 1; ++i) {
                    var child = constructorNode.Children[i];
                    assignTypes(child, parent);
                    methodArgs.Add(child);
                }

                var type = constructorNode.Left;
                var clazz = searchComplexType(type.Token);
                var constructor = clazz.ResolveConstructor(type.Token, methodArgs) as Method;
                constructorNode.RelatedNamedData = constructor;

                int argc = constructorNode.Children.Count - 1;
                for (int i = 0; i < argc; ++i) {
                    var child = constructorNode.Children[i];
                    var parameter = constructor.VisibleParameters[argc - i - 1];

                    // Casting if not equal types
                    if (!parameter.Type.Equals(child.Type)) {
                        if (child.Token.IsConstant()) {
                            child.Type = parameter.Type;
                            child.Token.ConstType = (ConstantType)parameter.Type.Type;
                        }
                        else {
                            Node converter = new Node(new Token {
                                Type = TokenType.Operator,
                                //Operation = Operation.Cast,
                                Position = constructorNode.Children[i].Token.Position
                            });
                            converter.Type = parameter.Type;
                            converter.Left = child;
                            constructorNode.Children[i] = converter;
                        }
                    }
                }

                // Now newobj node has type (class type), all subnodes from class constructor call, and assigned constructor instance
                node.Type = clazz;
                node.Children = constructorNode.Children.GetRange(0, argc);
                node.RelatedNamedData = constructor;
            }
            else if (node.Token.IsOp(OperationType.NewArr)) {
                if (node.Children.Count != 1 || !node.Left.Token.IsOp(OperationType.ArrayGet))
                    InfoProvider.AddFatal("Array size specification in `new` statement expected", ExceptionType.ArraySpec, node.Token.Position);

                assignTypes(node.Left.Right, parent);

                node.Children = node.Left.Children;
                if (!(node.Left.Token is TypedToken))
                    InfoProvider.AddFatal("Typed token expected", ExceptionType.InternalError, node.Token.Position);

                node.Type = (node.Left.Token as TypedToken).BoundType;
                //
                //IType typeToCheck;
                //if (type.Dimensions > 0)
                //{
                //    if (type.Type != TypeInfoKind.Complex)
                //        typeToCheck = typeTable.AddArray(type.InnerName, type.Dimensions);
                //    else
                //        typeToCheck = searchType(type.InnerName);
                //    node.Type = typeTable.AddArray(typeToCheck, arrayType.Dimensions + 1);
                //}
                //else
                //{
                //    typeToCheck = type;
                //    node.Type = typeTable.AddArray(typeToCheck, 1);
                //}
                //
                //if (typeToCheck is ClassType clazz && !clazz.IsDefined && !searchType(clazz.Name))
                //        InfoProvider.AddFatal("Unknown type in `new array` operator", ExceptionType.IllegalType, node.Token.Position);
            }
            else if (node.Token.IsOp(OperationType.MemberAccess)) {
                // x.f() - x y . ()
                var owner = node.Left;
                var member = node.Right;

                assignTypes(owner, parent);

                var ownerClass = owner.Type as ClassType; // TODO: Check

                if (!member.Token.IsIdentifier())
                    InfoProvider.AddError("Identifier expected", ExceptionType.InvalidMemberAccess, member.Token.Position);

                if (ownerClass == null)
                    InfoProvider.AddFatal($"Addressing non-class entity of type `{owner.Type}`", ExceptionType.BadExpression, member.Token.Position);

                // Field, property
                if (paramList == null) {
                    // TODO: Encapsulation
                    var decl = ownerClass.FindDeclaration(member.Token);
                    if (decl is null)
                        InfoProvider.AddFatal($"Can't find field `{member.Token}`", ExceptionType.MemberNotFound, member.Token.Position);
                    member.Type = node.Type = decl.Type;
                    member.RelatedNamedData = node.RelatedNamedData = decl;
                    assignOperationType(node, node.Left, node.Right);
                }
                else // method
                {
                    // TODO: Encapsulation
                    var decl = ownerClass.ResolveMethod(member.Token, paramList);
                    if (decl is null)
                        InfoProvider.AddFatal($"Can't find method `{member.Token}`", ExceptionType.MemberNotFound, member.Token.Position);
                    member.Type = node.Type = decl.Type;
                    member.RelatedNamedData = node.RelatedNamedData = decl;
                    assignOperationType(node, node.Left, node.Right);
                }
            }
            else if (node.Token.IsOp()) {
                if (node.Children.Count == 1) {
                    assignTypes(node.Left, parent);
                    node.IsConst = node.Left.IsConst;
                    node.Type = node.Left.Type;
                    assignOperationType(node, node.Left);

                    if (node.Left.Token.Type == TokenType.Identifier && node.Left.RelatedNamedData is Variable lValueLocal)
                        lValueLocal.IsUsed = true;
                }
                else if (node.Children.Count == 2) {
                    assignTypes(node.Right, parent);
                    assignTypes(node.Left, parent);
                    node.IsConst = node.Left.IsConst && node.Right.IsConst;

                    if (node.Token.IsOp(OperationType.Assign) && node.Left.Type is ImplicitType) {
                        node.Left.Type = node.Left.RelatedNamedData.Type = node.Right.Type;
                    }

                    assignOperationType(node, node.Left, node.Right);

                    if (node.Left.Token.Type == TokenType.Identifier && node.Token.IsOp(OperationType.Assign) && node.Left.RelatedNamedData is Variable lValueLocal)
                        lValueLocal.IsAssigned = true;
                    if (node.Right.Token.Type == TokenType.Identifier && node.Right.RelatedNamedData is Variable rValueLocal)
                        rValueLocal.IsUsed = true;

                }
                else // WTF. Can't be
                    InfoProvider.AddError("Too many childrens in operator", ExceptionType.InternalError, node.Token.Position);
            }
            else if (node.Token.IsConstant()) {
                node.IsConst = true;
                //if(node.Token.IsInteger())
                //    node.Type = new PlainType((DataTypes)node.Token.GetMinimalIntType());
                //else
                node.Type = typeTable.AddPlain((DataTypes)node.Token.ConstType);
            }
            else if (node.Token.IsIdentifier()) {
                var local = parent.FindDeclaration(node.Token);
                if (local != null) {
                    node.RelatedNamedData = local;
                    node.Type = local.Type;

                    if (local is Field fld) {
                        Console.WriteLine($"Field `{node.Token}` have to be thised here ${node.Token.Position.Line}");
                        insertThis(node, parent.MethodContext);
                    }
                }
                else if (paramList != null) {
                    var method = parent.ClassContext.ResolveMethod(node.Token, paramList);
                    node.Type = method.Type;
                    node.RelatedNamedData = method;

                    Console.WriteLine($"Method `{node.Token}([...])` have to be thised here ${node.Token.Position.Line}");
                    insertThis(node, parent.MethodContext);
                }
                else
                    InfoProvider.AddFatal($"Can't resolve identifier {node.Token}", ExceptionType.UndeclaredIdentifier, node.Token.Position);
            }
        }

        private void insertThis(Node node, Method method) {
            Node element = new Node(new Token() {
                Representation = node.Token.Representation,
                Type = node.Token.Type,
            }) {
                RelatedNamedData = node.RelatedNamedData,
                Type = node.Type,
            };

            Node thisNode = new Node(new Token() {
                Representation = THIS,
                Type = TokenType.Identifier,
            }) {
                RelatedNamedData = method.Parameters[0],
                Type = method.Class,
            };

            node.Token.Type = TokenType.Operator;
            node.Token.Operation = Operation.From(MEMBER);
            node.Token.Representation = MEMBER;
            node.Left = thisNode;
            node.Right = element;
            //node.RelatedNamedData = null;
        }

        private void assignOperationType(Node operationNode, Node operand) {
            var operation = operationNode.Token.Operation;
            int typeIndex = (int)operand.Type.Type;

            IType result = null;
            DataTypes resultType = DataTypes.Null;

            if (TypeMatrices.OperationVectorLUT.ContainsKey(operation.Type)) {
                var typeVector = TypeMatrices.OperationVectorLUT[operation.Type];
                resultType = typeVector[typeIndex];
                result = operand.Type;
            }
            else {
                InfoProvider.AddFatal($"Operator {operation.View} can't be resolved", ExceptionType.InternalError, operationNode.Token.Position);
            }
            operationNode.Type = result;
        }

        private void assignOperationType(Node operationNode, Node left, Node right) {
            var operation = operationNode.Token.Operation;

            int leftTypeIndex = (int)left.Type.Type;
            int rightTypeIndex = (int)right.Type.Type;

            IType result = null;

            DataTypes resultType = DataTypes.Null;

            if (TypeMatrices.OperationMatrixLUT.ContainsKey(operation.Type)) {
                var typeMatrix = TypeMatrices.OperationMatrixLUT[operation.Type];
                resultType = typeMatrix[leftTypeIndex, rightTypeIndex];

                // TODO: Specify types directly
                if (resultType != DataTypes.Null && !operation.Is(OperationType.ArrayGet, OperationType.MemberAccess)) {
                    if (leftTypeIndex != rightTypeIndex)
                        performCast(operationNode);
                    result = typeTable.AddPlain(resultType);
                }
                else if (operation.Is(OperationType.MemberAccess)) {
                    result = right.Type;
                }

                if (resultType == DataTypes.Null && operation.Is(OperationType.Assign) && right.Token.IsConstant()) {
                    if (constantTypeFits(left.Type.Type, right.Token)) {
                        // FIXME: Possible bug
                        //right.Type = left.Type;
                        //right.Token.ConstType = (ConstantType)left.Type.Type;
                        left.Type = right.Type;
                        left.Token.ConstType = (ConstantType)right.Type.Type;
                        result = right.Type;
                    }
                }
            }
            else if (operation.Type == OperationType.ArrayGet) {
                if (left.Type is ArrayType array) {
                    if (!TypesHelper.IsIntegerType(right.Type.Type))
                        InfoProvider.AddFatal($"Array index type must be integer. Now `{right.Type.ToString()}`", ExceptionType.IllegalType, operationNode.Token.Position);
                    result = array.GetElementType(typeTable);
                    resultType = result.Type;
                }
                InfoProvider.AddFatal($"Indexable type must be an array. Now `{left.Type.ToString()}`", ExceptionType.IllegalType, operationNode.Token.Position);
            }
            else {
                InfoProvider.AddFatal($"Operator {operation.View} can't be resolved", ExceptionType.InternalError, operationNode.Token.Position);
            }

            if (result == null)
                InfoProvider.AddFatal($"Unacceptable operands type combination in operator `{operation.View}` - ({left.Type.ToString()}, {right.Type.ToString()})",
                                     ExceptionType.IllegalType, operationNode.Token.Position);

            operationNode.Type = result;
        }
        */
        private void performCast(Node operationNode) {
            var left = operationNode.Left;
            var right = operationNode.Right;
            int leftTypeIndex = (int)left.Type.Type;
            int rightTypeIndex = (int)right.Type.Type;
            Node castingNode;

            var hightestType = TypeMatrices.ImplicitCastMatrix[leftTypeIndex, rightTypeIndex];
            if (left.Type.Type == hightestType) {
                if (right.Token.IsConstant()) {
                    right.Type = left.Type;
                    right.Token.ConstType = (ConstantType)left.Type.Type;
                }
                else {
                    // Insert type casting node to right argument
                    castingNode = createCastingNode(right, left); //createCasingNode(from, to)
                    castingNode.Left = right;
                    operationNode.Right = castingNode;
                }
            }
            else {
                if (right.Token.IsConstant()) {
                    left.Type = right.Type;
                    left.Token.ConstType = (ConstantType)right.Type.Type;
                }
                else {
                    // Insert type casting node to left argument
                    castingNode = createCastingNode(left, right); //createCasingNode(from, to)
                    castingNode.Left = left;
                    operationNode.Left = castingNode;
                }
            }
        }

        private bool constantTypeFits(DataTypes desiredType, Token constant) {
            if (!TypesHelper.IsNumericType(desiredType))
                return false;
            return constant.IsInRangeOf((ConstantType)desiredType);
        }

        /// <summary>
        /// Folds constants in typed syntaxt tree. 
        /// Each tree node must have type assigned. 
        /// All children of each operation node must have identical types
        /// </summary>
        /// <returns></returns>
        /// <param name="argument">Typed syntax tree or sub-tree</param>
        /*public static Token FoldConstants(Node argument) {
            // TODO: Finish
            if (!argument.IsConst)
                InfoProvider.AddFatal("Trying to fold non-constant node", ExceptionType.InternalError, argument.Token.Position);
            if (!argument.Token.IsOp())
                return argument.Token;

            var (type, val) = foldStep(argument);

            return new Token() {
                ConstType = (ConstantType)type,
                Representation = val.ToString(),
                Position = argument.Token.Position,
                Type = TokenType.Constant,
            };
        }

        private static (DataTypes, object) foldStep(Node stepRoot) {
            // TODO: Finish
            if (!stepRoot.Token.IsOp())
                return ((DataTypes)stepRoot.Token.ConstType, stepRoot.Token.GetValue()); // (stepRoot.Token.DetectType(), stepRoot.Token.GetValue());

            DataTypes type = DataTypes.Null;
            object operand1, operand2;
            object result = null;

            switch (stepRoot.Token.Operation.Type) {
                case OperationType.UnaryPlus: // Useless operation
                    (type, operand1) = foldStep(stepRoot.Left);
                    switch (type) {
                        case DataTypes.Char:
                            result = +(char)operand1;
                            break;
                        case DataTypes.I8:
                            result = +(sbyte)operand1;
                            break;
                        case DataTypes.UI8:
                            result = +(byte)operand1;
                            break;
                        case DataTypes.I16:
                            result = +(short)operand1;
                            break;
                        case DataTypes.UI16:
                            result = +(ushort)operand1;
                            break;
                        case DataTypes.I32:
                            result = +(int)operand1;
                            break;
                        case DataTypes.UI32:
                            result = +(uint)operand1;
                            break;
                        case DataTypes.I64:
                            result = +(long)operand1;
                            break;
                        case DataTypes.UI64:
                            result = +(ulong)operand1;
                            break;
                        case DataTypes.Double:
                            result = +(double)operand1;
                            break;
                    }
                    break;
                case OperationType.UnaryMinus:
                    (type, operand1) = foldStep(stepRoot.Left);
                    switch (type) {
                        case DataTypes.Char:
                            result = -(char)operand1;
                            break;
                        case DataTypes.I8:
                            result = -(sbyte)operand1;
                            break;
                        case DataTypes.UI8:
                            result = -(byte)operand1;
                            break;
                        case DataTypes.I16:
                            result = -(short)operand1;
                            break;
                        case DataTypes.UI16:
                            result = -(ushort)operand1;
                            break;
                        case DataTypes.I32:
                            result = -(int)operand1;
                            break;
                        case DataTypes.UI32:
                            result = -(uint)operand1;
                            break;
                        case DataTypes.I64:
                            result = -(long)operand1;
                            break;
                        case DataTypes.UI64:
                            result = -(long)(ulong)operand1;
                            InfoProvider.AddWarning("Attempt to negate unsigned long constant. Can cause overflow", ExceptionType.OverflowWarning, stepRoot.Token.Position);
                            break;
                        case DataTypes.Double:
                            result = -(double)operand1;
                            break;
                    }
                    break;
                case OperationType.Add:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 + (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 + (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 + (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 + (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 + (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 + (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 + (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 + (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 + (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 + (double)operand2;
                            break;
                        case DataTypes.String:
                            result = (string)operand1 + (string)operand2;
                            break;
                    }
                    break;
                case OperationType.Sub:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 - (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 - (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 - (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 - (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 - (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 - (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 - (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 - (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 - (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 - (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Mul:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 * (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 * (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 * (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 * (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 * (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 * (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 * (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 * (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 * (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 * (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Div:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 / (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 / (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 / (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 / (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 / (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 / (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 / (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 / (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 / (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 / (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Mod:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 % (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 % (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 % (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 % (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 % (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 % (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 % (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 % (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 % (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 % (double)operand2;
                            break;
                    }
                    break;
                case OperationType.BinOr:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 | (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 | (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 | (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 | (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 | (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 | (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 | (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 | (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 | (ulong)operand2;
                            break;
                    }
                    break;
                case OperationType.BinAnd:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 & (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 & (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 & (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 & (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 & (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 & (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 & (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 & (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 & (ulong)operand2;
                            break;
                    }
                    break;
                case OperationType.Xor:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 ^ (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 ^ (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 ^ (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 ^ (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 ^ (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 ^ (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 ^ (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 ^ (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 ^ (ulong)operand2;
                            break;
                    }
                    break;
                case OperationType.Inv:
                    (type, operand1) = foldStep(stepRoot.Left);
                    switch (type) {
                        case DataTypes.Char:
                            result = ~(char)operand1;
                            break;
                        case DataTypes.I8:
                            result = ~(sbyte)operand1;
                            break;
                        case DataTypes.UI8:
                            result = ~(byte)operand1;
                            break;
                        case DataTypes.I16:
                            result = ~(short)operand1;
                            break;
                        case DataTypes.UI16:
                            result = ~(ushort)operand1;
                            break;
                        case DataTypes.I32:
                            result = ~(int)operand1;
                            break;
                        case DataTypes.UI32:
                            result = ~(uint)operand1;
                            break;
                        case DataTypes.I64:
                            result = ~(long)operand1;
                            break;
                        case DataTypes.UI64:
                            result = ~(ulong)operand1;
                            break;
                    }
                    break;
                case OperationType.ShiftLeft:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 << (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 << (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 << (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 << (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 << (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 << (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 * (uint)Math.Pow(2, (uint)operand2);
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 * (long)Math.Pow(2, (long)operand2);
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 * (ulong)Math.Pow(2, (ulong)operand2);
                            break;
                    }
                    break;
                case OperationType.ShiftRight:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 >> (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 >> (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 >> (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 >> (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 >> (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 >> (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 / (uint)Math.Pow(2, (uint)operand2);
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 / (long)Math.Pow(2, (long)operand2);
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 / (ulong)Math.Pow(2, (ulong)operand2);
                            break;
                    }
                    break;
                case OperationType.Not:
                    (type, operand1) = foldStep(stepRoot.Left);
                    switch (type) {
                        case DataTypes.Bool:
                            result = !(bool)operand1;
                            break;
                    }
                    break;
                case OperationType.And:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Bool:
                            result = (bool)operand1 && (bool)operand2;
                            break;
                    }
                    break;
                case OperationType.Or:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Bool:
                            result = (bool)operand1 || (bool)operand2;
                            break;
                    }
                    break;
                case OperationType.Equals:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 == (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 == (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 == (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 == (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 == (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 == (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 == (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 == (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 == (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 == (double)operand2;
                            break;
                        case DataTypes.Bool:
                            result = (bool)operand1 == (bool)operand2;
                            break;
                        case DataTypes.String:
                            result = (string)operand1 == (string)operand2;
                            break;
                    }
                    break;
                case OperationType.NotEquals:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 != (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 != (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 != (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 != (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 != (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 != (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 != (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 != (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 != (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 != (double)operand2;
                            break;
                        case DataTypes.Bool:
                            result = (bool)operand1 != (bool)operand2;
                            break;
                        case DataTypes.String:
                            result = (string)operand1 != (string)operand2;
                            break;
                    }
                    break;
                case OperationType.GreaterEquals:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 >= (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 >= (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 >= (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 >= (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 >= (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 >= (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 >= (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 >= (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 >= (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 >= (double)operand2;
                            break;
                    }
                    break;
                case OperationType.LowerEquals:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 <= (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 <= (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 <= (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 <= (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 <= (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 <= (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 <= (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 <= (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 <= (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 <= (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Greater:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 > (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 > (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 > (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 > (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 > (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 > (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 > (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 > (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 > (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 > (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Lower:
                    (type, operand1) = foldStep(stepRoot.Left);
                    (_, operand2) = foldStep(stepRoot.Right);
                    switch (type) {
                        case DataTypes.Char:
                            result = (char)operand1 < (char)operand2;
                            break;
                        case DataTypes.I8:
                            result = (sbyte)operand1 < (sbyte)operand2;
                            break;
                        case DataTypes.UI8:
                            result = (byte)operand1 < (byte)operand2;
                            break;
                        case DataTypes.I16:
                            result = (short)operand1 < (short)operand2;
                            break;
                        case DataTypes.UI16:
                            result = (ushort)operand1 < (ushort)operand2;
                            break;
                        case DataTypes.I32:
                            result = (int)operand1 < (int)operand2;
                            break;
                        case DataTypes.UI32:
                            result = (uint)operand1 < (uint)operand2;
                            break;
                        case DataTypes.I64:
                            result = (long)operand1 < (long)operand2;
                            break;
                        case DataTypes.UI64:
                            result = (ulong)operand1 < (ulong)operand2;
                            break;
                        case DataTypes.Double:
                            result = (double)operand1 < (double)operand2;
                            break;
                    }
                    break;
                case OperationType.Cast:
                    InfoProvider.AddFatal("Not implemented yet", ExceptionType.NotImplemented, stepRoot.Token.Position);
                    break;
            }
            return (type, result);
        }*/

        private Node createCastingNode(Node from, Node to) {
            return createCastingNode(from, to.Type);
        }

        private Node createCastingNode(Node from, IType to) {
            //var node = new Node(new Token { Type = TokenType.Operator, Operation = Operation.Cast, Position = from.Token.Position });
            //node.Type = to;
            //return node;
            return null;
        }

        private Node tryCreateImplicitCast(Node node, IType toType) {
            var resultingType = TypeMatrices.ImplicitCastMatrix[(int)toType.Type, (int)node.Type.Type];
            if (resultingType == DataTypes.Null)
                return null;
            return createCastingNode(node, toType);
        }

        private void compileFile(string src) {
            foreach (var clazz in classList) {
                Console.WriteLine("Class `{0}`", clazz.Name);
                Console.WriteLine("\tFields:");
                foreach (var field in clazz.SymbolTable.Fields)
                    Console.WriteLine("\t\t{0}, {1} `{2}` of type `{3}`", field.Modifiers, field.AccessModifier, field.Name, field.Type.ToString());
                Console.WriteLine("\tProperties:");
                foreach (var prop in clazz.SymbolTable.Properties)
                    Console.WriteLine("\t\t{0}, {1}, `{2}` of type `{3}`", prop.Modifiers, prop.AccessModifier, prop.Name, prop.Type.ToString());
                Console.WriteLine("\tMethods:");
                foreach (var method in clazz.SymbolTable.Methods)
                    Console.WriteLine("\t\t{0}, {1} `{2}` of type `{3}` with params `{4}`",
                                      method.Modifiers, method.AccessModifier, method.Name, method.Type, method.Parameters.ToString());
            }
            InfoProvider.Print();
        }

        private bool isRegisteredType(string type) {
            if (TypesHelper.IsPlainType(type, true))
                return true;
            if (type == VAR)
                return true;
            return classList.Exists(c => c.Name == type);
        }

        /// <summary>
        /// Determines if one type can be implicitly casted to another
        /// It can be in two situations:
        ///     1. Source type is derived from target type
        ///     2. Source type is integer and target type is also integer but with highter range
        /// </summary>
        /// <returns><c>true</c>, if implicit cast is acceptable, <c>false</c> otherwise.</returns>
        /// <param name="fromType">Source type (from what we cast)</param>
        /// <param name="toType">Target type (to what we cast)</param>
        public static bool CanCastType(IType fromType, IType toType) {
            if (fromType is ClassType fromClass && toType is ClassType toClass)
                return fromClass.DerivatesFrom(toClass);
            if (fromType is PlainType fromPlain && toType is PlainType toPlain)
                return fromPlain.CanCastTo(toPlain);
            return false;
        }

        private ClassType searchComplexType(string name) {
            var type = typeTable.FindComplexType(name);

            // Search in current module
            if (type == null) {
                type = classList.FirstOrDefault(c => c.Name == name);
                if (type != null)
                    typeTable.AddClass(type);
            }

            // Search in external modules
            if (type == null) {
                // TODO: Add search in external modules
            }

            return type;
        }

        private IType searchType(TypeInfo typeInfo) {
            IType type = null;
            if (typeInfo.Kind == TypeInfoKind.Complex) {
                type = searchComplexType(typeInfo.InnerName);
                if (type == null)
                    return null;
            }
            else if (typeInfo.Kind == TypeInfoKind.Implicit)
                return new ImplicitType();
            else // Plain, not array
                type = typeTable.AddPlain(typeInfo.InnerName);

            if (typeInfo.Dimensions > 0) {
                type = typeTable.AddArray(type, typeInfo.Dimensions);
            }

            return type;
        }

        private IType searchOrPredefineType(TypeInfo typeInfo) {
            IType type = null;
            if (typeInfo.Kind == TypeInfoKind.Complex)
                type = searchComplexType(typeInfo.InnerName);

            if (type == null) {
                if (typeInfo.Kind == TypeInfoKind.Complex)
                    type = typeTable.AddClass(typeInfo.InnerName);
                else
                    type = typeTable.AddPlain(typeInfo.InnerName);
            }

            if (typeInfo.Dimensions > 0) {
                type = typeTable.AddArray(type, typeInfo.Dimensions);
            }

            return type;
        }
    }
}

