using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;
using ucompiler.Logger;
using static Compiler.Stages.Tokenization.Alphabet;

namespace Compiler.Stages.Semantics
{
    public class TypeRegistry
    {
        private readonly Dictionary<string, IType> registry = new();
        
        public TypeRegistry()
        {
            UsePrimaryTypes();
        }

        private void UsePrimaryTypes()
        {
            registry.Add(TYPE_VOID, new PrimaryType(PrimaryType.FromString(TYPE_VOID)));
            registry.Add(TYPE_BOOL, new PrimaryType(PrimaryType.FromString(TYPE_BOOL)));
            registry.Add(TYPE_BYTE, new PrimaryType(PrimaryType.FromString(TYPE_BYTE)));
            registry.Add(TYPE_CHAR, new PrimaryType(PrimaryType.FromString(TYPE_CHAR)));
            registry.Add(TYPE_DOUBLE, new PrimaryType(PrimaryType.FromString(TYPE_DOUBLE)));
            registry.Add(TYPE_INT, new PrimaryType(PrimaryType.FromString(TYPE_INT)));
            registry.Add(TYPE_LONG, new PrimaryType(PrimaryType.FromString(TYPE_LONG)));
            registry.Add(TYPE_OBJECT, new PrimaryType(PrimaryType.FromString(TYPE_OBJECT)));
            registry.Add(TYPE_SBYTE, new PrimaryType(PrimaryType.FromString(TYPE_SBYTE)));
            registry.Add(TYPE_SHORT, new PrimaryType(PrimaryType.FromString(TYPE_SHORT)));
            registry.Add(TYPE_STRING, new PrimaryType(PrimaryType.FromString(TYPE_STRING)));
            registry.Add(TYPE_UINT, new PrimaryType(PrimaryType.FromString(TYPE_UINT)));
            registry.Add(TYPE_ULONG, new PrimaryType(PrimaryType.FromString(TYPE_ULONG)));
            registry.Add(TYPE_USHORT, new PrimaryType(PrimaryType.FromString(TYPE_USHORT)));
        }

        public void AddClass(ClassEntity clazz)
        {
            if (registry.ContainsKey(clazz.Name))
            {
                InfoProvider.AddError($"Class `{clazz.Name}` is already defined", ExceptionType.ClassRedefinition, clazz.DeclarationPosition);
                InfoProvider.AddInfo(
                    "previously defined here:",
                    ExceptionType.AdditionalInfo,
                    (registry[clazz.Name] as ClassEntity)?.DeclarationPosition ?? SourcePosition.None
                );
            }
            else
            {
                registry.Add(clazz.Name, clazz);
            }
        }

        public IType FindType(Token token)
        {
            return registry.GetValueOrDefault(token.Representation);
        }

        public IType FindType(string type)
        {
            return registry.GetValueOrDefault(type);
        }

        public IType ResolveType(List<Token> classPath)
        {
            var fullType = string.Join(".", classPath.Select(t => t.Representation));

            return registry.GetValueOrDefault(fullType);
        }

        public ClassEntity ResolveClass(List<Token> classPath)
        {
            var fullType = string.Join(".", classPath.Select(t => t.Representation));

            return registry.GetValueOrDefault(fullType) as ClassEntity;
        }
    }
}