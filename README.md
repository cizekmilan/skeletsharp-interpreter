# 🧮 SkeletSharp – Minimal WHILE Language Interpreter

> Educational interpreter for a minimal WHILE language inspired by computability theory, implemented in C# and .NET 10.

# 🎯 Overview

SkeletSharp uses three core operations – increment (`incr`), decrement (`decr`), and conditional repetition (`while x <> 0 do ... end`). The same operations appear in Bare Bones, a teaching language used in introductory computer science.

The interpreter adds `input` and `output` for console interaction. A preprocessor expands `clear` and assignment into the three core operations.

A WHILE language over natural numbers is a classic model of computation. Given unbounded natural numbers and execution time, it can compute the same partial functions as a Turing machine. SkeletSharp represents natural numbers (including zero) with `System.Numerics.BigInteger`, which is part of .NET.

The examples show how to build arithmetic and comparisons from the core operations.

* Addition uses repeated increments.
* Subtraction uses repeated decrements, stopping at zero.
* Multiplication uses repeated addition.
* Factorial, exponentiation, integer division, modulo, and comparisons combine these techniques.

# 📚 Source Material

SkeletSharp implements the language described in the Czech university study text *Vyčíslitelnost a složitost 2* by Viktor Pavliska (University of Ostrava, 2004).

