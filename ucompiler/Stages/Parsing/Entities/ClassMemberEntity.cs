using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing.Entities
{
    public class ClassMemberEntity : IClassElement
    {
        public int Index { get; set; } = -1;
        public AccessModifier AccessModifier { get; set; }

        public ClassEntityModifiers EntityModifiers { get; set; }

        public ClassEntity Class { get; set; }

        public AttributeList AttributeList { get; set; }

        public Token Name { get; set; }

        public TypeInfo TypeInfo { get; set; }

        public IType Type{ get; set; }

        public SourcePosition DeclarationPosition { get; set; }

        protected virtual void Init() 
        {

        }

        public T Create<T>() where T : ClassMemberEntity, new()
        {
            T entity = new()
            {
                Index = Index,
                AttributeList = AttributeList,
                Name = Name,
                TypeInfo = TypeInfo,
                EntityModifiers = EntityModifiers,
                AccessModifier = AccessModifier,
                DeclarationPosition = DeclarationPosition,
                Class = Class
            };
            entity.Init();
            return entity;
        }
    }
}
