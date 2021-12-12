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
        public InternalException(string message)
            : base(message) { }
    }

    public interface IDirective
    {
    }

    public class DirectiveList : List<IDirective>
    {
    }

    public class ClassList : List<ClassEntity>
    {
        public ClassEntity Find(Token token) {
            return Find(token.Representation, token.Position);
        }

        public ClassEntity Find(string name, SourcePosition position) {
            var res = Find(c => c.Name == name);
            if (res is null)
                InfoProvider.AddFatal($"Class `{name}` not found", ExceptionType.ClassNotFound, position);
            return res;
        }
    }

    public class Metadata : IDirective
    {
        public string Key;
        public DataTypes Type;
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

    public class CompilerConfig
    {
        public bool AllowBuiltins = false;
        public bool SaveAsm = false;
        public bool WriteIntermediateInfo = false;
        public bool PureBuild = false;
        public bool OnlyProduceAsmSource = false;
        public bool RunAssembler = false;
        public bool DebugBuild = false;
        public string OutInfoFile = null;
        public string OutBinaryFile = null;
        public BinaryType BinaryType = BinaryType.Executable;
        public List<string> Sources = new List<string>();
        public List<string> Defines = new List<string>();
    }
}

