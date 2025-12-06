using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Compiler.Logger;
using Compiler.Stages.Parsing.Entities;
using Compiler.Stages.Parsing.Types;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.CodeGeneration;

public record struct ClassTableRecord(
    IndexWrapper ClassNameRef,
    uint Flags,
    uint ParentClassRef,
    uint AttributesRef,
    uint StaticFieldsIdx,
    uint FieldsIdx,
    uint MethodsIdx,
    uint PropertiesIdx
)
{
    public const int RECORD_SIZE = 32;
}

public record struct FieldTableRecord(
    IndexWrapper NameRef,
    IndexWrapper SignatureRef,
    uint Flags,
    IndexWrapper AttributesRef
)
{
    public const int RECORD_SIZE = 16;
}

public record struct MethodTableRecord(
    uint Flags,
    IndexWrapper SignatureRef,
    IndexWrapper AttributesRef,
    uint BytecodeStart
)
{
    public const int RECORD_SIZE = 16;
}

public record struct PropertyTableRecord(
    IndexWrapper NameRef,
    uint Flags,
    IndexWrapper AttributesRef,
    uint BackingFieldRef,
    uint GetterRef,
    uint SetterRef
)
{
    public const int RECORD_SIZE = 24;
}

public record struct ExternalTypeTableRecord(
    IndexWrapper ModuleNameRef,
    IndexWrapper NameRef,
    IndexWrapper NamespaceRef
)
{
    public const uint RECORD_SIZE = 12;
}

public record struct ModuleHeader(
    byte[] Magic, // "SUL"2 = 4 bytes
    IndexWrapper ModuleNameRef,
    ulong ModuleVersion, // <2.major><2.minor><4.build>
    ushort CompilerVersion, // <1.major><1.minor>
    ushort TargetRTVersion, // <1.major><1.minor>
    ushort Flags,
    uint EntrypointRef // can be 0
    // ^ 22 bytes
)
{
    public const uint SIZE = 32;

    public readonly byte[] Create()
    {
        byte[] result = [
            .. Magic,
            .. ModuleNameRef.Bytes,
            .. BitConverter.GetBytes(ModuleVersion),
            .. BitConverter.GetBytes(CompilerVersion),
            .. BitConverter.GetBytes(TargetRTVersion),
            .. BitConverter.GetBytes(Flags),
            .. BitConverter.GetBytes(EntrypointRef),
            .. new byte[6]
        ];

        return result;
    }
}

public record struct TablesState(
    uint FieldsCount,
    uint MethodsCount,
    uint PropertiesCount,
    uint ClassCount
);

public class IndexWrapper(int idx)
{
    public int Index { get; set; } = idx;
    public uint Address { get; set; } = 0;
    public byte[] Bytes => BitConverter.GetBytes(Address);
}

public class BlobWrapper(BlobType type)
{
    private const int BLOB_HEADER_SIZE = 3; // Blob type byte + uint16 blob size
    private readonly List<Func<byte[]>> generators = [];

    public void Add(Func<byte[]> generator)
    {
        generators.Add(generator);
    }

    public byte[] Create()
    {
        if (generators.Count == 0)
            return [];

        var chunkResults = new byte[generators.Count][];
        int totalLength = 0;

        for (int i = 0; i < generators.Count; i++)
        {
            var chunk = generators[i]();
            chunkResults[i] = chunk;
            totalLength += chunk.Length;
        }

        if (totalLength == 0)
            return [];

        var result = new byte[totalLength + BLOB_HEADER_SIZE];
        int offset = BLOB_HEADER_SIZE;
        var blobSizeBytes = BitConverter.GetBytes((ushort)totalLength);
        result[0] = (byte)type;
        result[1] = blobSizeBytes[0];
        result[2] = blobSizeBytes[1];

        for (int i = 0; i < chunkResults.Length; i++)
        {
            var chunk = chunkResults[i];
            if (chunk.Length == 0)
            {
                continue;
            }

            Buffer.BlockCopy(chunk, 0, result, offset, chunk.Length);
            offset += chunk.Length;
        }

        return result;
    }
}

