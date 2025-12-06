using System;
using System.Collections.Generic;
using Compiler.Stages.Tokenization;

namespace Compiler.Logger;

public delegate void ErrorLimitReachedDelegate();

public static class InfoProvider
{
    private static readonly List<Info> infoList = [];

    private static int errorCount = 0;

    public static event ErrorLimitReachedDelegate ErrorLimitReached;

    public static int ErrorLimit { get; set; }

    public static bool HasErrors => errorCount != 0;

    public static void AddFatal(string what, ExceptionType ex) {
        Add(InfoType.Error, what, ex, SourcePosition.None);
        errorCount++;
        ErrorLimitReached?.Invoke();
    }

    public static void AddFatal(string what, ExceptionType ex, SourcePosition where) {
        Add(InfoType.Error, what, ex, where);
        errorCount++;
        ErrorLimitReached?.Invoke();
    }

    public static void AddError(string what, ExceptionType ex, SourcePosition where) {
        Add(InfoType.Error, what, ex, where);
        errorCount++;
        if (errorCount > ErrorLimit)
            ErrorLimitReached?.Invoke();
    }

    public static void AddWarning(string what, ExceptionType ex, SourcePosition where) {
        Add(InfoType.Warning, what, ex, where);
    }

    public static void AddInfo(string what, ExceptionType ex, SourcePosition where) {
        Add(InfoType.Info, what, ex, where);
    }

    public static void Add(InfoType type, string what, ExceptionType ex, SourcePosition where) {
        infoList.Add(new Info(type, what, ex, where));
    }

    public static void Print() {
        if (infoList.Count == 0)
            Console.WriteLine("No errors");
        foreach (var i in infoList)
        {
            var color = Console.ForegroundColor;
            switch (i.Type) {
                case InfoType.Error:
                    Console.ForegroundColor = ConsoleColor.Red;
                    break;
                case InfoType.Warning:
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    break;
                case InfoType.Info:
                    Console.ForegroundColor = ConsoleColor.DarkGreen;
                    break;
            }
            Console.Write($"{i.Type} ");
            Console.ForegroundColor = ConsoleColor.DarkMagenta;
            Console.WriteLine($"{i.ExceptionType}: {i.What}");
            Console.ForegroundColor = color;
            if (i.Where is not null && i.Where != SourcePosition.None)
                Console.WriteLine($"at {i.Where}");
        }
    }
}

