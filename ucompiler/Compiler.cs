using System.Security.AccessControl;
using System.Security.Principal;
using System.Reflection.Metadata;
using System.Security.Authentication.ExtendedProtection;
using System.IO;

using static Compiler.Stages.Tokenization.Alphabet;
using System.Collections.Generic;
using System.Security.Cryptography;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing;
using ucompiler.Stages.Parsing;
using System.Threading.Tasks.Dataflow;

namespace Compiler
{
    public class Compiler
    {
        private readonly CompilerContext context;
        private readonly List<ICompilationStage> stages = new();

        public Compiler(CompilerContext context)
        {
            this.context = context;
        }

        public void Compile()
        {
            foreach (var stage in stages)
            {
                stage.Process(context);
            }
        }

        public Compiler AddStage(ICompilationStage stage)
        {
            stages.Add(stage);
            return this;
        }
    }
}

