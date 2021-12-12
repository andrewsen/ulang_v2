namespace Compiler.Stages.Tokenization
{
public interface ITokenStream
{
    SourceHolder SourceHolder { get; }

    bool IsEof { get; }
    Token Current { get; }

    ITokenStream Skip();

    ITokenStream Skip(int count);

    ITokenStream PushBack();

    Token Next();

    Token Previous();
}
}