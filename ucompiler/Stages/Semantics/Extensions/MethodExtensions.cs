using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;

namespace Compiler.Stages.Semantics.Extensions;

public static class MethodExtensions
{
    public static bool ExactlyMatchesArguments(this Method method, IList<IExpressionNode> typedArguments)
    {
        var parameters = method.Parameters.SkipThis().ToList();

        if (parameters.Count != typedArguments.Count)
            return false;

        for (int i = 0; i < parameters.Count; ++i)
        {
            if (!parameters[i].Type.ExactlyMatches(typedArguments[i].Type))
                return false;
        }
        return true;
    }

    public static bool MatchesArgumentsByCast(this Method method, IList<IExpressionNode> typedArguments)
    {
        var parameters = method.Parameters.SkipThis().ToList();

        if (parameters.Count != typedArguments.Count)
            return false;

        for (int i = 0; i < parameters.Count; ++i)
        {
            if (!typedArguments[i].Type.CanBeCastedTo(parameters[i].Type))
                return false;
        }
        return true;
    }

    private static IEnumerable<Parameter> GetParameterListWithoutThis(Method method)
    {
        if (method.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
            return method.Parameters;

        return method.Parameters.SkipThis();
    }
}