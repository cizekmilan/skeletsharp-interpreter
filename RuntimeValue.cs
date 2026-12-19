using System;
using System.Globalization;
using System.Numerics;

namespace SkeletSharp
{
    /// <summary>
    /// Typ hodnoty uložené v proměnné interpretu.
    /// </summary>
    public enum RuntimeValueType
    {
        /// <summary>
        /// Nezáporné celé číslo.
        /// </summary>
        Integer
    }

    /// <summary>
    /// Reprezentuje hodnotu proměnné při běhu interpretovaného programu.
    /// </summary>
    public struct RuntimeValue
    {
        /// <summary>
        /// Typ uložené hodnoty.
        /// </summary>
        public RuntimeValueType Type { get; set; }

        /// <summary>
        /// Číselná hodnota proměnné.
        /// </summary>
        public BigInteger IntegerValue
        {
            get;
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(value);
                field = value;
            }
        }

        /// <summary>
        /// Vytvoří hodnotu z konkrétního nezáporného celého čísla.
        /// </summary>
        public RuntimeValue(BigInteger integerValue)
            : this()
        {
            Type = RuntimeValueType.Integer;
            IntegerValue = integerValue;
        }

        /// <summary>
        /// Vytvoří náhodnou počáteční hodnotu od 1 do 999 včetně.
        /// </summary>
        public static RuntimeValue CreateRandom()
        {
            return new RuntimeValue(Random.Shared.Next(1, 1000));
        }

        /// <summary>
        /// Porovná dvě hodnoty a vrátí výsledek ve tvaru hodnoty 0 nebo 1.
        /// </summary>
        public RuntimeValue Compare(RuntimeValue other, Token comparisonOperator)
        {
            if (comparisonOperator == Token.Equal)
                return new RuntimeValue(IntegerValue == other.IntegerValue ? 1 : 0);

            if (comparisonOperator == Token.NotEqual)
                return new RuntimeValue(IntegerValue == other.IntegerValue ? 0 : 1);

            throw new SkeletonRuntimeException("Unknown comparison operator.");
        }

        /// <summary>
        /// Vrátí textovou podobu číselné hodnoty.
        /// </summary>
        public override string ToString()
        {
            return IntegerValue.ToString(CultureInfo.InvariantCulture);
        }
    }
}
