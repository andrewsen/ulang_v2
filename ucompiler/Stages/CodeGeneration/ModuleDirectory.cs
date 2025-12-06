using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Compiler;

namespace Compiler.Stages.CodeGeneration;

record DirectoryRow(
    ModuleTableType Type,
    byte[] Table
);

public class ModuleFileWriter(ModuleHeader header)
{
    private readonly ModuleHeader header = header;

    private readonly List<DirectoryRow> directoryRows = [];

    public void AddTable(ModuleTableType type, byte[] table)
    {
        directoryRows.Add(new(type, table));
    }

    public void WriteToFile(string filename)
    {
        var headerBytes = header.Create();
        var directory = CreateDirectory((uint)headerBytes.Length);

        using var outputFile = new FileStream(filename, FileMode.Create, FileAccess.Write);

        outputFile.Write(headerBytes);
        outputFile.Write(directory);
        foreach (var row in directoryRows)
        {
            outputFile.Write(row.Table);
        }
    }

    private byte[] CreateDirectory(uint initialOffset)
    {
        int tableSize = directoryRows.Count * 5; // 1 byte of type + 4 bytes offset
        uint tableOffset = initialOffset + (uint)tableSize;

        int rowOffset = 0;
        byte[] result = new byte[tableSize];
        foreach (var row in directoryRows)
        {
            var offsetBytes = BitConverter.GetBytes(tableOffset);

            result[rowOffset++] = (byte)row.Type;
            Buffer.BlockCopy(offsetBytes, 0, result, rowOffset, offsetBytes.Length);
            rowOffset += offsetBytes.Length;
            tableOffset += (uint)row.Table.Length;
        }

        return result;
    }
}