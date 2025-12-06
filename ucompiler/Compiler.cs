using System.Collections.Generic;
using Compiler.Stages;
using ucompiler.Logger;

namespace Compiler
{
    public class Compiler(CompilerContext context)
    {
        private readonly CompilerContext context = context;
        private readonly List<ICompilationStage> stages = new();

        public void Compile()
        {
            try
            {
                foreach (var stage in stages)
                {
                    stage.Process(context);
                }
            }
            catch (InternalException e)
            {
                InfoProvider.AddFatal(e.Message, ExceptionType.InternalError, e.Position);
            }
        }

        public Compiler AddStage(ICompilationStage stage)
        {
            stages.Add(stage);
            return this;
        }
    }
}

