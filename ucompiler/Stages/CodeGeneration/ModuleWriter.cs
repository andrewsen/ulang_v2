using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration;


public class ModuleWriter : ICompilationStage
{
    private CompilerContext context;
    private StreamWriter outStream;

    public void Process(CompilerContext context)
    {
        this.context = context;
        if (!context.HasState<IEnumerable<FileNode>>())
        {
            InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
        }
        var fileNodes = context.GetState<IEnumerable<FileNode>>();

        var outFile = File.Create(context.OutBinaryFile);
        outStream = new(outFile);

        foreach (var file in fileNodes)
        {
            foreach (var entity in file.Children)
            {
                WriteTopLevelEntity(entity);
            }
        }
        outStream.Close();
        outFile.Close();
    }

    private void WriteTopLevelEntity(ITopLevelEntity entity)
    {
        if (entity is ClassEntity clazz)
        {
            WriteClass(clazz);
        }
    }

    private void WriteClass(ClassEntity clazz)
    {
        //WriteScope(clazz.Scope);
        outStream.Write($"class {clazz.Name}");
        if (clazz.Parent is not null)
        {
            outStream.WriteLine($" : {clazz.Parent.Name}");
        }
    }
}