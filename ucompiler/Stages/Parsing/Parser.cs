using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Tokenization;
using static Compiler.Stages.Tokenization.Alphabet;
using Compiler;
using Compiler.Stages.Parsing;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Parsing.Statements;
using ucompiler.Logger;

namespace Compiler.Stages.Parsing
{
    public class Parser : ICompilationStage
    {

        public void Process(CompilerContext context)
        {
            if (!context.HasState<IEnumerable<ITokenStream>>())
            {
                // TODO: Add source position "nowhere"
                InfoProvider.AddFatal("No token streams to parse", ExceptionType.InternalError, null);
            }

            var streams = context.GetState<IEnumerable<ITokenStream>>();
            List<FileNode> fileNodes = [];
            foreach (var stream in streams)
                fileNodes.Add(ParseGlobalScope(stream));

            context.SetState<IEnumerable<FileNode>>(fileNodes);
        }


        private FileNode ParseGlobalScope(ITokenStream tokenStream)
        {
            // FIXME: Only for testing
            //TokenStream gStream = new ITokenStream(File.ReadAllText(src), src);
            //TokenStream gStream = new ITokenStream(src, "<testing>");
            FileNode fileNode = new()
            {
                Source = tokenStream.SourceHolder
            };

            while (!tokenStream.Next().IsEof())
            {
                // On most top level we have only attributres, classes and imports
                Token token = tokenStream.Current;
                switch (token)
                {
                    //case ATTR:
                    //    ParseAttribute(tokenStream);
                    //    break;
                    case IMPORT:
                        InfoProvider.AddFatal("Imports are not supported now", ExceptionType.UnexpectedToken, tokenStream.Current.Position);
                        ParseImport(tokenStream.Skip());
                        break;
                    case PUBLIC:
                    case PRIVATE:
                    case CLASS:
                        fileNode.Children.Add(ParseClass(tokenStream.Skip(), AccessModifier.Private));
                        break;
                    default:
                        break;
                }
            }

            return fileNode;
        }

        private void ParseImport(ITokenStream stream)
        {
            throw new NotImplementedException();
        }

        private ClassEntity ParseClass(ITokenStream stream, AccessModifier classScope)
        {
            Token className = stream.GetIdentifier();

            //ClassEntity classEntity = SearchComplexType(className);

            //if (classEntity is null)
            //{
            ClassEntity classEntity = new(className)
            {
                IsDefined = true,
                DeclarationPosition = stream.Current.Position,
                Scope = classScope,
                //AttributeList = boundAttributeList
            };
            //}
            //else if (classEntity.IsDefined)
            //{
            //    InfoProvider.AddError($"Class with name `{className}` already defined here `{classEntity.DeclarationPosition}`",
            //                          ExceptionType.ClassRedefinition, stream.Current.Position);
            //}
            //else
            //{
            //    classEntity.IsDefined = true;
            //}

            //boundAttributeList.Clear();

            // TODO: Inheritance here

            ParseClassBody(stream.Skip(), classEntity);
            return classEntity;
        }

        // private ClassEntity SearchComplexType(string name)
        // {
        //     var type = typeTable.FindComplexType(name);

        //     // Search in current module
        //     if (type is null)
        //     {
        //         type = classList.FirstOrDefault(c => c.Name == name);
        //         if (type is not null)
        //         {
        //             typeTable.AddClass(type);
        //         }
        //     }

        //     // Search in external modules
        //     if (type is null)
        //     {
        //         // TODO: Add search in external modules
        //     }

        //     return type;
        // }

        private void ParseClassBody(ITokenStream stream, ClassEntity clazz)
        {
            stream.Check(BLOCK_O, TokenType.Delimiter, ExceptionType.Brace);
            stream.Skip();

            while (!stream.Is(BLOCK_C, TokenType.Delimiter))
            {
                ClassMemberEntity entity = ReadClassEntity(clazz, stream);
                Token typeName = stream.GetIdentifier();

                stream.Skip();

                IClassElement ParsedClassEntity;

                if (stream.Is(PAR_O, TokenType.Delimiter))
                {
                    // Ctor
                    entity.Name = typeName;
                    ParsedClassEntity = ParseConstructor(entity, stream);
                }
                else
                {
                    stream.PushBack();

                    // Field or Prop or Method
                    entity.TypeInfo = ParseType(stream);
                    entity.Name = stream.Current;
                    ParsedClassEntity = ParseFieldOrPropertyOrMethod(entity, stream);
                }

                clazz.AddEntity(ParsedClassEntity);
            }
        }

