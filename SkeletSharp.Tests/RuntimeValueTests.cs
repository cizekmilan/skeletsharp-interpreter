using System.Numerics;

namespace SkeletSharp.Tests;

public class RuntimeValueTests
{
    [Fact]
    public void Compare_ReturnsOneWhenValuesAreEqual()
    {
        RuntimeValue left = new RuntimeValue(5);
        RuntimeValue right = new RuntimeValue(5);

        RuntimeValue result = left.Compare(right, Token.Equal);

        Assert.Equal(BigInteger.One, result.IntegerValue);
    }

    [Fact]
    public void Compare_ReturnsZeroWhenValuesAreNotEqual()
    {
        RuntimeValue left = new RuntimeValue(5);
        RuntimeValue right = new RuntimeValue(6);

        RuntimeValue result = left.Compare(right, Token.Equal);

        Assert.Equal(BigInteger.Zero, result.IntegerValue);
    }

    [Fact]
    public void CreateRandom_ReturnsValueInDocumentedRange()
    {
        RuntimeValue value = RuntimeValue.CreateRandom();

        Assert.InRange(value.IntegerValue, BigInteger.One, new BigInteger(999));
    }

    [Fact]
    public void IntegerValue_RejectsNegativeValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RuntimeValue(-1));
        var value = new RuntimeValue(7);
        Assert.Throws<ArgumentOutOfRangeException>(() => value.IntegerValue = -1);
        Assert.Equal(new BigInteger(7), value.IntegerValue);
    }

    [Fact]
    public void ToString_UsesIntegerValue()
    {
        RuntimeValue value = new RuntimeValue(123);

        Assert.Equal("123", value.ToString());
    }
}
