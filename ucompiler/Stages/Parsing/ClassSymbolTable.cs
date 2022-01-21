using System;
using System.Collections.Generic;
using System.Linq;
using Compiler.Logger;
using Compiler.Stages.Parsing;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing
{
    public class ClassSymbolTable
    {
        private readonly List<ClassMemberEntity> members = new();

        public IEnumerable<Method> Methods => members.Where(m => m is Method).Cast<Method>();
        public IEnumerable<Property> Properties => members.Where(m => m is Property).Cast<Property>();
        public IEnumerable<Field> Fields => members.Where(m => m is Field).Cast<Field>();

        public void Add(IClassElement element)
        {
            if (element is Method)
                AddMethod(element as Method);
            else if (element is Property)
                AddProperty(element as Property);
            else if (element is Field)
                AddField(element as Field);
            else
                InfoProvider.AddError("WTF. Unsupported class element", ExceptionType.ImpossibleError, element.DeclarationPosition);
        }

        public void AddField(Field field)
        {
            // Checking if identifier exists
            CheckfMemberAlreadyDefined(field);
            members.Add(field);
        }

        public void AddProperty(Property property)
        {
            CheckfMemberAlreadyDefined(property);
            members.Add(property);
        }

        public void AddMethod(Method method)
        {
            CheckfMemberAlreadyDefined(method);
            members.Add(method);
        }

        public IClassElement Find(string name)
        {
            return members.Find(m => m.Name == name);
        }

        public IClassElement Find<T>(string name) where T : ClassMemberEntity
        {
            return members.Find(m => m is T && m.Name == name);
        }

        public bool Contains(string name)
        {
            return members.Exists(m => m.Name == name);
        }

        public bool Contains<T>(string name) where T : ClassMemberEntity
        {
            return members.Exists(m => m is T && m.Name == name);
        }

        private void CheckfMemberAlreadyDefined(ClassMemberEntity field)
        {
            if (members.Exists(m => m.Name == field.Name))
            {
                IClassElement element = members.Find(f => f.Name == field.Name);
                ReportAlreadyDefined(element);
            }
        }

        private void ReportAlreadyDefined(IClassElement element)
        {
            InfoProvider.AddError("Identifier is already in use", ExceptionType.IdentifierInUse, element.DeclarationPosition);
            InfoProvider.AddError("previously declared here", ExceptionType.AdditionalInfo, element.DeclarationPosition);
        }
    }
}