public class ModuleContext : IModuleContext
{
    private readonly Dictionary<string, (ClassEntity, uint)> orderedClassList = [];
    private readonly Dictionary<string, IndexWrapper> strings = [];
    private readonly List<(BlobWrapper, IndexWrapper)> blobs = [];
    private readonly List<ExternalTypeTableRecord> importedTypeTable = [];

    private readonly List<ClassTableRecord> classTable = [];
    private readonly List<FieldTableRecord> fieldsTable = [];
    private readonly List<(MethodTableRecord, Method)> methodsTable = [];
    private readonly List<PropertyTableRecord> propertiesTable = [];

    private readonly CompilerContext context = CompilerContext.Context;
    private readonly int[] userStringsMap;
    private int stringIndex = 0;

    public ModuleContext()
    {
        var userStringsCount = CompilerContext.Context.GetState<UserStringsSet>().Strings.Count;
        userStringsMap = new int[userStringsCount];
    }

    public void Process()
    {
        if (!context.HasState<IEnumerable<FileNode>>())
        {
            InfoProvider.AddFatal("No AST found. Compilation terminated", ExceptionType.InternalError, SourcePosition.None);
        }
        var fileNodes = context.GetState<IEnumerable<FileNode>>();

        int classIndex = 0;
        foreach (var file in fileNodes)
        {
            foreach (var entity in file.Children)
            {
                switch (entity)
                {
                    case ClassEntity clazz:
                        orderedClassList.Add(clazz.Name, (clazz, (uint)classIndex++));
                        break;
                }
            }
        }

        foreach (var (clazz, _) in orderedClassList.Values)
        {
            PutClass(clazz);
        }

        GenerateModuleFile();
    }

    private void GenerateModuleFile()
    {
        ModuleHeader header = new(
            Magic: [.. Encoding.ASCII.GetBytes("SUL"), 2],
            ModuleNameRef: PutString(context.OutBinaryFile),
            ModuleVersion: VersionFullBytes(context.ModuleVersion),
            CompilerVersion: VersionShortBytes(context.TargetRuntimeVersion),
            TargetRTVersion: VersionShortBytes(context.TargetRuntimeVersion),
            Flags: (ushort)context.ModuleFlags,
            EntrypointRef: (uint)(context.Entrypoint?.Index ?? 0)
        );

        var userStrings = EmitUserStringsAndUpdateIndices();
        var strings = EmitStringsAndUpdateIndices();
        var blobsBytes = EmitBlobsAndUpdateIndices();

        var classTableBytes = EmitClassTable();
        var fieldsTableBytes = EmitFieldsTable();
        var methodsTableBytes = EmitMethodsTable();
        var propertiesTableBytes = EmitPropertiesTable();

        var bytecode = EmitBytecode();

        ModuleFileWriter writer = new(header);
        writer.AddTable(ModuleTableType.CLASS, classTableBytes);
        writer.AddTable(ModuleTableType.FIELD, fieldsTableBytes);
        writer.AddTable(ModuleTableType.METHOD, methodsTableBytes);
        writer.AddTable(ModuleTableType.PROPERTY, propertiesTableBytes);
        writer.AddTable(ModuleTableType.BYTECODE, bytecode);
        writer.AddTable(ModuleTableType.STRINGS, strings);
        writer.AddTable(ModuleTableType.US, userStrings);
        writer.AddTable(ModuleTableType.BLOB, blobsBytes);

        writer.WriteToFile(context.OutBinaryFile);
    }

    private byte[] EmitBlobsAndUpdateIndices()
    {
        List<byte[]> blobsBytes = [];
        int size = 0;
        foreach (var (blob, idx) in blobs)
        {
            var bytes = blob.Create();
            size += bytes.Length;
            blobsBytes.Add(bytes);
        }

        var result = new byte[size];
        int resultOffset = 0;
        foreach (var blobBytes in blobsBytes)
        {
            Buffer.BlockCopy(blobBytes, 0, result, 0, resultOffset);
            resultOffset += blobBytes.Length;
        }
        return result;
    }

