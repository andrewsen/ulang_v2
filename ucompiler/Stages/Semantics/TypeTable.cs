using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;

namespace Compiler.Stages.Semantics
{

    public class TypeTable : ITypeTable
    {
        private List<IType> registeredTypes;

        public void GenerateTypeTable(IEnumerable<IType> predefined)
        {
            registeredTypes = new List<IType>(predefined);
        }

        public PlainType AddPlain(string typename)
        {
            return AddPlain(PlainType.FromString(typename));
        }

        public PlainType AddPlain(ConstantType ctype)
        {
            return AddPlain((DataType)ctype);
        }

        public PlainType AddPlain(DataType type)
        {
            var result = registeredTypes.OfType<PlainType>()
                                        .FirstOrDefault(p => p.Type == type);
            if (result is null)
            {
                result = new PlainType(type);
                registeredTypes.Add(result);
            }
            return result;
        }

        public ClassType AddClass(string name)
        {
            var result = registeredTypes.OfType<ClassType>()
                                        .FirstOrDefault(c => c.Name == name);
            if (result is null)
            {
                result = new ClassType(name);
                registeredTypes.Add(result);
            }
            return result;
        }

        public void AddClass(ClassType clazz)
        {
            if (registeredTypes.OfType<ClassType>().Contains(clazz))
                InfoProvider.AddError("Class already registered", ExceptionType.InternalError, clazz.Entity?.DeclarationPosition);
            registeredTypes.Add(clazz);
        }

        public ArrayType AddArray(IType inner, int dimensions)
        {
            if (!registeredTypes.Contains(inner))
                InfoProvider.AddFatal("Can't find array base type in registered types", ExceptionType.InternalError, null);

            var array = registeredTypes.OfType<ArrayType>()
                                       .FirstOrDefault(a => a.InnerType == inner && a.Dimensions == dimensions);
            if (array is null)
            {
                array = new ArrayType(inner, dimensions);
                registeredTypes.Add(array);
            }
            return array;
        }

        public ClassEntity FindComplexType(string name)
        {
            return registeredTypes.OfType<ClassEntity>()
                                  .FirstOrDefault(c => c.Name == name);
        }
    }
}

