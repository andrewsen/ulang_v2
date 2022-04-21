using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using Compiler.Stages.Parsing.Entities;

namespace Compiler.Stages.Parsing.Types
{
    public class ClassType : IType
    {
        public List<string> FullName { get; init; }

        public string Name { get; }

        public ClassEntity Entity { get; init; }

        public DataType Type => DataType.Class;

        public ClassType(ClassEntity classEntity)
        {
            Entity = classEntity;
            Name = Entity.Name;

            // TODO: Add namespaces support
            FullName = new() { Entity.Name };
        }

        public bool Equals(IType other)
        {
            if (other is not ClassType otherClass)
                return false;
            return Enumerable.SequenceEqual(FullName, otherClass.FullName) && Name == otherClass.Name;
        }
    }
}