    private byte[] EmitClassTable()
    {
        var result = new byte[classTable.Count * ClassTableRecord.RECORD_SIZE];
        for (int i = 0; i < classTable.Count; ++i)
        {
            var rec = classTable[i];
            var classNameRef = rec.ClassNameRef.Bytes;
            var flags = BitConverter.GetBytes(rec.Flags);
            var parentClassRef = BitConverter.GetBytes(rec.ParentClassRef);
            var attributesRef = BitConverter.GetBytes(rec.AttributesRef);
            var staticFieldsIdx = BitConverter.GetBytes(rec.StaticFieldsIdx);
            var fieldsIdx = BitConverter.GetBytes(rec.FieldsIdx);
            var methodsIdx = BitConverter.GetBytes(rec.MethodsIdx);
            var propertiesIdx = BitConverter.GetBytes(rec.PropertiesIdx);

            int offset = 0;
            Buffer.BlockCopy(classNameRef, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, classNameRef.Length); offset += classNameRef.Length;
            Buffer.BlockCopy(flags, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, flags.Length); offset += flags.Length;
            Buffer.BlockCopy(parentClassRef, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, parentClassRef.Length); offset += parentClassRef.Length;
            Buffer.BlockCopy(attributesRef, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, attributesRef.Length); offset += attributesRef.Length;
            Buffer.BlockCopy(staticFieldsIdx, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, staticFieldsIdx.Length); offset += staticFieldsIdx.Length;
            Buffer.BlockCopy(fieldsIdx, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, fieldsIdx.Length); offset += fieldsIdx.Length;
            Buffer.BlockCopy(methodsIdx, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, methodsIdx.Length); offset += methodsIdx.Length;
            Buffer.BlockCopy(propertiesIdx, 0, result, i * ClassTableRecord.RECORD_SIZE + offset, propertiesIdx.Length);
        }
        return result;
    }

    private byte[] EmitFieldsTable()
    {
        var result = new byte[fieldsTable.Count * FieldTableRecord.RECORD_SIZE];
        for (int i = 0; i < fieldsTable.Count; ++i)
        {
            var rec = fieldsTable[i];
            var nameRef = rec.NameRef.Bytes;
            var signatureRef = rec.SignatureRef.Bytes;
            var flags = BitConverter.GetBytes(rec.Flags);
            var attributesRef = rec.AttributesRef.Bytes;

            int offset = 0;
            Buffer.BlockCopy(nameRef, 0, result, i * FieldTableRecord.RECORD_SIZE + offset, nameRef.Length); offset += nameRef.Length;
            Buffer.BlockCopy(signatureRef, 0, result, i * FieldTableRecord.RECORD_SIZE + offset, signatureRef.Length); offset += signatureRef.Length;
            Buffer.BlockCopy(flags, 0, result, i * FieldTableRecord.RECORD_SIZE + offset, flags.Length); offset += flags.Length;
            Buffer.BlockCopy(attributesRef, 0, result, i * FieldTableRecord.RECORD_SIZE + offset, attributesRef.Length);
        }
        return result;
    }

    private byte[] EmitMethodsTable()
    {
        var result = new byte[methodsTable.Count * MethodTableRecord.RECORD_SIZE];
        for (int i = 0; i < methodsTable.Count; ++i)
        {
            var rec = methodsTable[i].Item1;
            var signatureRef = rec.SignatureRef.Bytes;
            var flags = BitConverter.GetBytes(rec.Flags);
            var attributesRef = rec.AttributesRef.Bytes;
            var bytecodeStart = BitConverter.GetBytes(rec.BytecodeStart);

            int offset = 0;
            Buffer.BlockCopy(signatureRef, 0, result, i * MethodTableRecord.RECORD_SIZE + offset, signatureRef.Length); offset += signatureRef.Length;
            Buffer.BlockCopy(flags, 0, result, i * MethodTableRecord.RECORD_SIZE + offset, flags.Length); offset += flags.Length;
            Buffer.BlockCopy(attributesRef, 0, result, i * MethodTableRecord.RECORD_SIZE + offset, attributesRef.Length); offset += attributesRef.Length;
            Buffer.BlockCopy(bytecodeStart, 0, result, i * MethodTableRecord.RECORD_SIZE + offset, bytecodeStart.Length);
        }
        return result;
    }

