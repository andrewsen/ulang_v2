using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Compiler;

class UserStringsSet
{
    private readonly Dictionary<string, int> strings = [];

    public ReadOnlyDictionary<string, int> Strings => strings.AsReadOnly();

    public int PutString(string str)
    {
        int? idx = strings.TryGetValue(str, out int i) ? i : null;
        if (idx is null)
        {
            var index = strings.Count;
            strings.Add(str, index);
            return index;
        }
        return (int)idx;
    }
}