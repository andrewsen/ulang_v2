using Compiler.Stages.Tokenization;

namespace Compiler.Logger
{
    public class Info
    {
        string what;
        InfoType type;
        ExceptionType ex;
        SourcePosition where;

        public Info(InfoType type, string what, SourcePosition where) {
            this.type = type;
            this.what = what;
            this.ex = ExceptionType.None;
            this.where = where;
        }

        public Info(InfoType type, string what) {
            this.type = type;
            this.what = what;
            this.ex = ExceptionType.None;
            this.where = null;
        }

        public Info(InfoType type, string what, ExceptionType ex, SourcePosition where) {
            this.type = type;
            this.what = what;
            this.ex = ex;
            this.where = where;
        }

        public InfoType Type => type;
        public ExceptionType ExceptionType => ex;
        public SourcePosition Where => where;
        public string What => what;
    }
}

