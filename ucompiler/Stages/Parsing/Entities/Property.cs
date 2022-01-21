namespace Compiler.Stages.Parsing.Entities
{
    public class Property : Field
    {
        public Method Getter {get; set; }
        public Method Setter {get; set; }
    }
}
