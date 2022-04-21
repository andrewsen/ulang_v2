using System;
using System.Collections.Generic;

namespace Compiler;

public class CompilerContext
{
    private readonly Dictionary<Type, object> state = new();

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
    public List<string> Sources = new();
    public List<string> Defines = new();

    public T GetState<T>() where T : class
    {
        return state[typeof(T)] as T;
    }

    public void SetState<T>(T data) where T : class
    {
        state.Add(typeof(T), data);
    }

    public bool HasState<T>() where T : class
    {
        return state.ContainsKey(typeof(T));
    }
}
