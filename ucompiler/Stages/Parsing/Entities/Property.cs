namespace Compiler.Stages.Parsing.Entities
{
    public class Property : Field
    {
        public Field BackingField { get; set; } = null;
        public Method Getter { get; set; } = null;
        public Method Setter { get; set; } = null;
    }
}
