using Microsoft.VisualBasic.CompilerServices;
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

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace Compiler.Stages.Tokenization
{
    public class Token
    {
        private static readonly Token eof = new() { Type = TokenType.EOF, Representation = "" };
        private static readonly Token empty = new() { Type = TokenType.Unknown, Representation = "" };

        public TokenType Type;
        public ConstantType ConstType;
        public Operation Operation;
        public string Representation;
        public SourcePosition Position;

        public string Quoted => $@"""{Representation}""";

        public string Unquoted {
            get {
                if (Representation.First() == '"' && Representation.Last() == '"')
                    return Representation[1..^1];
                return Representation;
            }
        }

        public static Token EOF => eof;
        public static Token Empty => empty;

        public SourcePosition TailPosition => new(Position.SourceHolder, Position.FilePosition, Position.LineNumber, Position.LinePosition + Representation.Length);

        public static implicit operator string(Token tok) {
            return tok.Representation;
        }

        public override string ToString() {
            return Representation;
        }

        public static bool operator==(Token one, Token another)
        {
            return (one.Representation == another.Representation) && (one.Type == another.Type);
        }

        public static bool operator!=(Token one, Token another) => !(one == another);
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
