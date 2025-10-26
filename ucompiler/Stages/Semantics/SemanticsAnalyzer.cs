using System.Xml.Linq;
using System.Linq;
using System;
using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Tokenization;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Parsing.Expressions;
using System.Runtime.Serialization;
using Compiler.Stages.Parsing;
using System.IO;
using Compiler.Stages.Semantics.Extensions;
using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;
using Compiler.Stages.Parsing.Statements;
using Compiler;
using Compiler.Stages.Semantics;
using Compiler.Stages.Semantics.Analyzers;

namespace Compiler.Stages.Semantics;

public class SemanticsAnalyzer : ICompilationStage
{
    private readonly TypeRegistry typeRegistry = new();

    public void Process(CompilerContext context)
    {
        if (!context.HasState<IEnumerable<FileNode>>())
        {
            InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
        }
        var fileNodes = context.GetState<IEnumerable<FileNode>>();

        List<FileAnalyzer> fileAnalyzers = fileNodes.Select(file => new FileAnalyzer(file, typeRegistry)).ToList();

        foreach (var fileAnalyzer in fileAnalyzers)
            fileAnalyzer.RegisterClasses();

        foreach (var fileAnalyzer in fileAnalyzers)
            fileAnalyzer.InitializeMembersTypes();

        foreach (var fileAnalyzer in fileAnalyzers)
            fileAnalyzer.VerifyAndUpdateAst();

        // Build SSA representation so later stages can operate on a side-effect free view of the program.
        // var ssaTransformer = new SsaTransformer();
        // var ssaModule = ssaTransformer.Transform(fileNodes);
        // context.SetState(ssaModule);
    }
}
