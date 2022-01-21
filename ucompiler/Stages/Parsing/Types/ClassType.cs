using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Types
{
    public class ClassType : IType
    {
        public List<string> Namespace { get; } = new();

        public string Name { get; }

        public ClassEntity Entity { get; init; }

        public DataType Type => DataType.Class;

        public ClassType(string name)
        {
            Name = name;
        }

        public bool Equals(IType other)
        {
            if (other is not ClassType otherClass)
                return false;
            return Enumerable.SequenceEqual(Namespace, otherClass.Namespace) && Name == otherClass.Name;
        }
    }
}