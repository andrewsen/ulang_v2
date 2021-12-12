using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing
{
    public interface ITopLevelEntity
    {

    }

    public interface INamedEntity
    {
        AttributeList AttributeList { get; }

        Token Name { get; }

        TypeInfo Type { get; }

        SourcePosition DeclarationPosition { get; }
    }

    public interface IClassElement : INamedEntity
    {
        AccessModifier AccessModifier { get; }

        ClassEntityModifiers EntityModifiers { get; }

        ClassEntity Class { get; }
    }

    public class ClassMemberEntity : IClassElement
    {
        public AccessModifier AccessModifier { get; set; }

        public ClassEntityModifiers EntityModifiers { get; set; }

        public ClassEntity Class { get; set; }

        public AttributeList AttributeList { get; set; }

        public Token Name { get; set; }

        public TypeInfo Type { get; set; }

        public SourcePosition DeclarationPosition { get; set; }

        public T Create<T>() where T : ClassMemberEntity, new()
        {
            return new T()
            {
                AttributeList = AttributeList,
                Name = Name,
                Type = Type,
                EntityModifiers = EntityModifiers,
                AccessModifier = AccessModifier,
                DeclarationPosition = DeclarationPosition,
                Class = Class
            };
        }
    }

    public class Variable : INamedEntity
    {
        public bool IsAssigned { get; set; }
        public bool IsUsed { get; set; }
        public bool IsConst { get; set; }

        public AttributeList AttributeList { get; set; } = new();

        public Token Name { get; set; }

        public TypeInfo Type { get; set; }

        public Method Method { get; set; }

        public IExpression InitExpression { get; set; }

        public SourcePosition DeclarationPosition { get; set; }

        public Variable()
        {
            IsAssigned = false;
            IsUsed = false;
        }

        public Variable(TypeInfo type, Token name)
        {
            IsAssigned = false;
            IsUsed = false;
            Type = type;
            Name = name;
        }

        public static bool operator !=(Variable v1, Variable v2) => !(v1 == v2);

        public static bool operator ==(Variable v1, Variable v2)
        {
            if (v1.Name != v2.Name)
                return false;
            return v1.Type.Equals(v2.Type);
        }
    }

    public class Parameter : Variable
    {
        public Parameter(TypeInfo type, Token name)
            : base(type, name)
        {
        }

        public override string ToString()
        {
            return $"{Type} {Name}";
        }
    }

    public class ParameterList : List<Parameter>
    {
        public ParameterList()
        {
        }

        public ParameterList(IEnumerable<Parameter> paramList)
            : base(paramList)
        {

        }

        public override string ToString()
        {
            var result = string.Join(", ", this);
            return result;
        }
    }

    public class Field : ClassMemberEntity
    {
        public IExpression InitExpression { get; set; }
    }

    public class Property : Field
    {
        public Method Getter;
        public Method Setter;
    }

    public class Method : ClassMemberEntity
    {
        public List<CodeEntry> IntermediateCode { get; } = new();

        public DeclarationForm DeclarationForm { get; set; }
        public ParameterList Parameters { get; set; }

        public CodeBlock Scope { get; set; }

        public string Signature => $"{Type?.ToString() ?? ".ctor"} {Class.Name}::{Name} ({Parameters})";

        public Method()
        {
        }

        public INamedEntity FindParameter(string name)
        {
            return Parameters.Find(p => p.Name == name);
        }

        public bool HasParameter(string name)
        {
            return Parameters.Exists(p => p.Name == name);
        }
    }

    class Constructor : Method
    {

    }
}