    private byte[] EmitPropertiesTable()
    {
        var result = new byte[propertiesTable.Count * PropertyTableRecord.RECORD_SIZE];
        for (int i = 0; i < propertiesTable.Count; ++i)
        {
            var rec = propertiesTable[i];
            var nameRef = rec.NameRef.Bytes;
            var flags = BitConverter.GetBytes(rec.Flags);
            var attributesRef = rec.AttributesRef.Bytes;
            var backingFieldRef = BitConverter.GetBytes(rec.BackingFieldRef);
            var getterRef = BitConverter.GetBytes(rec.GetterRef);
            var setterRef = BitConverter.GetBytes(rec.SetterRef);

            int offset = 0;
            Buffer.BlockCopy(nameRef, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, nameRef.Length); offset += nameRef.Length;
            Buffer.BlockCopy(flags, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, flags.Length); offset += flags.Length;
            Buffer.BlockCopy(attributesRef, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, attributesRef.Length); offset += attributesRef.Length;
            Buffer.BlockCopy(backingFieldRef, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, backingFieldRef.Length); offset += backingFieldRef.Length;
            Buffer.BlockCopy(getterRef, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, getterRef.Length); offset += getterRef.Length;
            Buffer.BlockCopy(setterRef, 0, result, i * PropertyTableRecord.RECORD_SIZE + offset, setterRef.Length);
        }
        return result;
    }

    private byte[] EmitUserStringsAndUpdateIndices()
    {
        List<byte[]> stringsBytes = [];
        var userStrings = CompilerContext.Context.GetState<UserStringsSet>().Strings;
        int offset = 0;
        foreach (var str in userStrings.Keys)
        {
            var rawStr = Encoding.UTF8.GetBytes(str);
            int size = rawStr.Length + 1;
            var sizeBytes = BitConverter.GetBytes(size);

            var strBytes = new byte[size + 4];
            Buffer.BlockCopy(sizeBytes, 0, strBytes, 0, sizeBytes.Length);
            Buffer.BlockCopy(rawStr, 0, strBytes, sizeBytes.Length - 1, rawStr.Length);
            strBytes[^1] = 0;

            userStringsMap[userStrings[str]] = offset;
            offset += strBytes.Length;
            stringsBytes.Add(strBytes);
        }

        var result = new byte[offset];
        int resultOffset = 0;
        foreach (var strBytes in stringsBytes)
        {
            Buffer.BlockCopy(strBytes, 0, result, 0, resultOffset);
            resultOffset += strBytes.Length;
        }
        return result;
    }

    private byte[] EmitStringsAndUpdateIndices()
    {
        List<byte[]> stringsBytes = [];
        int offset = 0;
        foreach (var str in strings.Keys)
        {
            var rawStr = Encoding.UTF8.GetBytes(str);
            int size = rawStr.Length + 1;

            var strBytes = new byte[size];
            Buffer.BlockCopy(rawStr, 0, strBytes, 0, rawStr.Length);
            strBytes[^1] = 0;

            strings[str].Address = (uint)offset;
            offset += strBytes.Length;
            stringsBytes.Add(strBytes);
        }

        var result = new byte[offset];
        int resultOffset = 0;
        foreach (var strBytes in stringsBytes)
        {
            Buffer.BlockCopy(strBytes, 0, result, 0, resultOffset);
            resultOffset += strBytes.Length;
        }
        return result;
    }

