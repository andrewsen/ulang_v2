using System;
using System.Collections.Generic;
using Compiler.Stages.Parsing.Entities;

namespace Compiler;

public class CompilerContext
{
    private static CompilerContext context;
    private readonly Dictionary<Type, object> state = [];

    public bool AllowBuiltins = false;
    public bool SaveAsm = false;
    public bool WriteIntermediateInfo = false;
    public bool PureBuild = false;
    public bool OnlyProduceAsmSource = false;
    public bool RunAssembler = false;
    public string OutInfoFile = null;
    public string OutBinaryFile = null;
    public List<string> Sources = [];
    public List<string> Defines = [];

    public ModuleFlags ModuleFlags = ModuleFlags.Empty;
    public Method Entrypoint = null;

    public Version ModuleVersion = new(0, 0, 1);

    public Version CompilerVersion = new(0, 1);

    public Version TargetRuntimeVersion = new(0, 1);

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

    public static CompilerContext Context
    {
        get
        {
            context ??= new();
            return context;
        }
    }
}
