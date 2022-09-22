using System.Collections;
using System.Collections.Generic;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Semantics.Extensions;

public static class ClassExtensions
{
    public static void CreateBackingField(this ClassEntity clazz, Property property)
    {
        Field backingField = new()
        {
            Name = $"{property.Name}$field".ToIdentifier(property.DeclarationPosition),
            AccessModifier = AccessModifier.Private,
            AttributeList = property.AttributeList,
            Class = clazz,
            DeclarationPosition = property.DeclarationPosition,
            EntityModifiers = property.EntityModifiers,
            InitExpression = property.InitExpression,
            Type = property.Type,
            TypeInfo = property.TypeInfo
        };

        clazz.AddEntity(backingField);
    }
}