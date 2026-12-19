using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace SkeletSharp
{
    /// <summary>
    /// Vykonává zdrojový kód jazyka WHILE.
    /// </summary>
    public class Interpreter
    {
        internal string PreprocessedSource { get; }
        private readonly Dictionary<string, RuntimeValue> variables = new();
        private readonly bool displayComments;

        /// <summary>
        /// Vytvoří interpret nad zadaným zdrojovým textem.
        /// </summary>
        public Interpreter(string input, bool displayComments)
        {
            PreprocessedSource = new Preprocessor(input).Preprocessed;
            this.displayComments = displayComments;
        }

        /// <summary>
        /// Vrátí textový seznam všech známých proměnných a jejich hodnot.
        /// </summary>
        public string ListAllVariables()
        {
            List<string> variableNames = new List<string>(variables.Keys);
            variableNames.Sort(StringComparer.Ordinal);

            StringBuilder result = new StringBuilder();
            foreach (string variableName in variableNames)
                result.AppendLine(variableName + ": " + variables[variableName].IntegerValue.ToString(CultureInfo.InvariantCulture));

            return result.ToString();
        }

        /// <summary>
        /// Vrátí hodnotu proměnné podle jejího názvu.
        /// </summary>
        public RuntimeValue GetVariable(string name)
        {
            if (!variables.TryGetValue(name, out RuntimeValue value))
                throw new SkeletonRuntimeException("Variable '" + name + "' does not exist.");

            return value;
        }

        /// <summary>
        /// Nastaví hodnotu proměnné, případně proměnnou vytvoří.
        /// </summary>
        public void SetVariable(string name, RuntimeValue value)
        {
            variables[name] = value;
        }

        /// <summary>
        /// Před prvním vstupem nebo výstupem ověří syntaxi celého programu.
        /// </summary>
        public void Execute()
        {
            var instructions = new Parser(PreprocessedSource).Parse();
            int index = 0;
            while (index < instructions.Count)
            {
                Instruction instruction = instructions[index++];
                string name = instruction.Operand;
                switch (instruction.Operation)
                {
                    case Token.While:
                        if (GetOrInitialize(name) == 0)
                            index = instruction.Jump;
                        break;
                    case Token.End:
                        index = instruction.Jump;
                        break;
                    case Token.Increment:
                        SetVariable(name, new RuntimeValue(GetOrInitialize(name) + 1));
                        break;
                    case Token.Decrement:
                        BigInteger previous = GetOrInitialize(name);
                        if (previous > 0)
                            SetVariable(name, new RuntimeValue(previous - 1));
                        break;
                    case Token.Input:
                        Console.Write(name + ": ");
                        if (!BigInteger.TryParse(Console.ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var input)
                            || input.Sign < 0)
                            throw new SkeletonRuntimeException($"Expected a non-negative integer for '{name}'.", instruction.Position);
                        SetVariable(name, new RuntimeValue(input));
                        break;
                    case Token.Output:
                        if (!variables.TryGetValue(name, out RuntimeValue output))
                            throw new SkeletonRuntimeException($"Variable '{name}' does not exist.", instruction.Position);
                        Console.WriteLine(name + ": " + output);
                        break;
                    case Token.Comment:
                        if (displayComments)
                        {
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine(instruction.Operand);
                            Console.ResetColor();
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// Náhodná inicializace se provede jen při prvním použití v incr, decr nebo while.
        /// </summary>
        private BigInteger GetOrInitialize(string name)
        {
            if (!variables.TryGetValue(name, out RuntimeValue value))
            {
                value = RuntimeValue.CreateRandom();
                SetVariable(name, value);
            }

            return value.IntegerValue;
        }
    }
}