In [section 4.1, *Skeletový programovací jazyk*](https://web.osu.cz/~Habiballa/opory/xvys2.pdf#page=57), Pavliska defines the three core operations and shows how to express `clear` and assignment as macros. The programming exercise at the end of the section suggests adding `input` and `output`.

# 🧠 Language Model

## Core Instructions

The core language supports:

```text
input variable
output variable
incr variable
decr variable

while variable <> 0 do
  ...
end
```

Write one command per line. Keywords ignore case. Variable names are case-sensitive and start with a letter followed by letters or digits. The commands `input`, `output`, `incr`, and `decr` accept multiple names, processed from left to right. For example, `input x y` reads two separate lines.

Variables store non-negative integers with arbitrary precision. The interpreter rejects negative input. The `decr` command leaves zero unchanged, and `incr` can grow a value beyond the 32-bit and 64-bit ranges. A loop checks its variable before every iteration, so a zero value skips the body entirely.

For example, enter `18446744073709551615` (the largest unsigned 64-bit integer) when this program prompts for `x`. It prints `x: 18446744073709551616`.

```text
input x
incr x
output x
```

On first use in `incr`, `decr`, or `while`, a new variable receives a random value from 1 to 999 before the operation runs. For reproducible results, use `input`, `clear`, or assignment from an initialized variable. Reading an unknown variable with `output` raises a runtime error.

## Comments

Place comments on their own lines. The space after `#` is optional.

```text
# this is a comment
```

The `-c` command line option can display comments during interpretation.

# ⚙️ Preprocessor

SkeletSharp also includes a simple preprocessor that expands a small amount of syntactic sugar into the core language.

## `clear`

```text
clear result
```

is expanded to:

```text
while result <> 0 do
  decr result
end
```

## Assignment

```text
target = source
```

is expanded into core instructions that copy the value from `source` to `target` while preserving the value of `source`.

The generated code uses internal helper variables such as `auxAssign1`, `auxAssign2`, and so on. These names are generated to avoid collisions with identifiers already present in the user program. This matters because a fixed helper name, such as `aux`, could overwrite a user variable and silently change program behavior.

# ✨ Addition Walkthrough

The following program computes `left + right`:

```text
# Function: addition left + right
# Inputs: left, right
# Output: result

input left
input right

result = left
plusTempRight = right

while plusTempRight <> 0 do
  incr result
  decr plusTempRight
end

output result
```

For inputs 2 and 3, the loop increments `result` three times. The program prints `result: 5` and preserves both inputs.

# 🧩 Demo Programs

The `examples/` directory contains runnable demo programs showing how higher-level operations can be composed from the minimal instruction set.

| File | Demonstrates |
| --- | --- |
| `examples/addition.skl` | addition |
| `examples/monus.skl` | monus / saturated subtraction |
| `examples/multiplication.skl` | multiplication |
| `examples/equality.skl` | equality comparison |
| `examples/less_than.skl` | less-than comparison |
| `examples/less_or_equal.skl` | less-or-equal comparison |
| `examples/is_zero.skl` | zero test |
| `examples/exponentiation.skl` | exponentiation |
| `examples/factorial.skl` | factorial |
| `examples/integer_division.skl` | integer division |
| `examples/modulo.skl` | modulo |

Additional while-loop experiments are stored in:

```text
examples/while-tests/
```

Reusable code snippets intended for manual insertion are stored in:

```text
examples/modules/
```

There is currently no `include` mechanism, so modules are examples of reusable blocks rather than independently imported source files.

# 🗂️ Project Structure

```text
/
├── Interpreter.cs                 # Executes preprocessed WHILE source code
├── Lexer.cs                       # Converts source text into tokens
├── Preprocessor.cs                # Expands clear and assignment into core code
├── RuntimeValue.cs                # Runtime value representation
├── SourcePosition.cs              # Source location tracking
├── SkeletonException.cs           # Custom syntax/runtime exceptions
├── Token.cs                       # Token definitions
├── Parser.cs                      # Validates syntax and pairs while/end instructions
├── Program.cs                     # Console application entry point
│
├── docs/                          # README console screenshots
│   ├── console-success.svg
│   └── console-syntax-error.svg
│
├── examples/                      # Runnable demo programs
│   ├── addition.skl
│   ├── multiplication.skl
│   ├── factorial.skl
│   ├── ...
│   ├── modules/                   # Reusable snippets for manual insertion
│   └── while-tests/               # Focused while-loop behavior experiments
│
├── SkeletSharp.Tests/             # xUnit test project
│   ├── PreprocessorTests.cs
│   ├── LexerTests.cs
│   ├── RuntimeValueTests.cs
│   └── InterpreterTests.cs
│
├── global.json                    # Test runner selection
├── SkeletSharp.csproj
└── SkeletSharp.sln
```

# 🔧 Requirements

* .NET 10 SDK
* Windows, Linux, or macOS supported by the .NET SDK
* Optional editor with .NET support, such as Visual Studio 2026

The project has no runtime NuGet dependencies.

The test project uses `xunit.v3` with Microsoft.Testing.Platform. The repository selects this runner in `global.json`.

# 🏗️ Build

From the repository root:

```powershell
dotnet restore SkeletSharp.sln
dotnet build SkeletSharp.sln
```

# 🚀 Running

Run a demo program:

```powershell
dotnet run --project SkeletSharp.csproj -- examples/addition.skl
```

Example input:

```text
left: 2
right: 3
```

Expected output:

```text
result: 5
OK
```

## Command Line Options

```text
Usage: SkeletSharp filename.skl [-c] [-d] [-l]
```

Options:

| Option | Meaning |
| --- | --- |
| `-c` | display comment lines during execution |
| `-l` | display preprocessed source code before execution |
| `-d` | display all variables after execution |

The parser checks the entire program before executing any instruction, including the bodies of skipped loops. Error locations use one-based lines and columns in the **preprocessed source**. Use `-l` to see those line numbers after `clear` and assignments expand.

## Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | program executed successfully |
| `1` | syntax or runtime error while interpreting the source program |
| `2` | invalid command line usage, unknown option, or missing source file |

## Console Examples

Successful run with comments enabled:

![Successful console run](docs/console-success.svg)

Syntax error detection using an intentionally invalid example:

![Syntax error console run](docs/console-syntax-error.svg)

# 🧪 Testing

Run all tests:

```powershell
dotnet test SkeletSharp.sln
```

The test suite covers all 11 top-level demo programs, including zero and comparison cases. It also checks the following behavior.

* preprocessor expansion
* lexer tokenization
* arbitrary-precision input, arithmetic, output, and rejection of negative values
* runtime value comparison
* interpreter execution
* console I/O behavior
* readable syntax and runtime exceptions
* generated assignment helpers avoiding user-variable collisions

# ⚠️ Current Limitations

Known limitations:

* Available memory and .NET runtime limits constrain the size of a `BigInteger`. Loop-based operations can take a long time even when a value fits easily in memory. For example, `clear x` performs one billion decrements when `x` holds one billion.
* Variables used before explicit initialization receive random values, which is useful for demonstration but not ideal for deterministic programming.
* The interpreter currently reads from and writes to `Console` directly.
* There is no `include` mechanism for module files.
* Error messages are in English, while code comments are currently Czech.
* Division and modulo demos expect a divisor greater than zero.
* Demo programs are educational and optimized for readability rather than performance.

# Status

Current status:

* ✅ modernized to `.NET 10`
* ✅ SDK-style project file
* ✅ xUnit test project included
* ✅ core interpreter implemented
* ✅ preprocessor implemented for `clear` and assignment
* ✅ demo programs added for arithmetic, comparison, factorial, modulo, and loop behavior
* ✅ custom syntax/runtime exceptions with line and column information

# License

SkeletSharp is distributed under the [MIT License](LICENSE).
