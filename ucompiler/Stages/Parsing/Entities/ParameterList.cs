using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;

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
            var result = string.Join(", ", this.SkipThis());
            return result;
        }

        public IEnumerable<Parameter> SkipThis()
        {
            return this.Skip(1);
        }
    }
}