        private IClassElement ParseFieldOrPropertyOrMethod(ClassMemberEntity entry, ITokenStream stream)
        {
            stream.Skip();

            if (stream.Is(ASSIGN, TokenType.Operator) || stream.Is(SEMICOLON, TokenType.Semicolon))
            {
                // Field
                return ParseField(entry, stream);
            }
            else if (stream.Is(BLOCK_O, TokenType.Delimiter))
            {
                // Property
                return ParseProperty(entry, stream);

            }
            else if (stream.Is(PAR_O, TokenType.Delimiter))
            {
                // Method
                return ParseMethod(entry, stream);
            }

            InfoProvider.AddError("Class entity expected", ExceptionType.UnexpectedToken, stream.Current.Position);
            return null;
        }

        private Field ParseField(ClassMemberEntity entity, ITokenStream stream)
        {
            if (entity.EntityModifiers.HasFlag(ClassEntityModifiers.Native))
            {
                InfoProvider.AddError("Fields can't be native", ExceptionType.IllegalModifier, stream.Current.Position);
            }
            if (stream.Is(SEMICOLON) && entity.EntityModifiers.HasFlag(ClassEntityModifiers.Const))
            {
                InfoProvider.AddError("Const field must be initialized immediately", ExceptionType.UninitedConstant, stream.Current.Position);
            }

            Field field = entity.Create<Field>();

            if (stream.Is(ASSIGN))
            {
                field.InitExpression = ParseExpression(stream.Skip());
                stream.Check(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
                stream.Skip();
            }
            else
            {
                stream.Skip();
            }
            return field;
        }

        private Property ParseProperty(ClassMemberEntity entity, ITokenStream stream)
        {
            Property property = entity.Create<Property>();

            // Readonly property (starts with '->')
            if (stream.Is(SHORT_FUNC_DECL))
            {
                // Short readonly properties must contain expression, not block
                property.Getter = entity.Create<Method>();
                property.Getter.Scope.Expressions.Add(ParseExpression(stream));
            }
            else if (stream.Is(BLOCK_O))
            {
                while (!stream.IsEof)
                {
                    if (stream.Next() == GETTER_DECL)
                    {
                        if (property.Getter is not null)
                        {
                            InfoProvider.AddError("Getter for this property already exists", ExceptionType.MultipleGetters, stream.Current.Position);
                        }

                        property.Getter = ParsePropertyFunction(entity, stream);
                    }
                    else if (stream.Is(SETTER_DECL))
                    {
                        if (property.Setter is not null)
                        {
                            InfoProvider.AddError("Setter for this property already exists", ExceptionType.MultipleSetters, stream.Current.Position);
                        }

                        property.Setter = ParsePropertyFunction(entity, stream);
                    }
                    else if (stream.Is(BLOCK_C))
                    {
                        break;
                    }
                    else
                    {
                        InfoProvider.AddError("Unexpected symbol", ExceptionType.UnexpectedToken, stream.Current.Position);
                    }
                    // TODO: Reporting illegal token
                }
            }
            return property;
        }

        private Method ParsePropertyFunction(ClassMemberEntity entity, ITokenStream stream)
        {
            Method function = entity.Create<Method>();
            function.DeclarationForm = DeclarationForm.Short;

            if (stream.Next() == BLOCK_O)
            {
                ParseBlock(function.Scope, stream.Skip(), reuseScope: true);
            }
            else
            {
                function.Scope.Expressions.Add(ParseExpression(stream));
            }

            return function;
        }

        private Method ParseConstructor(ClassMemberEntity entitiy, ITokenStream stream)
        {
            Constructor ctor = entitiy.Create<Constructor>();
            ctor.Parameters = ParseParameterList(stream);
            stream.CheckNext(BLOCK_O, TokenType.Delimiter, ExceptionType.UnexpectedToken);

            ParseBlock(ctor.Scope, stream, reuseScope: true);

            return ctor;
        }

        private Method ParseMethod(ClassMemberEntity entity, ITokenStream stream)
        {
            Method method = entity.Create<Method>();

            method.Parameters = ParseParameterList(stream);

            if (stream.Next() == SHORT_FUNC_DECL)
            {
                method.DeclarationForm = DeclarationForm.Short;
                // Saving method start token (points after '->' symbol)

                method.Scope.Expressions.Add(ParseExpression(stream.Skip()));
            }
            else if (stream.Is(BLOCK_O))
            {
                method.DeclarationForm = DeclarationForm.Full;
                // Saving method start token (points on '{' symbol)

                ParseBlock(method.Scope, stream, reuseScope: true);
            }
            else
            {
                if (stream.Is(SEMICOLON) && entity.EntityModifiers.HasFlag(ClassEntityModifiers.Static | ClassEntityModifiers.Native))
                    stream.Skip();
                else
                    InfoProvider.AddError("Unexpected symbol", ExceptionType.UnexpectedToken, stream.Current.Position);
            }

            return method;
        }

        private static ParameterList ParseParameterList(ITokenStream stream)
        {
            ParameterList list = new();

            while (!stream.IsNext(PAR_C))
            {
                TypeInfo type = ParseType(stream);
                Token name = stream.GetIdentifier();

                list.Add(new Parameter(stream.Current.Position, type, name));

                if (!stream.Next().IsOneOf(PAR_C, COMMA))
                {
                    InfoProvider.AddError("Unexpected token in method argument list", ExceptionType.UnexpectedToken, stream.Current.Position);
                }
                if (stream.Is(PAR_C, TokenType.Delimiter))
                    break;
            }

            return list;
        }

        private static ClassMemberEntity ReadClassEntity(ClassEntity clazz, ITokenStream stream)
        {
            ClassMemberEntity entity = new()
            {
                AccessModifier = ReadAccessModifier(stream),
                DeclarationPosition = stream.Current.Position,
                Class = clazz
            };
            entity.EntityModifiers |= ReadStatic(stream) | ReadConst(stream) | ReadNative(stream) /*| readOverride()*/ ;

            //boundAttributeList.Clear();

            return entity;
        }

        private static AccessModifier ReadAccessModifier(ITokenStream stream)
        {
            Token token = stream.Current;
            stream.Skip();

            AccessModifier modifier = AccessModifier.Private;
            switch (token.ToString())
            {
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
                    stream.PushBack();
                    break;
            }
            return modifier;
        }

        private static ClassEntityModifiers ReadStatic(ITokenStream stream)
        {
            Token token = stream.Current;
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == STATIC)
            {
                stream.Skip();
                modifiers |= ClassEntityModifiers.Static;
            }

            return modifiers;
        }

