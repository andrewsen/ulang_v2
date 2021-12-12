using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Logger;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing
{
    public class ClassEntity : IType, ITopLevelEntity, INamedDataContainer
    {
        public string Name { get; set; }
        public AccessModifier Scope { get; set; }
        public bool IsDefined { get; set; }
        public ClassEntity Parent { get; set; }
        public AttributeList AttributeList { get; set; }
        public ClassSymbolTable SymbolTable { get; set; }
        public SourcePosition DeclarationPosition { get; set; }

        public DataTypes Type => DataTypes.Class;

        public ClassEntity(string name) {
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

        public override string ToString() {
            return string.Format(Name);
        }

        public bool Equals(IType other) {
            if (other is not ClassEntity clazz)
                return false;
            return clazz.Name == Name;
        }

        public bool DerivatesFrom(ClassEntity supposedParent) {
            return Parent != null && (Parent.Name == supposedParent.Name || Parent.DerivatesFrom(supposedParent));
        }

        public bool HasDeclaration(Token variable) {
            return SymbolTable.Contains(variable.Representation);
        }

        public bool HasDeclarationRecursively(Token variable) {
            return HasDeclaration(variable) || (Parent != null && Parent.HasDeclarationRecursively(variable));
        }

        public INamedEntity FindDeclaration(Token token) {
            return SymbolTable.Find(token.Representation);
        }

        public INamedEntity FindDeclarationRecursively(Token token) {
            return FindDeclaration(token) ?? Parent?.FindDeclarationRecursively(token);
        }

        public INamedEntity ResolveMethod(Token token, List<IType> paramList) {
            var methods = SymbolTable.Methods;
            var suitted = methods.Where(m => m.Name == token.Representation && m.ParametersFitsArgs(paramList)).ToList();
            if (suitted.Count > 1)
                InfoProvider.AddError("Can't resolve method. Ambigious overload", ExceptionType.AmbigiousOverload, token.Position);
            else if (!suitted.Any())
                InfoProvider.AddFatal("Can't resolve method. Method not found", ExceptionType.MethodNotFound, token.Position);

            return suitted.FirstOrDefault();
        }

        public INamedEntity ResolveMethod(Token token, List<Node> paramList) {
            var methods = SymbolTable.Methods;
            var suitted = methods.Where(m => m.Name == token.Representation && m.ParametersFitsValues(paramList)).ToList();
            if (suitted.Count > 1)
                InfoProvider.AddError("Can't resolve method. Ambigious overload", ExceptionType.AmbigiousOverload, token.Position);
            else if (!suitted.Any())
                InfoProvider.AddFatal("Can't resolve method. Method not found", ExceptionType.MethodNotFound, token.Position);

            return suitted.FirstOrDefault();
        }

        public INamedEntity ResolveConstructor(Token token, List<IType> paramList) {
            var suitted = SymbolTable.Methods.Where(c => c.Name == Name && c.Type == null && c.ParametersFitsArgs(paramList)).ToList();
            if (suitted.Count > 1)
                InfoProvider.AddError("Can't resolve constructor. Ambigious overload", ExceptionType.AmbigiousOverload, token.Position);
            else if (!suitted.Any())
                InfoProvider.AddFatal("Can't resolve constructor. Constructor not found", ExceptionType.MethodNotFound, token.Position);

            return suitted.FirstOrDefault();
        }

        public INamedEntity ResolveConstructor(Token token, List<Node> paramList) {
            var suitted = SymbolTable.Methods.Where(c => c.Name == Name && c.Type == null && c.ParametersFitsValues(paramList)).ToList();
            if (suitted.Count > 1)
                InfoProvider.AddError("Can't resolve constructor. Ambigious overload", ExceptionType.AmbigiousOverload, token.Position);
            else if (!suitted.Any())
                InfoProvider.AddFatal("Can't resolve constructor. Constructor not found", ExceptionType.MethodNotFound, token.Position);

            return suitted.FirstOrDefault();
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

