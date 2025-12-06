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
        private int staticFieldsCount;
        private int fieldsCount;
        private int staticMethodsCount;
        private int methodsCount;
        private readonly List<ClassMemberEntity> members = [];

        public IEnumerable<ClassMemberEntity> AllMembers => members;

        public IEnumerable<Method> Methods => members.OfType<Method>();
        public IEnumerable<Property> Properties => members.OfType<Property>();
        public IEnumerable<Field> Fields => members.OfType<Field>();

        public ClassSymbolTable()
        {
            staticFieldsCount = 0;
            fieldsCount = 0;
            staticMethodsCount = 0;
            methodsCount = 0;
        }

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
            if (field.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
            {
                field.Index = staticFieldsCount++;
            }
            else
            {
                field.Index = fieldsCount++;
            }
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
            if (method.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
            {
                method.Index = staticMethodsCount++;
            }
            else
            {
                method.Index = methodsCount++;
            }
            members.Add(method);
        }

        public IList<ClassMemberEntity> Find(string name)
        {
            return members.FindAll(m => m.Name == name);
        }

        public IList<ClassMemberEntity> Find<T>(string name) where T : ClassMemberEntity
        {
            return members.FindAll(m => m is T && m.Name == name);
        }

        public IList<ClassMemberEntity> Find(string name, AccessModifier lowestAccessibilityLevel, bool isStatic)
        {
            bool matchesStatic(ClassMemberEntity m) => !isStatic || m.EntityModifiers.HasFlag(ClassEntityModifiers.Static);
            bool matchesAccessibilityLevel(ClassMemberEntity m) => m.Name == name && m.AccessModifier >= lowestAccessibilityLevel;

            return [.. members
                .Where(matchesStatic)
                .Where(matchesAccessibilityLevel)];
        }

        public bool Contains(string name)
        {
            return members.Exists(m => m.Name == name);
        }

        public bool Contains<T>(string name) where T : ClassMemberEntity
        {
            return members.Exists(m => m is T && m.Name == name);
        }

        private void CheckfMemberAlreadyDefined(ClassMemberEntity member)
        {
            var duplicates = members.Where(m => m.Name == member.Name).ToList();
            if (duplicates.Count != 0)
            {
                if (duplicates.All(d => d is Method) && member is Method method)
                {
                    if (duplicates.Cast<Method>().Any(m => Method.SignatureEquals(m, method)))
                    {
                        ReportAlreadyDefined(member);
                    }
                }
                else
                {
                    ReportAlreadyDefined(member);
                }
            }
        }

        private void ReportAlreadyDefined(IClassElement element)
        {
            InfoProvider.AddError("Identifier is already in use", ExceptionType.IdentifierInUse, element.DeclarationPosition);
            InfoProvider.AddError("previously declared here", ExceptionType.AdditionalInfo, element.DeclarationPosition);
        }
    }
}

