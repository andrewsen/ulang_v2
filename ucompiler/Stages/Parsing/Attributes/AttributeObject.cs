
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace Compiler.Stages.Parsing.Attributes;

public struct AttributeData
{
    public DataType Type;
    public object Value;
    public bool IsOptional;
    public string Key;
}

public class AttributeDataList : List<AttributeData>
{
    public bool HasKey(string key) {
        var keys = from a in this
                    where a.Key == key
                    select a;
        return keys.Any();
    }

    public AttributeData GetData(string key) {
        var keys = (from a in this
                    where a.Key == key
                    select a).ToList();
        if (keys.Count == 0)
            throw new IndexOutOfRangeException("No key " + key + " assigned");
        return keys.First();
    }

    public AttributeData this[string key] {
        get {
            return GetData(key);
        }
    }
}

public class AttributeObject(string name, bool bound, bool compilable)
{
    public string Name = name;
    public bool Bound = bound;
    public bool Compilable = compilable;
    public AttributeDataList Data = [];
}

public class GeneratedAttributeObject : AttributeObject
{
    public GeneratedAttributeObject()
        : base("generated", true, true)
    {}
}