using System.Collections;
using System.Collections.Generic;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Semantics.Extensions;

public static class StringExtensions
{
    public static Token ToIdentifier(this string target, SourcePosition position) => new Token
    {
        Type = TokenType.Identifier,
        Representation = target,
        Position = position
    };
}