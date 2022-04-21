using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages;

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

