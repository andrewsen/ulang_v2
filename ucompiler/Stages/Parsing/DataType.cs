using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Logger;
using Compiler.Stages.Parsing;
using Compiler.Stages.Tokenization;

namespace Compiler
{
    public interface IType : IEquatable<IType>
    {
        DataTypes Type { get; }
    }

    public interface ITypeTable
    {
        PlainType AddPlain(DataTypes type);

        ClassEntity AddClass(string name);

        ArrayType AddArray(IType inner, int dimensions);
    }

    public class ImplicitType : IType
    {
        public DataTypes Type => throw new InternalException("Trying to get type of implicit");

        public bool Equals(IType other)
        {
            return false;
        }
    }

    public class PlainType : IType
    {
        public DataTypes Type { get; }

        public PlainType(string plain)
        {
            Type = FromString(plain);
        }

        public PlainType(DataTypes plain)
        {
            Type = plain;
        }

        public PlainType(ConstantType plain)
        {
            Type = (DataTypes)plain;
        }

        public static DataTypes FromString(string type)
        {
            return type switch
            {
                "byte" => DataTypes.UI8,
                "sbyte" => DataTypes.I8,
                "ushort" => DataTypes.UI16,
                "short" => DataTypes.I16,
                "char" => DataTypes.Char,
                "uint" => DataTypes.UI32,
                "int" => DataTypes.I32,
                "ulong" => DataTypes.UI64,
                "long" => DataTypes.I64,
                "double" => DataTypes.Double,
                "bool" => DataTypes.Bool,
                "string" => DataTypes.String,
                "object" => DataTypes.Object,
                //case "null":     // TODO: Hmmm...
                //    return DataTypes.Null;
                //case "array":    // TODO: Hmmm...[2]
                //    return DataTypes.Array;
                "void" => DataTypes.Void,
                // TODO: Hmmm...[3]
                _ => DataTypes.Null,
            };
        }

        public override string ToString()
        {
            return string.Format(Type.ToString().ToLower());
        }

        public bool CanCastTo(PlainType toPlain)
        {
            return TypeMatrices.AssignmentMatrix[(int)toPlain.Type, (int)Type] != DataTypes.Null;
            //return toPlain.Type > Type && toPlain.Type <= DataTypes.I64;
        }

        public bool Equals(IType other)
        {
            if (other is not PlainType)
                return false;
            return Type == other.Type;
        }
    }

    public class ArrayType : IType
    {
        public int Dimensions { get; }
        public IType Inner { get; }

        public DataTypes Type => DataTypes.Array;

        public IType GetElementType(ITypeTable itable)
        {
            if (Dimensions == 1)
                return Inner;
            if (itable == null)
                return new ArrayType(Inner, Dimensions - 1);
            return itable.AddArray(Inner, Dimensions - 1);
        }

        public ArrayType(IType inner, int dimens)
        {
            Inner = inner;
            Dimensions = dimens;
        }

        public override string ToString()
        {
            string dimens = "";
            for (int i = 0; i < Dimensions; ++i)
                dimens += "[]";
            return string.Format(Inner.ToString() + dimens);
        }

        public bool Equals(IType other)
        {
            if (!(other is ArrayType array))
                return false;
            return array.Dimensions == Dimensions && array.Inner.Equals(Inner);
        }
    }

    public enum TypeInfoKind
    {
        Plain, Complex, Implicit
    }

    public class TypeInfo
    {
        public readonly int Dimensions;

        /// <summary>
        /// Name of type if type is plain or complex (class) or name of array basis
        /// </summary>
        public readonly string InnerName;
        public readonly TypeInfoKind Kind;

        public readonly List<Token> ClassPath;

        public TypeInfo(TypeInfoKind kind, string name, int dimensions = 0)
        {
            Kind = kind;
            InnerName = name;
            Dimensions = dimensions;
        }

        public TypeInfo(List<Token> classPath, int dimensions)
        {
            ClassPath = classPath;
            Dimensions = dimensions;
        }
    }

    public class TypeInfoBuilder
    {
        private readonly List<Token> classPath = new();

        private int dimens = 0;

        public TypeInfoBuilder()
        {
        }

        public void AddClassPath(Token token)
        {
            classPath.Add(token);
        }

        public void AddDimension()
        {
            ++dimens;
        }

        public TypeInfo Build()
        {
            return new TypeInfo(classPath, dimens);
        }
    }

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
            return AddPlain((DataTypes)ctype);
        }

        public PlainType AddPlain(DataTypes type)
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

        public ClassEntity AddClass(string name)
        {
            var result = registeredTypes.OfType<ClassEntity>()
                                        .FirstOrDefault(c => c.Name == name);
            if (result is null)
            {
                result = new ClassEntity(name);
                registeredTypes.Add(result);
            }
            return result;
        }

        public void AddClass(ClassEntity clazz)
        {
            if (registeredTypes.OfType<ClassEntity>().Contains(clazz))
                InfoProvider.AddError("Class already registered", ExceptionType.InternalError, clazz.DeclarationPosition);
            registeredTypes.Add(clazz);
        }

        public ArrayType AddArray(IType inner, int dimensions)
        {
            if (!registeredTypes.Contains(inner))
                InfoProvider.AddFatal("Can't find array base type in registered types", ExceptionType.InternalError, null);

            var array = registeredTypes.OfType<ArrayType>()
                                       .FirstOrDefault(a => a.Inner == inner && a.Dimensions == dimensions);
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

