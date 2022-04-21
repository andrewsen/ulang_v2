namespace Compiler.Stages
{
    public interface ICompilationStage
    {
        void Process(CompilerContext context);
    }
}