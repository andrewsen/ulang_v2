//
//  Token.cs
//
//  Author:
//       Andrew Senko <andrewsen98@gmail.com>
//
//  Copyright (c) 2014 Andrew Senko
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
using System.Globalization;
using Compiler.Stages.Tokenization;

namespace Compiler.Stages.Parsing
{
    public static class TokenExtension
    {
        public static bool IsEof(this Token token) {
            return token == Token.EOF;
        }
    
        public static bool IsOneOf(this Token token, params string[] vals) {
            return vals.Contains(token.Representation);
        }

        public static bool IsOneOf(this Token token, TokenType type, params string[] vals) {
            return vals.Contains(token.Representation) && token.Type == type;
        }

        #region Operations on constants

        public static bool IsConstant(this Token token) {
            return token.Type == TokenType.Constant;
        }

        public static bool IsNumeric(this Token token) {
            return token.Type == TokenType.Constant && IsNumeric(token.ConstType);
        }

        public static bool IsInteger(this Token token) {
            return token.Type == TokenType.Constant && IsInteger(token.ConstType);
        }

        public static bool IsDouble(this Token token) {
            return token.Type == TokenType.Constant && token.ConstType == ConstantType.Double;
        }

        public static bool IsBoolean(this Token token) {
            return token.Type == TokenType.Constant && token.ConstType == ConstantType.Bool;
        }

        public static bool IsString(this Token token) {
            return token.Type == TokenType.Constant && token.ConstType == ConstantType.String;
        }

        public static bool IsNull(this Token token) {
            return token.Type == TokenType.Constant && token.ConstType == ConstantType.Null;
        }

        #endregion

        public static bool IsIdentifier(this Token token) {
            return token.Type == TokenType.Identifier;
        }

        public static bool IsOp(this Token token) {
            return token.Type == TokenType.Operator || token.Type == TokenType.OperatorAssign;
        }

        public static bool IsOperator(this Token token, OperationType type) {
            return (token.Type == TokenType.Operator || token.Type == TokenType.OperatorAssign) && token.Operation.OperationType == type;
        }

        public static bool IsDelim(this Token token) {
            return token.Type == TokenType.Delimiter;
        }

        public static bool IsSemicolon(this Token token) {
            return token.Type == TokenType.Semicolon;
        }

        public static ConstantType GetMinimalIntType(this Token token) {
            if (long.TryParse(token.Representation, out long longVal)) {
                if (longVal >= sbyte.MinValue && longVal <= sbyte.MaxValue)
                    return ConstantType.I8;
                if (longVal >= short.MinValue && longVal <= short.MaxValue)
                    return ConstantType.I16;
                if (longVal >= int.MinValue && longVal <= int.MaxValue)
                    return ConstantType.I32;
                return ConstantType.I64;
            }
            if (ulong.TryParse(token.Representation, out ulong ulongVal)) {
                if (ulongVal >= byte.MinValue && ulongVal <= byte.MaxValue)
                    return ConstantType.UI8;
                if (ulongVal >= ushort.MinValue && ulongVal <= ushort.MaxValue)
                    return ConstantType.UI16;
                if (ulongVal >= uint.MinValue && ulongVal <= uint.MaxValue)
                    return ConstantType.UI32;
                return ConstantType.UI64;
            }
            return ConstantType.Null; // TODO: May fail
        }

        public static bool IsInRangeOf(this Token token, ConstantType val) {
            return val switch
            {
                ConstantType.UI16 or ConstantType.Char => ushort.TryParse(token.Representation, out _),
                ConstantType.UI8 => byte.TryParse(token.Representation, out _),
                ConstantType.I8 => sbyte.TryParse(token.Representation, out _),
                ConstantType.I16 => short.TryParse(token.Representation, out _),
                ConstantType.UI32 => uint.TryParse(token.Representation, out _),
                ConstantType.I32 => int.TryParse(token.Representation, out _),
                ConstantType.UI64 => ulong.TryParse(token.Representation, out _),
                ConstantType.I64 => long.TryParse(token.Representation, out _),
                ConstantType.Double => double.TryParse(token.Representation, NumberStyles.Any, CultureInfo.InvariantCulture, out _),
                ConstantType.Bool => token.Representation == Alphabet.TRUE || token.Representation == Alphabet.FALSE,
                ConstantType.Null => token.Representation == Alphabet.NULL,
                ConstantType.String => true,
                _ => false,
            };
        }

