using System;
using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages.Tokenization;

namespace Compiler
{

    /*
     * Compiler 2.0
     * sizeof(char) == sizeof(short) == sizeof(int16) == 2
     *
     * Valid digits:
     *  123
     *  123.456
     *  123u
     *  123ul
     *  123f
     *  123.0f
     *  0xCAFE
     *  0127
     *  0b011100110
     * Types:
     *  int
     *  string[]
     *  MyClass
     *  MyClass[][]
     *
     *
     *
     *
     *
    */

    [Serializable]
    public class InternalException : Exception
    {
        public SourcePosition Position { get; }

        public InternalException(string message, SourcePosition position = null)
            : base(message) 
        {
            Position = position;
        }
    }

    public interface IDirective
    {
    }

    public class DirectiveList : List<IDirective>
    {
    }

    public class Metadata : IDirective
    {
        public string Key;
        public DataType Type;
        public object Value;
        public bool Compilable = true;
    }

    public class MetadataList : List<Metadata>
    {

    }

    public class RuntimeMetadata : Metadata
    {
        public string Prefix;
    }
}

