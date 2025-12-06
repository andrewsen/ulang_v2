//
//  AtributteReader.cs
//
//  Author:
//       Andrew Senko <andrewsen98@gmail.com>
//
//  Copyright (c) 2015 Andrew Senko
//
//  This program is free software: you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
//
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY; without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//  GNU General Public License for more details.
//
//  You should have received a copy of the GNU General Public License
//  along with this program.  If not, see <http://www.gnu.org/licenses/>.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Compiler.Stages.Tokenization;
using Compiler.Stages.Parsing.Attributes;
using ucompiler.Logger;

namespace Compiler.Stages.Parsing
{
    public class AttributeList : List<AttributeObject>
    {
        public bool HasAttribute(string name) {
            var keys = from a in this
                       where a.Name == name
                       select a;
            return keys.Any();
        }

        public AttributeObject GetAttrubute(string name) {
            var keys = (from a in this
                        where a.Name == name
                        select a).ToList();
            if (keys.Count == 0)
                throw new IndexOutOfRangeException("No attribute " + name + " found");
            return keys.First();
        }

        public AttributeObject this[string name] {
            get {
                return GetAttrubute(name);
            }
        }
    }

    public class AttributeBuilder
    {
        public string Name { get; set; }

        public bool Bound { get; set; }

        public bool Compilable { get; set; }

        public AttributeDataList Data { get; set; } = [];

        public AttributeObject Build() => new(Name, Bound, Compilable) { Data = Data };
    }

    public class AttributeReader
    {
        private readonly ITokenStream ts;

        public AttributeReader(ITokenStream ts) => this.ts = ts;

        public AttributeObject Read()
        {
            AttributeBuilder aobj = new()
            {
                Bound = false,
                Name = ts.Next()
            };

            if (!ts.Current.IsIdentifier())
                InfoProvider.AddError("Wrong name `" + aobj.Name + "`", ExceptionType.AttributeException, ts.Current.Position);
            //throw new AttributeException(aobj.Name, "Wrong name");
            if (ts.IsNext(";")) // Like "RuntimeInternal;"
                return aobj.Build();
            else if (ts.Is(":")) // Like "Debug:Log"
            {
                do
                {
                    aobj.Name += ":" + ts.Next();
                    if (!ts.Current.IsIdentifier())
                        InfoProvider.AddError("Wrong name `" + aobj.Name + "`", ExceptionType.AttributeException, ts.Current.Position);
                } while (ts.IsNext(":"));
                //_ts.PushBack();
            }
            if (!ts.Is("("))
            {
                aobj.Bound = true;
                ts.PushBack();
                return aobj.Build();
            }

            if (!ts.IsNext("("))
            {
                if (ts.IsNext(";"))
                    return aobj.Build();
                aobj.Bound = true;
                ts.PushBack();
                return aobj.Build();
            }
            //_ts.Next();
            while (true)
            {
                AttributeData ad = new()
                {
                    IsOptional = false
                };

                var type = ts.Current.ConstType;
                var val = ts.ToString();

                if (ts.Current.IsIdentifier()) //For smth like @Attr(<Key>=<Value>)
                {
                    if (ts.IsNext("="))
                    {
                        ad.IsOptional = true;
                        ad.Key = val;
                        val = ts.Next();
                        type = ts.Current.ConstType;
                    }
                    else //For @Attr(<Value>)
                        ts.PushBack();
                }

                switch (type)
                {
                    case ConstantType.Bool:
                        ad.Value = bool.Parse(val);
                        ad.Type = DataType.Bool;
                        break;
                    case ConstantType.Double:
                        ad.Value = ts.Current.GetDouble();
                        ad.Type = DataType.Double;
                        break;
                    case ConstantType.I32:
                        ad.Value = ts.Current.GetI32();
                        ad.Type = DataType.I32;
                        break;
                    case ConstantType.String:
                        var str = ts.Current.Unquoted;
                        ad.Value = str.Remove(str.LastIndexOf('"')).Replace("\\\"", "\"");
                        ad.Type = DataType.String;
                        break;
                    default:
                        InfoProvider.AddError("Unsupported data type: " + type.ToString().Replace("DataTypes.", ""),
                            ExceptionType.AttributeException, ts.Current.Position);
                        break;
                }

                aobj.Data.Add(ad);

                if (ts.IsNext(")"))
                    break;
                else if (!ts.Is(","))
                    InfoProvider.AddError("Unexpected character " + ts, ExceptionType.AttributeException, ts.Current.Position);
                ts.Next();

            }
            if (ts.IsNext(";"))
                return aobj.Build();
            aobj.Bound = true;
            ts.PushBack();
            return aobj.Build();
        }
    }
}