    private byte[] EmitBytecode()
    {
        List<byte[]> bytecodeByMethod = [];
        int offset = 0;

        for (int i = 0; i < methodsTable.Count; ++i)
        {
            var (rec, method) = methodsTable[i];
            if (!method.EntityModifiers.HasFlag(ClassEntityModifiers.Native))
            {
                var methodGenerator = new MethodGenerator(method, new BytecodeGenerator(this));
                var generated = methodGenerator.Generate() as BytecodeRepresentation;
                var methodBytecode = generated.Bytes;
                bytecodeByMethod.Add(methodBytecode);
                rec.BytecodeStart = 0x80000000 | (uint)offset;
                offset += methodBytecode.Length;
            }
        }

        var bytecode = new byte[offset];

        int resultOffset = 0;
        for (int i = 0; i < bytecodeByMethod.Count; i++)
        {
            var chunk = bytecodeByMethod[i];
            if (chunk.Length == 0)
            {
                continue;
            }

            Buffer.BlockCopy(chunk, 0, bytecode, resultOffset, chunk.Length);
            resultOffset += chunk.Length;
        }
        return bytecode;
    }

    public void PutClass(ClassEntity clazz)
    {
        /*
        Class record

        0-3     : class name #Strings ref (i32)
        4-7     : flag bits:
                    0-1 : private[00]|<reserved>[01]|pubic[10]|internal[11]
                    2-3 : none[00]|abstract[01]|static[10]|final[11]
                    4-31: reserved[0..0]
        8-11    : 0x0 or (0x10000000 | parent class #Types ref (i32))
        12-15   : #Attributes ref
        16-19   : fields IDX (1st field)
        20-23   : non-static fields IDX (1st field)
        24-27   : properties IDX (1st prop)
        28-31   : methods IDX (1st method)

        =========================================
        [
        static fields:
            0-3     : name #Strings ref (i32)
            4-7     : #Types ref (i32)
            8-11    : flag bits:
                        0-1 : private[00]|protected[01]|pubic[10]|internal[11]
                        2   : static = 1
                        3   : const
                        4-31: reserved[0..0]
            12-15   : #Attributes ref
        ]
        [
        non-static fields:
            0-3     : name #Strings ref (i32)
            4-7     : #Types ref (i32)
            8-11    : flag bits:
                        0-1 : private[00]|protected[01]|pubic[10]|internal[11]
                        2   : static = 0
                        3   : const
                        4-31: reserved[0..0]
            12-15   : #Attributes ref
        ]
        [
        properties:
            0-3     : name #Strings ref (i32)
            4-7     : #Types ref (i32)
            8-11    : flag bits:
                        0-1 : private[00]|protected[01]|pubic[10]|internal[11]
                        2   : static = 0
                        3   : const
                        4-31: reserved[0..0]
            12-15   : #Attributes ref
            16-19   : 0x0 or (0x80000000 | Backing field IDX)
            20-23   : 0x0 or (0x80000000 | Getter IDX)
            24-27   : 0x0 or (0x80000000 | Setter IDX)
        ]
        [
        methods:
            0-3     : name #Strings ref (i32)
            4-7     : #Types ref (i32)
            8-11    : flag bits:
                        0-1 : private[00]|protected[01]|pubic[10]|internal[11]
                        2   : static
                        3   : const
                        4-31: reserved[0..0]
            12-15   : #Attributes ref
            16-19   : #Signatures ref
            20-23   : bytecode start
        ]
        */
        TablesState tablesState = new()
        {
            FieldsCount = (uint)fieldsTable.Count,
            MethodsCount = (uint)methodsTable.Count,
            PropertiesCount = (uint)propertiesTable.Count,
            ClassCount = (uint)classTable.Count,
        };

        ClassTableRecord rec = new()
        {
            ClassNameRef = PutString(clazz.Name),
            Flags = (uint)clazz.Scope,
            ParentClassRef = 0,
            AttributesRef = 0,
            StaticFieldsIdx = PutStaticFields(clazz),
            FieldsIdx = PutNonStaticFields(clazz),
            MethodsIdx = PutMethods(clazz),
            PropertiesIdx = PutProperties(clazz, tablesState),
        };

        classTable.Add(rec);
    }

