namespace Compiler.Stages.CodeGeneration;

public class IRLabel(int id)
{
    public string Name => $"IR_{id}";

    public override string ToString()
    {
        return Name;
    }
}