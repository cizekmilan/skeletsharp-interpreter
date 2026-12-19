using System;
using System.Diagnostics;
using System.IO;

namespace SkeletSharp
{
    /// <summary>
    /// Konzolový vstupní bod aplikace.
    /// </summary>
    class Program
    {
        private const int SuccessExitCode = 0;
        private const int ProgramErrorExitCode = 1;
        private const int UsageErrorExitCode = 2;

        private static bool displayComments = false;
        private static bool displaySource = false;
        private static bool displayVariables = false;

        /// <summary>
        /// Zobrazí zdrojový kód po zpracování preprocesorem.
        /// </summary>
        private static void DisplayPreprocessedSource(string preprocessedSource)
        {
            Console.ResetColor();
            using var reader = new StringReader(preprocessedSource);
            int lineNumber = 0;
            while (reader.ReadLine() is string line)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("{0,4}  ", ++lineNumber);
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(line);
            }

            Console.ResetColor();
            Console.WriteLine();
            if (!Console.IsInputRedirected)
            {
                Console.WriteLine("Press any key to continue...");
                WaitForKeyIfInteractive();
            }
            Console.WriteLine();
        }

        /// <summary>
        /// Počká na klávesu pouze při interaktivním spuštění z konzole.
        /// </summary>
        private static void WaitForKeyIfInteractive()
        {
            if (!Console.IsInputRedirected)
                Console.ReadKey(true);
        }

        /// <summary>
        /// Zobrazí hodnoty všech proměnných známých interpretu.
        /// </summary>
        private static void DisplayVariables(Interpreter interpreter)
        {
            if (interpreter != null)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine(interpreter.ListAllVariables());
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Vypíše nápovědu k parametrům programu.
        /// </summary>
        private static void DisplayUsage()
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("Usage: {0} filename.skl [-c] [-d] [-l]", AppDomain.CurrentDomain.FriendlyName);
            Console.WriteLine();
            Console.WriteLine("Optional arguments:");
            Console.WriteLine("  -c display comment lines during execution (including loops, may be slow)");
            Console.WriteLine("  -l display source code after preprocessing");
            Console.WriteLine("  -d display all used variables after execution");
            Console.WriteLine("     (shown automatically after an error)");
            Console.ResetColor();
        }

        /// <summary>
        /// Ověří argumenty příkazové řádky a nastaví přepínače aplikace.
        /// </summary>
        private static bool TryParseArguments(string[] args)
        {
            displayComments = false;
            displaySource = false;
            displayVariables = false;

            bool result = true;
            if (args.Length < 1 || args.Length > 4)
            {
                DisplayUsage();
                return false;
            }
            if (!File.Exists(args[0]))
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("Source file " + args[0] + " was not found.");
                Console.WriteLine();
                Console.ResetColor();
                result = false;
            }
            for (int i = 1; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "-c": displayComments = true; break;
                    case "-l": displaySource = true; break;
                    case "-d": displayVariables = true; break;
                    default:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("Unknown argument " + args[i]);
                        Console.ResetColor();
                        result = false;
                        break;
                }
            }

            if (!result)
                DisplayUsage();

            return result;
        }

        /// <summary>
        /// Spustí konzolovou aplikaci.
        /// </summary>
        /// <param name="args">Argumenty příkazové řádky.</param>
        /// <returns>Návratový kód vhodný pro skripty a CI prostředí.</returns>
        static int Main(string[] args)
        {
            int exitCode = SuccessExitCode;

            if (!TryParseArguments(args))
            {
                WaitForKeyIfInteractive();
                return UsageErrorExitCode;
            }

            Stopwatch stopwatch = Stopwatch.StartNew();
            string fileName = args[0];
            Interpreter interpreter = null;
            try
            {
                string source = File.ReadAllText(fileName);
                interpreter = new Interpreter(source, displayComments);
                if (displaySource) DisplayPreprocessedSource(interpreter.PreprocessedSource);
                interpreter.Execute();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("OK");
                Console.ResetColor();
                if (displayVariables) DisplayVariables(interpreter);
            }
            catch (Exception exception)
            {
                exitCode = ProgramErrorExitCode;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("BAD");
                Console.WriteLine(exception.Message);
                Console.WriteLine("Use -l to check line numbers in the preprocessed source.");
                Console.ResetColor();
                DisplayVariables(interpreter);
            }
            stopwatch.Stop();
            TimeSpan elapsedTime = stopwatch.Elapsed;
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine("Completed in " + elapsedTime.ToString("c"));
            Console.ResetColor();

            WaitForKeyIfInteractive();
            return exitCode;
        }
    }
}
