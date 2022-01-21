namespace Compiler.Stages.Parsing.Entities
{
    public interface IClassElement : INamedEntity
    {
        AccessModifier AccessModifier { get; }

        ClassEntityModifiers EntityModifiers { get; }

        ClassEntity Class { get; }
    }
}
