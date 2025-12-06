using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Compiler;
using Compiler.Logger;
using Compiler.Stages.Parsing;
using Compiler.Stages.Parsing.Expressions;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class ClassEntity : ITopLevelEntity, IScope, IType
    {
        public Token Name { get; set; }
        public AccessModifier Scope { get; set; }
        public bool IsDefined { get; set; }
        public ClassEntity Parent { get; set; }

        public Method MethodScope => null;
        public AttributeList AttributeList { get; set; }
        public ClassSymbolTable SymbolTable { get; set; }
        public SourcePosition DeclarationPosition { get; set; }

        public ClassEntity Class => this;

        public DataType Type => DataType.Class;

        // TODO: Support imported classes
        public bool Imported => false;

        public ClassEntity(Token name)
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

        public IEnumerable<INamedEntity> FindDeclarations(Token token)
        {
            return Enumerable.Concat(
                SymbolTable.Find(token.Representation),
                Parent?.FindDeclaration(token, AccessModifier.Protected, false) ?? []
            ); // FIXME: encapsulation to be implemented
        }

        protected IEnumerable<INamedEntity> FindDeclaration(Token token, AccessModifier lowestAccessibilityLevel, bool isStatic)
        {
            var parentLimitation = lowestAccessibilityLevel == AccessModifier.Private ? AccessModifier.Protected : lowestAccessibilityLevel;

            return Enumerable.Concat(
                SymbolTable.Find(token.Representation, lowestAccessibilityLevel, isStatic),
                Parent?.FindDeclaration(token, parentLimitation, isStatic) ?? []
            ); // FIXME: encapsulation to be implemented
        }

        public IEnumerable<INamedEntity> FindDeclarationsInClassScope(Token token)
        {
            return FindDeclarations(token);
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

        public IScope GetLimitedScope(AccessModifier lowestAccessibilityLevel, bool isStaticScope)
        {
            if (lowestAccessibilityLevel == AccessModifier.Private)
            {
                return this;
            }
            return new LimitedScope(this, lowestAccessibilityLevel, isStaticScope);
        }

        private class LimitedScope : IScope
        {
            private readonly AccessModifier lowestAccessibilityLevel;
            private readonly bool isStaticScope;

            public ClassEntity Class { get; }

            public Method MethodScope => null;

            public LimitedScope(ClassEntity clazz, AccessModifier lowestAccessibilityLevel, bool isStaticScope)
            {
                Class = clazz;
                this.lowestAccessibilityLevel = lowestAccessibilityLevel;
                this.isStaticScope = isStaticScope;
            }

            public IEnumerable<INamedEntity> FindDeclarations(Token token)
            {
                return Class.FindDeclaration(token, lowestAccessibilityLevel, isStaticScope);
            }

            public bool HasDeclaration(Token variable)
            {
                throw new NotImplementedException();
            }

            public IEnumerable<INamedEntity> FindDeclarationsInClassScope(Token token)
            {
                return FindDeclarations(token);
            }
        }
    }
}

