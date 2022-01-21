using System.Collections.Generic;

namespace Compiler.Stages.Parsing.Entities
{
    public class ParameterList : List<Parameter>
    {
        public ParameterList()
        {
        }

        public ParameterList(IEnumerable<Parameter> paramList)
            : base(paramList)
        {

        }

        public override string ToString()
        {
            var result = string.Join(", ", this);
            return result;
        }
    }
}
