using System.Collections;
using System.Collections.Generic;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Semantics.Extensions;

public static class MethodExtensions
{
    public static bool ExactlyMatchesArguments(this Method method, IList<IExpressionNode> typedArguments)
    {
        if (method.Parameters.Count != typedArguments.Count)
            return false;

        for (int i = 0; i < method.Parameters.Count; ++i)
        {
            if (!method.Parameters[i].Type.ExactlyMatches(typedArguments[i].Type))
                return false;
        }
        return true;
    }

    public static bool MatchesArgumentsByCast(this Method method, IList<IExpressionNode> typedArguments)
    {
        if (method.Parameters.Count != typedArguments.Count)
            return false;

        for (int i = 0; i < method.Parameters.Count; ++i)
        {
            if (!typedArguments[i].Type.CanBeCastedTo(method.Parameters[i].Type))
                return false;
        }
        return true;
    }
}