using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using Compiler.Stages.Semantics.Extensions;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class Method : ClassMemberEntity, IScope
    {
        private int localsCount = 0;
        private readonly List<Variable> localVariables = [];

        public DeclarationForm DeclarationForm { get; set; }
        public ParameterList Parameters { get; set; }

        public CodeBlock Scope { get; set; }
        public Method MethodScope => this;

        public string Signature => $"{TypeInfo?.ToString() ?? ".ctor"} {Class.Name}::{Name} ({Parameters})";

        public IEnumerable<Variable> LocalVariables => localVariables;
        public Method()
        {
        }

        public void InitIndexes()
        {
            for (int i = 0; i < Parameters.Count; ++i)
            {
                Parameters[i].Index = i;
            }
        }

        public bool HasDeclaration(Token variable)
        {
            return FindDeclarations(variable) is not null;
        }

        public IEnumerable<INamedEntity> FindDeclarations(Token token)
        {
            // return Enumerable.Concat(
            //     Parameters.FindAll(p => p.Name == token),
            //     Class.FindDeclarations(token)
            // );
            return Parameters.FindAll(p => p.Name == token);
        }
        
        public IEnumerable<INamedEntity> FindDeclarationsInClassScope(Token token)
        {
            return Class.FindDeclarations(token);
        }

        public Parameter GetThis()
        {
            if (EntityModifiers.HasFlag(ClassEntityModifiers.Static))
                return null;
            return Parameters[0];
        }

        protected override void Init()
        {
            base.Init();
            Scope = new CodeBlock(DeclarationPosition, this, Class);
        }

        public static bool SignatureEquals(Method src, Method dst)
        {
            if (src.Name != dst.Name)
                return false;

            if (src.Parameters.Count != dst.Parameters.Count)
                return false;

            for (var i = 0; i < src.Parameters.Count; i++)
            {
                var srcType = src.Parameters[i].TypeInfo;
                var dstType = dst.Parameters[i].TypeInfo;

                if (ReferenceEquals(srcType, dstType))
                    continue;

                if (srcType.Dimensions != dstType.Dimensions)
                    return false;

                var srcPath = srcType.ClassPath;
                var dstPath = dstType.ClassPath;

                if (srcPath.Count != dstPath.Count)
                    return false;

                for (var j = 0; j < srcPath.Count; j++)
                {
                    if (srcPath[j] != dstPath[j])
                        return false;
                }
            }

            return true;
        }

        public void AddLocal(Variable variable)
        {
            variable.Index = localsCount++;
            localVariables.Add(variable);
        }
    }
}
