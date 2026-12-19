using System.Collections.Generic;

namespace SkeletSharp
{
    /// <summary>
    /// Jedna instrukce pro každý operand. U cyklů Jump určuje index další instrukce po skoku.
    /// </summary>
    internal readonly record struct Instruction(Token Operation, string Operand, SourcePosition Position, int Jump = -1);

    /// <summary>
    /// Ověří celý program včetně neprovedených větví a spáruje while s end.
    /// </summary>
    internal sealed class Parser
    {
        private readonly Lexer lexer;
        private readonly List<Instruction> instructions = new();
        private readonly Stack<int> loops = new();

        public Parser(string source)
        {
            lexer = new Lexer(source);
        }

        public IReadOnlyList<Instruction> Parse()
        {
            Token operation;
            while ((operation = lexer.GetToken()) != Token.EndOfFile)
            {
                SourcePosition position = lexer.TokenPosition;
                switch (operation)
                {
                    case Token.NewLine:
                        continue;
                    case Token.Comment:
                        instructions.Add(new Instruction(operation, lexer.CommentText, position));
                        break;
                    case Token.Input:
                    case Token.Output:
                    case Token.Increment:
                    case Token.Decrement:
                        ReadOperands(operation);
                        continue;
                    case Token.While:
                        Expect(Token.Identifier);
                        loops.Push(instructions.Count);
                        instructions.Add(new Instruction(operation, lexer.Identifier, position));
                        Expect(Token.NotEqual);
                        Expect(Token.Zero);
                        Expect(Token.Do);
                        break;
                    case Token.End:
                        if (!loops.TryPop(out int start))
                            throw new SkeletonSyntaxException("Unexpected end without matching while.", position);

                        // Nulová podmínka přeskočí i end. Z end se vracíme k testu podmínky.
                        instructions[start] = instructions[start] with { Jump = instructions.Count + 1 };
                        instructions.Add(new Instruction(operation, string.Empty, position, start));
                        break;
                    default:
                        throw new SkeletonSyntaxException("Expected keyword, found " + operation, position);
                }

                Expect(Token.NewLine);
            }

            if (loops.TryPeek(out int unmatched))
                throw new SkeletonSyntaxException("While loop does not have matching end.", instructions[unmatched].Position);

            return instructions;
        }

        private void ReadOperands(Token operation)
        {
            Expect(Token.Identifier);
            Token next;
            do
            {
                instructions.Add(new Instruction(operation, lexer.Identifier, lexer.TokenPosition));
                next = lexer.GetToken();
            }
            while (next == Token.Identifier);

            if (next != Token.NewLine)
                throw new SkeletonSyntaxException("Expected identifier or new line, found " + next, lexer.TokenPosition);
        }

        private void Expect(Token expected)
        {
            Token actual = lexer.GetToken();
            if (actual != expected)
                throw new SkeletonSyntaxException($"Expected {expected}, found {actual}", lexer.TokenPosition);
        }
    }
}
