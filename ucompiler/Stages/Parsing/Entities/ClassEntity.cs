using System;
using System.Collections.Generic;
using System.Linq;
using Compiler;
using Compiler.Logger;
using Compiler.Stages.Parsing;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class ClassEntity : ITopLevelEntity, INamedDataContainer
    {
        public string Name { get; set; }
        public AccessModifier Scope { get; set; }
        public bool IsDefined { get; set; }
        public ClassEntity Parent { get; set; }
        public AttributeList AttributeList { get; set; }
        public ClassSymbolTable SymbolTable { get; set; }
        public SourcePosition DeclarationPosition { get; set; }

        public ClassEntity(string name)
        {
            Name = name;
            IsDefined = false;

            SymbolTable = new ClassSymbolTable();
            AttributeList = new AttributeList();

            //var fieldConstructor = new Method();
            //fieldConstructor.Name = name + "$fldCtor";
            //fieldConstructor.Type = new PlainType(DataTypes.Void);
            //fieldConstructor.Parameters = new ParameterList();
            //fieldConstructor.Scope = Scope.Private;

            //SymbolTable.Add(fieldConstructor);
        }

        public override string ToString()
        {
            return string.Format(Name);
        }

        public bool Equals(IType other)
        {
            if (other is not ClassEntity clazz)
                return false;
            return clazz.Name == Name;
        }

        public bool DerivatesFrom(ClassEntity supposedParent)
        {
            return Parent != null && (Parent.Name == supposedParent.Name || Parent.DerivatesFrom(supposedParent));
        }

        public bool HasDeclaration(Token variable)
        {
            return SymbolTable.Contains(variable.Representation);
        }

        public bool HasDeclarationRecursively(Token variable)
        {
            return HasDeclaration(variable) || Parent != null && Parent.HasDeclarationRecursively(variable);
        }

        public INamedEntity FindDeclaration(Token token)
        {
            return SymbolTable.Find(token.Representation);
        }

        public INamedEntity FindDeclarationRecursively(Token token)
        {
            return FindDeclaration(token) ?? Parent?.FindDeclarationRecursively(token);
        }

        public void AddEntity(IClassElement classEntity)
        {
            switch (classEntity)
            {
                case Constructor ctor:
                    SymbolTable.AddMethod(ctor);
                    break;
                case Property prop:
                    SymbolTable.AddProperty(prop);
                    break;
                case Method method:
                    SymbolTable.AddMethod(method);
                    break;
                case Field field:
                    SymbolTable.AddField(field);
                    break;
            }
        }
    }
}