        private static ClassEntityModifiers ReadConst(ITokenStream stream)
        {
            Token token = stream.Current;
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == CONST)
            {
                stream.Skip();
                modifiers |= ClassEntityModifiers.Const;
            }

            return modifiers;
        }

        private static ClassEntityModifiers ReadNative(ITokenStream stream)
        {
            Token token = stream.Current;
            ClassEntityModifiers modifiers = ClassEntityModifiers.None;
            if (token == NATIVE)
            {
                stream.Skip();
                modifiers |= ClassEntityModifiers.Native;
            }

            return modifiers;
        }

        /// <summary>
        /// Parses a single statement within the provided <paramref name="parent"/> block and advances the token stream.
        /// </summary>
        /// <param name="parent">Owning block that supplies scope information for the statement.</param>
        /// <param name="stream">Token stream positioned at the first token of the statement.</param>
        /// <param name="allowEmptyExpression">True to permit empty expressions (e.g. loop bodies without statements).</param>
        /// <returns>The parsed statement expression, or <see cref="Expression.Empty"/> when an empty expression is allowed.</returns>
        private IExpression ParseStatement(CodeBlock parent, ITokenStream stream, bool allowEmptyExpression = false)
        {
            Token entryToken = stream.Current;

            if (!(entryToken.IsIdentifier() || entryToken.IsSemicolon() || entryToken.IsOp() || entryToken.IsOneOf(TokenType.Delimiter, BLOCK_C)))
            {
                InfoProvider.AddError("Identifier, control keyword, type or block expected", ExceptionType.IllegalToken, stream.Current.Position);
            }

            IExpression expression = null;

            switch (entryToken.Representation)
            {
                case IF:
                    expression = ParseIfBlock(parent, stream);
                    break;
                case FOR:
                    expression = ParseFor(parent, stream);
                    break;
                case WHILE:
                    expression = ParseWhile(parent, stream);
                    break;
                case DO:
                    expression = ParseDoWhile(parent, stream);
                    break;
                case BREAK:
                    expression = ParseBreak(stream);
                    break;
                case CONTINUE:
                    expression = ParseContinue(stream);
                    break;
                case SWITCH:
                    throw new InternalException("Unimplemented yet");
                case FOREACH:
                    throw new InternalException("Unimplemented yet");
                case VAR:
                case VAL:
                    expression = ParseDeclaration(parent, stream);
                    break;
                case RETURN:
                    // TODO: Andrew Senko: Add control flow control (lol)
                    expression = ParseReturn(parent, stream);
                    break;
                case BLOCK_O:
                    expression = ParseBlock(parent, stream);
                    break;
                case BLOCK_C:
                    stream.Skip();
                    InfoProvider.AddError("Unbound block closure `}`", ExceptionType.UnboundBlockClosure, stream.Current.Position);
                    break;
                case ELSE:
                    InfoProvider.AddError("Unbound `else` statement", ExceptionType.UnboundElse, stream.Current.Position);
                    break;
                case CASE:
                    InfoProvider.AddError("Unbound `case` statement", ExceptionType.UnboundCase, stream.Current.Position);
                    break;
                case DEFATULT:
                    InfoProvider.AddError("Unbound `default` statement", ExceptionType.UnboundDefault, stream.Current.Position);
                    break;
                default:
                    if (stream.Is(SEMICOLON, TokenType.Semicolon))
                    {
                        if (!allowEmptyExpression)
                        {
                            InfoProvider.AddWarning("Unbound semicolon found", ExceptionType.UnboundSemicolon, stream.Current.Position);
                            stream.Skip();
                            break;
                        }
                        else
                        {
                            return Expression.Empty;
                        }
                    }
                    else
                    {
                        expression = ParseExpression(stream);
                        stream.Check(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
                        stream.Skip();
                    }
                    break;
            }

            return expression;
        }

        /// <summary>
        /// Parses a delimited code block, consuming statements until the corresponding closing brace is reached.
        /// </summary>
        /// <param name="parent">Owning block providing scope for the statements inside the block.</param>
        /// <param name="stream">Token stream positioned at the opening brace of the block.</param>
        /// <param name="reuseScope">True to reuse the parent scope instead of creating a new block scope.</param>
        /// <returns>The parsed <see cref="CodeBlock"/> containing zero or more statements.</returns>
        private CodeBlock ParseBlock(CodeBlock parent, ITokenStream stream, bool reuseScope = false)
        {
            CodeBlock block = reuseScope ? parent : new(stream.Current.Position, parent);
            stream.Skip();

            while (!stream.IsEof)
            {
                if (stream.Is(BLOCK_C, TokenType.Delimiter))
                {
                    stream.Skip();
                    break;
                }

                IExpression expression = ParseStatement(block, stream);

                if (expression is not null)
                    block.Expressions.Add(expression);
            }

            return block;
        }

        private IExpression ParseBlockOrStatement(CodeBlock parent, ITokenStream stream)
        {
            return stream switch
            {
                var s when s.Is(BLOCK_O, TokenType.Delimiter) => ParseBlock(parent, stream),
                var s when s.Is(BREAK) => ParseBreak(stream),
                var s when s.Is(CONTINUE) => ParseContinue(stream),
                _ => ParseStatement(parent, stream, true)
            };
        }

        private IExpression ParseIfBlock(CodeBlock parent, ITokenStream stream)
        {
            IfBlock ifBlock = new(stream.Current.Position, parent);
            //ifBlock.MasterIf = evalConditionalPart(parent, lStream);
            //evalIfTail(ifBlock, parent, lStream);

            ifBlock.ElsePart = ParseIf(ifBlock.ConditionBlockList, parent, stream);
            return ifBlock;
        }

        // TODO: Consider using more specific type in return
        private IExpression ParseIf(List<ConditionalPart> conditionBlockList, CodeBlock parent, ITokenStream stream)
        {
            ConditionalPart ifPart = new(stream.Current.Position);

            // Now token stream points on next token `if` (should be `(` token)
            if (!stream.IsNext(PAR_O, TokenType.Delimiter))
            {
                InfoProvider.AddError("`(` expected after `if` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, stream.Current.Position);
                stream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            Expression condition = ParseExpression(stream.Skip());

            stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
            stream.Skip();

            ifPart.Condition = condition;

            ifPart.Body = ParseBlockOrStatement(parent, stream);

            conditionBlockList.Add(ifPart);

            return stream.Is(ELSE)
                ? (stream.IsNext(IF)
                    ? ParseIf(conditionBlockList, parent, stream)
                    : ParseElse(parent, stream))
                : null;
        }

        private IExpression ParseElse(CodeBlock parent, ITokenStream stream)
        {
            return ParseBlockOrStatement(parent, stream);
        }

        private IExpression ParseFor(CodeBlock parent, ITokenStream stream)
        {
            For forStatement = new(stream.Current.Position, parent);

            // Now token stream points on next token `if` (should be `(` token)
            if (!stream.IsNext(PAR_O, TokenType.Delimiter))
            {
                InfoProvider.AddError("`(` expected after `for` keyword as a beginning of init statement", ExceptionType.MissingParenthesis, stream.Current.Position);
                stream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // for (<init>; <condition>; <increment>) <body>

            // <init>;
            if (stream.Next().IsOneOf(VAR, VAL))
                forStatement.InitExpression = ParseDeclaration(forStatement.Scope, stream);
            else
                forStatement.InitExpression = ParseExpression(stream);

            forStatement.Condition = ParseExpression(stream);

            //if (condition.ExpressionRoot.Type.Type != DataTypes.Bool)
            //    InfoProvider.AddError("Condition in `for` clause should have boolean type, but it does not", ExceptionType.IllegalType, position);

            forStatement.Iteration = ParseExpression(stream.Skip());

            stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);

            forStatement.Body = ParseBlockOrStatement(parent, stream.Skip());

            if (stream.Is(ELSE, TokenType.Identifier))
            {
                forStatement.ElsePart = ParseBlockOrStatement(parent, stream);
            }

            return forStatement;
        }

        private While ParseWhile(CodeBlock parent, ITokenStream stream)
        {
            While whileStatement = new(stream.Current.Position, parent);

            // Now token stream points on next token `if` (should be `(` token)
            if (!stream.IsNext(PAR_O, TokenType.Delimiter))
            {
                InfoProvider.AddError("`(` expected after `while` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, stream.Current.Position);
                stream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            whileStatement.Condition = ParseExpression(stream.Skip());

            stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);

            whileStatement.Body = ParseBlockOrStatement(parent, stream.Skip());

            if (stream.Is(ELSE, TokenType.Identifier))
            {
                whileStatement.ElsePart = ParseBlockOrStatement(parent, stream.Skip());
            }

            return whileStatement;
        }

        private DoWhile ParseDoWhile(CodeBlock parent, ITokenStream stream)
        {
            DoWhile doWhileStatement = new(stream.Current.Position, parent);

            stream.CheckNext(BLOCK_O, TokenType.Delimiter, ExceptionType.Brace);

            doWhileStatement.Body = ParseBlock(parent, stream);

            stream.CheckNext(WHILE, TokenType.Identifier, ExceptionType.KeywordExpected);

            // Now token stream points on next token `if` (should be `(` token)
            if (!stream.IsNext(PAR_O, TokenType.Delimiter))
            {
                InfoProvider.AddError("`(` expected after `while` keyword as a beginning of condition statement", ExceptionType.MissingParenthesis, stream.Current.Position);
                stream.PushBack(); // Doing rollback because that symbol might be a start of expression
            }

            // Pointing to start of the condition expression
            doWhileStatement.Condition = ParseExpression(stream.Skip());
            stream.Check(SEMICOLON, TokenType.Semicolon, ExceptionType.SemicolonExpected);
            stream.Skip();

            return doWhileStatement;
            // No `else` case for now. Sorry :(
            //lStream.Next();
            //if (lStream.IsNext(ELSE, TokenType.Identifier))
            //    whileStatement.ElsePart = evalBlockOrStatement(parent, lStream);
        }

        private Break ParseBreak(ITokenStream stream)
        {
            stream.CheckNext(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            stream.Skip();
            return new Break(stream.Current.Position);
        }

        private Continue ParseContinue(ITokenStream stream)
        {
            stream.CheckNext(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            stream.Skip();
            return new Continue(stream.Current.Position);
        }

        private Return ParseReturn(CodeBlock parent, ITokenStream stream)
        {
            Return returnStatement = new(stream.Current.Position, parent);

            if (!stream.IsNext(SEMICOLON, TokenType.Semicolon))
            {
                returnStatement.Expression = ParseExpression(stream);
            }

            stream.Check(SEMICOLON, TokenType.Semicolon, ExceptionType.Brace);
            stream.Skip();
            // TODO: Should check for semicolon?
            return returnStatement;
        }

        public IExpression ParseDeclaration(CodeBlock block, ITokenStream stream)
        {
            if (!stream.Current.IsOneOf(VAR, VAL))
            {
                InfoProvider.AddError("`var` or `val` expected in local variable declaration", ExceptionType.UnexpectedToken, stream.Current.Position);
            }

            Variable localVar = new(stream.Current.Position)
            {
                IsConst = stream.Is(VAL),
            };

            Expression initExpression = null;

            if (!stream.Next().IsIdentifier())
            {
                InfoProvider.AddError("Identifier expected in variable declaration", ExceptionType.IdentifierExpected, stream.Current.Position);
            }

            localVar.Name = stream.Current;

            if (stream.IsNext(COLON))
            {
                localVar.TypeInfo = ParseType(stream.Skip());
            }

            if (stream.Current.IsOperator(OperationType.Assign))
            {
                initExpression = ParseExpression(stream.Skip());
            }
            stream.Check(SEMICOLON, TokenType.Semicolon, ExceptionType.SemicolonExpected);
            stream.Skip();
            //block.Locals.Add(localVar);
            return new VariableDeclaration(stream.Current.Position, localVar, initExpression);
        }

        public Expression ParseExpression(ITokenStream stream)
        {
            Expression expression = new(ParseAssignment(stream), stream.Current.Position);
            //stream.Skip();
            return expression;
        }

        public IExpressionNode ParseAssignment(ITokenStream stream)
        {
            IExpressionNode childOp = ParseOr(stream);

            BinaryOperation op = null;
            if (stream.Current.IsOneOf(TokenType.Operator, ASSIGN, ADD_ASSIGN, SUB_ASSIGN, MUL_ASSIGN, DIV_ASSIGN,
                MOD_ASSIGN, AND_ASSIGN, OR_ASSIGN, XOR_ASSIGN, SHL_ASSIGN, SHR_ASSIGN))
            {

                op = OperationBase.From(stream.Current) as BinaryOperation;
                op.Left = childOp;
                op.Right = ParseAssignment(stream.Skip());
            }

            return op ?? childOp;
        }

        public static IExpressionNode ParseBinaryOperation(ITokenStream stream, Func<ITokenStream, IExpressionNode> nextOperation, params string[] expectedOperators)
        {
            IExpressionNode childOp = nextOperation(stream);

            BinaryOperation op = null;
            while (stream.Current.IsOneOf(TokenType.Operator, expectedOperators))
            {
                if (op is not null)
                {
                    childOp = op;
                }

                op = OperationBase.From(stream.Current) as BinaryOperation;

                op.Left = childOp;
                op.Right = nextOperation(stream.Skip());
            }

            return op ?? childOp;
        }

        public IExpressionNode ParseOr(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseAnd, OR);
        }

        public IExpressionNode ParseAnd(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseBitOr, AND);
        }

        public IExpressionNode ParseBitOr(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseBitXor, BIT_OR);
        }

        public IExpressionNode ParseBitXor(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseBitAnd, XOR);
        }

        public IExpressionNode ParseBitAnd(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseEquality, BIT_AND);
        }

        public IExpressionNode ParseEquality(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseComparison, EQUALS, NOT_EQUALS);
        }

