using System;
using System.Collections.Generic;
using Compiler.Logger;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing;
using Compiler.Stages.Semantics;
using System.Threading.Tasks;
using Compiler.Stages.CodeGeneration;

namespace Compiler
{
    class MainClass
    {
        public static void Main(string[] args)
        {
            Compiler compiler = new(new CompilerContext()
            {
                OutInfoFile = args[1],
                Sources = [args[0]]
            });

            InfoProvider.ErrorLimitReached += () =>
            {
                InfoProvider.Print();
                Environment.Exit(1);
            };

            compiler
                .AddStage(new Tokenizer())
                .AddStage(new Parser())
                .AddStage(new SemanticsAnalyzer())
                .AddStage(new AstPrinter())
                .AddStage(new CodeGenerator())
                .AddStage(new CodeGenAsmBackend())
                //.AddStage(new Optimizer())
                //.AddStage(new ModuleWriter())
                .Compile();

            InfoProvider.Print();
        }
    }
}