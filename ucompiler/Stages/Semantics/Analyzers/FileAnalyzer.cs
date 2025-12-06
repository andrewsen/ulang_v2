using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Semantics;
using ucompiler.Logger;

namespace Compiler.Stages.Semantics.Analyzers;

public class FileAnalyzer : AnalyzerBase
{
    private readonly FileNode file;
    readonly List<ClassAnalyzer> classAnalyzers = new();

    public FileAnalyzer(FileNode file, TypeRegistry globalTypeRegistry)
    {
        this.file = file;
        this.typeRegistry = globalTypeRegistry;
    }

    public void RegisterClasses()
    {
        // TODO: Imports also to load here
        foreach (var topLevelEntity in file.Children)
        {
            if (topLevelEntity is ClassEntity clazz)
            {
                typeRegistry.AddClass(clazz);
                classAnalyzers.Add(new ClassAnalyzer(clazz, typeRegistry));
            }
            else
            {
                InfoProvider.AddError($"Found unsupported toplevel entity `{topLevelEntity.GetType().Name}` with name `{topLevelEntity.Name}`",
                    ExceptionType.InternalError,
                    topLevelEntity.DeclarationPosition);
            }
        }
    }

    public void InitializeMembersTypes()
    {
        // Parallel.ForEach(
        //     classAnalyzers.AsParallel(),
        //     analyzer => analyzer.AssignTypesInClassMembers()
        // );
        foreach (var analyzer in classAnalyzers)
            analyzer.AssignTypesInClassMembers();
    }

    public void VerifyAndUpdateAst()
    {
        // Parallel.ForEach(
        //     classAnalyzers.AsParallel(),
        //     analyzer => analyzer.Verify()
        // );
        foreach (var analyzer in classAnalyzers)
            analyzer.Verify();
    }
}