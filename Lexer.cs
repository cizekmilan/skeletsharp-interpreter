using System;
using System.Globalization;
using System.Numerics;

namespace SkeletSharp
{
    /// <summary>
    /// Převádí zdrojový text jazyka WHILE na tokeny.
    /// </summary>
    public class Lexer
    {
        private readonly string source;
        private SourcePosition sourcePosition;

        /// <summary>
        /// Poslední přečtený znak ze zdrojového textu.
        /// </summary>
        public char LastChar { get; set; }

        /// <summary>
        /// Pozice aktuálního tokenu.
        /// </summary>
        public SourcePosition TokenPosition { get; private set; }

        /// <summary>
        /// Pozice aktuálního identifikátoru nebo klíčového slova.
        /// </summary>
        public SourcePosition IdentifierPosition { get; private set; }

        /// <summary>
        /// Text aktuálního identifikátoru nebo klíčového slova.
        /// </summary>
        public string Identifier { get; private set; }

        /// <summary>
        /// Hodnota aktuálního číselného literálu.
        /// </summary>
        public RuntimeValue LiteralValue { get; private set; }

        /// <summary>
        /// Text aktuálního komentáře.
        /// </summary>
        public string CommentText { get; private set; }

        /// <summary>
        /// Vytvoří lexer nad zadaným zdrojovým textem.
        /// </summary>
        public Lexer(string input)
        {
            source = input ?? string.Empty;
            sourcePosition = new SourcePosition(0, 1, 1);
            LastChar = source.Length == 0 ? (char)0 : source[0];
        }

        /// <summary>
        /// Přesune lexer na uloženou pozici ve zdrojovém textu.
        /// </summary>
        public void MoveTo(SourcePosition position)
        {
            if (position.Pointer < 0 || position.Pointer > source.Length)
                throw new ArgumentOutOfRangeException(nameof(position));

            sourcePosition = position;
            LastChar = position.Pointer == source.Length ? '\0' : source[position.Pointer];
        }

        private void ReadNextChar()
        {
            int next = sourcePosition.Pointer + 1;
            bool newline = LastChar == '\n' || (LastChar == '\r' && (next == source.Length || source[next] != '\n'));
            MoveTo(new SourcePosition(next, sourcePosition.Line + (newline ? 1 : 0),
                newline ? 1 : sourcePosition.Column + 1));
        }

        /// <summary>
        /// Vrátí další token a uloží pozici jeho prvního znaku.
        /// </summary>
        public Token GetToken()
        {
            while (LastChar is ' ' or '\t')
                ReadNextChar();

            TokenPosition = sourcePosition;
            int start = sourcePosition.Pointer;
            if (start == source.Length)
                return Token.EndOfFile;

            if (LastChar == '#')
            {
                while (sourcePosition.Pointer < source.Length && LastChar is not ('\r' or '\n'))
                    ReadNextChar();

                CommentText = source[start..sourcePosition.Pointer];
                return Token.Comment;
            }

            if (char.IsLetter(LastChar))
            {
                IdentifierPosition = sourcePosition;
                while (char.IsLetterOrDigit(LastChar))
                    ReadNextChar();

                Identifier = source[start..sourcePosition.Pointer];
                return Identifier.ToUpperInvariant() switch
                {
                    "INCR" => Token.Increment,
                    "DECR" => Token.Decrement,
                    "INPUT" => Token.Input,
                    "OUTPUT" => Token.Output,
                    "WHILE" => Token.While,
                    "DO" => Token.Do,
                    "END" => Token.End,
                    _ => Token.Identifier
                };
            }

            if (char.IsDigit(LastChar))
            {
                while (char.IsDigit(LastChar))
                    ReadNextChar();

                var number = source.AsSpan(start, sourcePosition.Pointer - start);
                if (!BigInteger.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                    throw new SkeletonSyntaxException("Invalid unsigned integer.", TokenPosition);

                LiteralValue = new RuntimeValue(value);
                return value == 0 ? Token.Zero : Token.Number;
            }

            char first = LastChar;
            ReadNextChar();
            if (first is '\r' or '\n')
            {
                if (first == '\r' && LastChar == '\n')
                    ReadNextChar();
                return Token.NewLine;
            }

            if (first == '<' && LastChar == '>')
            {
                ReadNextChar();
                return Token.NotEqual;
            }

            return Token.Unknown;
        }
    }
}
