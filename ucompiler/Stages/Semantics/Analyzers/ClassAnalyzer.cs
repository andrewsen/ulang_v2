using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Compiler;
using Compiler.Stages.Parsing.Attributes;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Statements;
using Compiler.Stages.Semantics;
using Compiler.Stages.Semantics.Extensions;
using Compiler.Stages.Tokenization;
using ucompiler.Logger;

namespace Compiler.Stages.Semantics.Analyzers;

public class ClassAnalyzer : AnalyzerBase
{
    private readonly ClassEntity clazz;
    private readonly List<MethodAnalyzer> methodQueue = new();

    public ClassAnalyzer(ClassEntity clazz, TypeRegistry typeRegistry)
    {
        this.clazz = clazz;
        this.typeRegistry = typeRegistry;
    }

    public void AssignTypesInClassMembers()
    {
        var defaultCtors = clazz.SymbolTable.Methods.OfType<Constructor>().Where(ctor => ctor.Parameters.Count == 0).ToList();
        if (defaultCtors.Count == 0)
        {
            Constructor defaultCtor = new()
            {
                Type = clazz,
                Name = clazz.Name,
                Class = clazz,
                DeclarationForm = DeclarationForm.Full,
                EntityModifiers = ClassEntityModifiers.Constructor,
                AttributeList = [new GeneratedAttributeObject()],
                AccessModifier = AccessModifier.Public,
                Parameters = [],
                DeclarationPosition = clazz.DeclarationPosition,
                Scope = new CodeBlock(clazz.Name.Position, clazz, clazz)
            };
            clazz.SymbolTable.Add(defaultCtor);
        }

        foreach (var entity in clazz.SymbolTable.AllMembers)
        {
            if (entity.Type == null)
                Debug.Assert(entity.Type is null);

            if (entity is Constructor)
            {
                entity.Type = entity.Class;
            }
            else
            {
                entity.Type = CreateTypeFromInfo(entity.TypeInfo, entity.DeclarationPosition);
            }
            if (entity is Method method)
            {
                foreach (var param in method.Parameters)
                {
                    Debug.Assert(param.Type is null);
                    param.Type = CreateTypeFromInfo(param.TypeInfo, param.DeclarationPosition);
                }

                if (!method.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
                {
                    var thisToken = new Token()
                    {
                        Type = TokenType.Identifier,
                        Representation = Alphabet.THIS,
                        Position = method.DeclarationPosition
                    };

                    Parameter thisParam = new(thisToken.Position, new Parsing.Types.TypeInfo([clazz.Name], 0), thisToken)
                    {
                        Type = clazz
                    };

                    method.Parameters.Insert(0, thisParam);
                }
            }
        }

    }

    public void Verify()
    {
        foreach (var field in clazz.SymbolTable.Fields)
            VerifyField(field);

        foreach (var property in clazz.SymbolTable.Properties)
            VerifyProperty(property);

        foreach (var method in clazz.SymbolTable.Methods)
            VerifyMethod(method);

        //methodQueue.AsParallel().ForAll(analyzer => analyzer.Verify());
        foreach (var analyzer in methodQueue)
        {
            analyzer.Verify();
        }
    }

    private void VerifyField(Field field)
    {
        //field.Type = CreateTypeFromInfo(field.TypeInfo, field.DeclarationPosition);
        VerifyNotVoid(field.Type, field.DeclarationPosition, "Field type could not be void");

        if (field.EntityModifiers.HasFlag(ClassEntityModifiers.Const) && field.InitExpression is null)
        {
            InfoProvider.AddError($"Constant field `{field.Name}` should be initialized in place", ExceptionType.UninitedConstant, field.DeclarationPosition);
        }

        if (field.InitExpression is not (null or Expression))
        {
            InfoProvider.AddError($"Field `{field.Name}` initializer is not an expression", ExceptionType.UninitedConstant, field.InitExpression.Position);
        }

        if (field.InitExpression is not null)
        {
            VerifyTypesMatch(field.Type, field.InitExpression as Expression, field.Class);
        }
    }

    private void VerifyProperty(Property property)
    {
        VerifyNotVoid(property.Type, property.DeclarationPosition, "Property type could not be void");

        Debug.Assert(property.Getter is not null || property.Setter is not null);

        property.Class.CreateBackingField(property);

        if (property.Getter is not null)
        {
            ConstructPropertyGetter(property);
            VerifyMethod(property.Getter);
        }

        if (property.Setter is not null)
        {
            ConstructPropertySetter(property);
            VerifyMethod(property.Setter);
        }
    }

    private void VerifyMethod(Method method)
    {
        methodQueue.Add(new MethodAnalyzer(method, typeRegistry));
    }

    private void ConstructPropertyGetter(Property property)
    {
        property.Getter.Type = property.Type;
        property.Getter.Name = $"{property.Name}$get".ToIdentifier(property.Getter.DeclarationPosition);
        property.Getter.DeclarationForm = DeclarationForm.Property;
        property.Getter.Parameters = new ParameterList();
    }

    private void ConstructPropertySetter(Property property)
    {
        property.Setter.Type = typeRegistry.FindType(Alphabet.TYPE_VOID);
        property.Setter.Name = $"{property.Name}$set".ToIdentifier(property.Setter.DeclarationPosition);
        property.Setter.DeclarationForm = DeclarationForm.Property;
        property.Setter.Parameters = [
            new Parameter(
                property.Setter.DeclarationPosition,
                property.TypeInfo,
                Alphabet.SETTER_PARAMETER.ToIdentifier(property.Setter.DeclarationPosition)
            )
        ];
    }
}