namespace Compiler.Stages.Tokenization
{
    public interface ICompilationStage
    {
        void Process(CompilerContext context);
    }
}