        public IExpressionNode ParseComparison(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseShift, LESS, LESS_EQ, GREATER, GREATER_EQ);
        }

        public IExpressionNode ParseShift(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseAddSub, SHL, SHR);
        }

        public IExpressionNode ParseAddSub(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseMulDivMod, ADD, SUB);
        }

        public IExpressionNode ParseMulDivMod(ITokenStream stream)
        {
            return ParseBinaryOperation(stream, ParseUnary, MUL, DIV, MOD);
        }

        public IExpressionNode ParseUnary(ITokenStream stream)
        {
            UnaryOperation op = null, rootOp = null;

            while (stream.Current.IsOneOf(TokenType.Operator, NOT, INV, PLUS, MINUS, PRE_INC, PRE_DEC /*, CAST*/))
            {
                if (op is not null)
                {
                    UnaryOperation newOp = OperationBase.From(stream.Current, true) as UnaryOperation;
                    op.Left = newOp;
                    op = newOp;
                }
                else
                {
                    rootOp = op = OperationBase.From(stream.Current, true) as UnaryOperation;
                }
                stream.Skip();
            }

            if (rootOp is not null)
            {
                op.Left = ParseCast(stream);
                return rootOp;
            }

            return ParseCast(stream);
        }

        public IExpressionNode ParseCast(ITokenStream stream)
        {
            IExpressionNode childOp = ParsePrimary(stream);

            BinaryOperation op = null;
            while (stream.Current.IsOneOf(TokenType.Identifier, AS))
            {
                if (op is not null)
                {
                    childOp = op;
                }

                op = OperationBase.From(stream.Current) as BinaryOperation;

                op.Left = childOp;
                op.Right = new TypeTerminal(ParseType(stream.Skip()));
            }

            return op ?? childOp;
        }

        public static TypeInfo ParseType(ITokenStream stream)
        {
            TypeInfoBuilder typeInfoBuilder = new();

            typeInfoBuilder.AddClassPath(stream.GetIdentifier());

            while (stream.IsNext(MEMBER))
            {
                typeInfoBuilder.AddClassPath(stream.GetIdentifierNext());
            }

            if (stream.Is(INDEXER_O))
            {
                stream.CheckNext(INDEXER_C, TokenType.Delimiter, ExceptionType.Brace);
                typeInfoBuilder.AddDimension();

                while (stream.IsNext(INDEXER_O))
                {
                    stream.CheckNext(INDEXER_C, TokenType.Delimiter, ExceptionType.Brace);
                    typeInfoBuilder.AddDimension();
                }
            }

            return typeInfoBuilder.Build();
        }

        public IExpressionNode ParsePrimary(ITokenStream stream)
        {
            OperationBase op = null;

            IExpressionNode childOp = null;
            if (stream.Is(NEW))
            {
                //UnaryOperation newOp = OperationBase.From(stream.Current) as UnaryOperation;
                var newToken = stream.Current;
                stream.Skip();
                // TODO: Cover arrays and nested types
                IExpressionNode typeName = ParseIdentifierOrConstant(stream);
                OperationBase indexerOrCall = ParseIndexerOrCall(stream, typeName) as OperationBase;

                if (indexerOrCall is null)
                {
                    InfoProvider.AddError("Constructor call or indexer expression expected after `new` operator", ExceptionType.UnexpectedOperation, stream.Current.Position);
                }

                if (indexerOrCall is BinaryOperation indexer && indexer.OperationType == OperationType.ArrayGet)
                {
                    var newOp = new NewArrayOperation(typeName, indexer.Right, newToken);
                    op = newOp;
                }
                else
                {
                    var newOp = new NewObjOperation(indexerOrCall as FunctionCallOperation, newToken);
                    op = newOp;
                }
            }
            else
            {
                childOp = ParseIdentifierOrExpression(stream);
            }

            while (stream.Current.IsOneOf(PAR_O, INDEXER_O, MEMBER, POST_INC, POST_DEC))
            {
                if (op is not null)
                {
                    childOp = op;
                }

                if (ParseIndexerOrCall(stream, childOp) is OperationBase indexerOrCall)
                {
                    // FIXME: Potential issue for multidimentional arrays and call carrying
                    op = indexerOrCall;
                    continue;
                }

                switch (stream.Current.ToString())
                {
                    case INDEXER_O:
                        {
                            BinaryOperation indexer = OperationBase.From(stream.Current) as BinaryOperation;
                            indexer.Left = childOp;

                            stream.Skip();
                            indexer.Right = ParseAssignment(stream);
                            stream.Check(INDEXER_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                            stream.Skip();

                            op = indexer;
                            break;
                        }
                    case PAR_O:
                        {
                            FunctionCallOperation funcCall = OperationBase.From(stream.Current) as FunctionCallOperation;
                            funcCall.Callee = childOp;

                            stream.Skip();
                            while (!stream.IsEof && !stream.Is(PAR_C))
                            {
                                funcCall.AddParamNode(ParseAssignment(stream));
                                if (!stream.Next().IsOneOf(COMMA, PAR_C))
                                {
                                    InfoProvider.AddError("`,` or `)` expected in function call", ExceptionType.IllegalToken, stream.Current.Position);
                                }
                            }
                            stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                            stream.Skip();

                            op = funcCall;
                            break;
                        }
                    case MEMBER:
                        {
                            BinaryOperation memberAccess = OperationBase.From(stream.Current) as BinaryOperation;
                            stream.Skip();

                            memberAccess.Left = childOp;
                            memberAccess.Right = ParseIdentifierOrConstant(stream);

                            op = memberAccess;
                            break;
                        }
                    case POST_INC:
                    case POST_DEC:
                        {
                            UnaryOperation unary = OperationBase.From(stream.Current) as UnaryOperation;
                            stream.Skip();

                            unary.Left = childOp;

                            op = unary;
                            break;
                        }

                    default:
                        break;
                        // TODO: Parse other ops
                }
            }
            return op ?? childOp;
        }

        public IExpressionNode ParseIndexerOrCall(ITokenStream stream, IExpressionNode childNode)
        {
            OperationBase node = null;
            if (stream.Is(INDEXER_O))
            {
                BinaryOperation indexer = OperationBase.From(stream.Current) as BinaryOperation;
                indexer.Left = childNode;

                stream.Skip();
                indexer.Right = ParseAssignment(stream);
                stream.Check(INDEXER_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Skip();

                node = indexer;
            }
            else if (stream.Is(PAR_O))
            {
                FunctionCallOperation funcCall = OperationBase.From(stream.Current) as FunctionCallOperation;
                funcCall.Callee = childNode;

                while (!stream.IsNext(PAR_C) && !stream.IsEof)
                {
                    funcCall.AddParamNode(ParseAssignment(stream));

                    if (!stream.Current.IsOneOf(COMMA, PAR_C))
                    {
                        InfoProvider.AddError("`,` or `)` expected in function call", ExceptionType.IllegalToken, stream.Current.Position);
                    }
                    if (stream.Is(PAR_C, TokenType.Delimiter))
                        break;
                }
                stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Skip();

                node = funcCall;
            }
            return node;
        }

        public IExpressionNode ParseIdentifierOrExpression(ITokenStream stream)
        {
            if (stream.Is(PAR_O))
            {
                stream.Skip();
                IExpressionNode childExpr = ParseAssignment(stream);
                stream.Check(PAR_C, TokenType.Delimiter, ExceptionType.MissingParenthesis);
                stream.Skip();
                return childExpr;
            }

            return ParseIdentifierOrConstant(stream);
        }

        public static IExpressionNode ParseIdentifierOrConstant(ITokenStream stream)
        {
            Token token = stream.Current;
            if (token.IsIdentifier() || token.IsConstant())
            {
                stream.Skip();
                return new Terminal(token);
            }

            InfoProvider.AddError("Identifier or constant expected", ExceptionType.UnexpectedToken, stream.Current.Position);
            return new Terminal(Token.Empty);
        }
    }
}