    private uint PutProperties(ClassEntity clazz, TablesState tablesState)
    {
        var props = clazz.SymbolTable.Properties.ToList();
        if (props.Count == 0)
            return 0;

        uint index = 0x80000000 | (uint)props.Count;

        foreach (var p in props)
        {
            uint flags = ((uint)p.AccessModifier)
                | GetIsStaticBit(p) << 2
                | GetIsConstBit(p) << 3
                | GetIsNativeBit(p) << 4;

            uint backingFieldIdx = 0;
            uint getterIdx = 0;
            uint setterIdx = 0;

            if (p.BackingField is not null)
                backingFieldIdx = 0x80000000 | (uint)(tablesState.FieldsCount + p.BackingField.Index);
            if (p.Getter is not null)
                getterIdx = 0x80000000 | (uint)p.Getter.Index;
            if (p.Setter is not null)
                setterIdx = 0x80000000 | (uint)p.Setter.Index;

            PropertyTableRecord rec = new()
            {
                NameRef = PutString(p.Name),
                Flags = flags,
                AttributesRef = null,
                BackingFieldRef = backingFieldIdx,
                GetterRef = getterIdx,
                SetterRef = setterIdx
            };

            propertiesTable.Add(rec);
        }
        return index;
    }

    private uint PutMethods(ClassEntity clazz)
    {
        var methods = clazz.SymbolTable.Methods.ToList();
        if (methods.Count == 0)
            return 0;

        uint index = 0x80000000 | (uint)methods.Count;

        foreach (var m in methods)
        {
            uint flags = ((uint)m.AccessModifier)
                | GetIsStaticBit(m) << 2
                | GetIsConstBit(m) << 3
                | GetIsNativeBit(m) << 4;

            MethodTableRecord rec = new()
            {
                SignatureRef = PutSignature(m),
                Flags = flags,
                AttributesRef = null,
                BytecodeStart = 0
            };

            m.Index = methodsTable.Count;
            methodsTable.Add((rec, m));
        }
        return index;
    }