        #region Constant getters
        public static byte GetUI8(this Token token) {
            return byte.Parse(token.Representation);
        }
        public static sbyte GetI8(this Token token) {
            return sbyte.Parse(token.Representation);
        }
        public static ushort GetUI16(this Token token) {
            return ushort.Parse(token.Representation);
        }
        public static short GetI16(this Token token) {
            return short.Parse(token.Representation);
        }
        public static uint GetUI32(this Token token) {
            return uint.Parse(token.Representation);
        }
        public static int GetI32(this Token token) {
            return int.Parse(token.Representation);
        }
        public static ulong GetUI64(this Token token) {
            return ulong.Parse(token.Representation);
        }
        public static long GetI64(this Token token) {
            return long.Parse(token.Representation);
        }
        public static double GetDouble(this Token token) {
            return double.Parse(token.Representation, NumberStyles.Any, CultureInfo.InvariantCulture);
        }
        public static string GetString(this Token token) {
            return token.Representation;
        }
        public static bool GetBool(this Token token) {
            return bool.Parse(token.Representation);
        }
        public static char GetChar(this Token token) {
            return char.Parse(token.Representation);
        }
        #endregion

        public static object GetValue(this Token token) {
            if (!token.IsConstant())
                throw new InternalException("Trying to get value of non-constant token");
            return token.ConstType switch
            {
                ConstantType.Char => token.GetChar(),
                ConstantType.UI8 => token.GetUI8(),
                ConstantType.I8 => token.GetI8(),
                ConstantType.UI16 => token.GetUI16(),
                ConstantType.I16 => token.GetI16(),
                ConstantType.UI32 => token.GetUI32(),
                ConstantType.I32 => token.GetI32(),
                ConstantType.UI64 => token.GetUI64(),
                ConstantType.I64 => token.GetI64(),
                ConstantType.Double => token.GetDouble(),
                ConstantType.String => token.GetString(),
                ConstantType.Null => null,
                ConstantType.Bool => token.GetBool(),
                _ => throw new InternalException($"Method error: {nameof(GetValue)}"),
            };
        }

        private static bool IsNumeric(ConstantType type) {
            return type <= ConstantType.Double;
        }

        private static bool IsInteger(ConstantType type) {
            return type <= ConstantType.I64;
        }
    }
}
/* 
 * // [0] - program stack
 * // [1] - array stack
 * // [2] - call stack
 * // [3] - instruction stack
 * 
 * .import "std"
 * .import "std.runtime"
 * .using Std::
 * .using Std::Runtime::
 * 
 * prot int main (int, char**)
 *
 * prot void ftest (void)
 * 
 * fun int main (int, char**)
 *      p2ui [1]
 *      mov vra, vr1
 *      add vr1, 1
 *      ui2p vra
 *      push vra
 *      call printf (char*, ...)
 *      pop
 *      pop
 *      push vr1
 *      call printf (char*, ..)
 *      pop
 *      pop
 *      call ftest (void)
 *      ret 0
 * end
 * 
 * fun void ftest (void)
 *      push "test.mod"
 *      call ldmod (char*)
 *      swst [0]
 *      
 * end
 * 
 *  _____________________________
 * |    |ch**|    |    |    |    |
 * 
 * 
 * 
 * import Std;
 * 
 * using Std;
 * 
 * int main(int argc, char** argv) {
 * 
 * }
 * 
 * void ftest () {
 * 
 * }
 * 
 */