    private uint PutStaticFields(ClassEntity clazz)
    {
        var staticFields = clazz.SymbolTable.Fields
            .Where(f => f.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
            .ToList();
        return PutFields(staticFields);
    }

    private uint PutNonStaticFields(ClassEntity clazz)
    {
        var staticFields = clazz.SymbolTable.Fields
            .Where(f => !f.EntityModifiers.HasFlag(ClassEntityModifiers.Static))
            .ToList();
        return PutFields(staticFields);
    }

    private uint PutFields(List<Field> fields)
    {
        if (fields.Count == 0)
            return 0;

        uint index = 0x80000000 | (uint)fields.Count;

        foreach (var f in fields)
        {
            uint flags = ((uint)f.AccessModifier)
                | GetIsStaticBit(f) << 2
                | GetIsConstBit(f) << 3;

            FieldTableRecord rec = new()
            {
                NameRef = PutString(f.Name),
                SignatureRef = PutSignature(f),
                Flags = flags,
                AttributesRef = null
            };

            fieldsTable.Add(rec);
        }

        return index;
    }

    private IndexWrapper PutSignature(Field field)
    {
        /*
        * 0:    type: field
        * 1-2:  blob length
        * 3-6:  name idx
        * 7..:  ret type blob
        */
        var nameIdx = PutString(field.Name);

        BlobWrapper blob = new(BlobType.FieldSignature);

        blob.Add(() => nameIdx.Bytes);
        blob.Add(() => GetBytesForType(field.Type));
        var blobIndex = new IndexWrapper(blobs.Count);
        blobs.Add((blob, blobIndex));
        return blobIndex;
    }

    private IndexWrapper PutSignature(Method method)
    {
        /*
        * 0:    type: method
        * 1-2:  blob length
        * 3:    param count
        * 4-7:  name idx
        * 8..:  ret type blob
        * ...:  [ params:
        *       0:  type blob
        *       1:  type blob
        *       ...
        *       ]
        */
        var nameIdx = PutString(method.Name);

        BlobWrapper blob = new(BlobType.MethodSignature);

        blob.Add(() => [(byte)method.Parameters.Count]);
        blob.Add(() => nameIdx.Bytes);
        blob.Add(() => GetBytesForType(method.Type));
        foreach (var p in method.Parameters)
        {
            // No argument names encoded, leave it to metadata
            //var paramNameIdx = PutString(p.Name);
            blob.Add(() => GetBytesForType(p.Type));
            //blob.Add(() => paramNameIdx.Bytes);
        }
        var blobIndex = new IndexWrapper(blobs.Count);
        blobs.Add((blob, blobIndex));
        return blobIndex;
    }

    private byte[] GetBytesForType(IType type)
    {
        if (TypesHelper.IsPlainType(type) || type.Type == DataType.String)
        {
            return [(byte)type.Type];
        }

        if (type is ClassEntity clazz)
        {
            if (clazz.Imported)
            {
                throw new NotImplementedException();
            }

            var (_, idx) = orderedClassList[clazz.Name];
            return [(byte)TypeInBlob.LocalClass, .. BitConverter.GetBytes(idx)];
        }

        if (type is ArrayType arr)
        {
            if (arr.Dimensions == 1 && (TypesHelper.IsPlainType(arr.InnerType) || arr.InnerType.Type == DataType.String))
            {
                return [(byte)((byte)TypeInBlob.Simple1DArray | ((byte)arr.InnerType.Type & 0xF))];
            }
            if (arr.Dimensions == 1 && arr.InnerType is ClassEntity innerClazz)
            {
                if (innerClazz.Imported)
                    throw new NotImplementedException();
                var (_, idx) = orderedClassList[innerClazz.Name];
                return [(byte)TypeInBlob.LocalClass1DArray, .. BitConverter.GetBytes(idx)];
            }
            // Multidimentional array:
            return [(byte)(((byte)TypeInBlob.ArrayOfArrays) | arr.Dimensions), .. GetBytesForType(arr.InnerType)];
        }
        InfoProvider.AddFatal($"Unsupported array type `{type.Type}`", ExceptionType.InternalError);
        return [];
    }

    public IndexWrapper PutString(string str)
    {
        var idx = GetStringIndex(str);
        if (idx is null)
        {
            var index = new IndexWrapper(stringIndex++);
            strings.Add(str, index);
            return index;
        }
        return idx;
    }

    public IndexWrapper GetStringIndex(string str)
    {
        return strings.TryGetValue(str, out IndexWrapper value) ? value : null;
    }

    public string GetString(int index)
    {
        return strings.FirstOrDefault((pair) => pair.Value.Index == index).Key;
    }

    private static uint GetModifierBit(IClassElement elem, ClassEntityModifiers modifier)
    {
        return elem.EntityModifiers.HasFlag(modifier) ? 1u : 0;
    }

    private static uint GetIsStaticBit(IClassElement elem) => GetModifierBit(elem, ClassEntityModifiers.Static);
    private static uint GetIsConstBit(IClassElement elem) => GetModifierBit(elem, ClassEntityModifiers.Const);
    private static uint GetIsNativeBit(IClassElement elem) => GetModifierBit(elem, ClassEntityModifiers.Native);

    private static ushort VersionShortBytes(Version version)
    {
        return (ushort)((version.Major & 0xFF) << 8 | (version.Minor & 0xFF));
    }

    private static ulong VersionFullBytes(Version version)
    {
        return ((ulong)version.Major & 0xFFFF) << 48
             | ((ulong)version.Minor & 0xFFFF) << 32
             | (ulong)version.Build;
    }
}
