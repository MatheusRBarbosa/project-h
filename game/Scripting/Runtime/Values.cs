using System.Globalization;

namespace ProjectH.Scripting.Runtime;

/// <summary>
/// The values of the ai language are plain C# objects: a number is a <see cref="double"/>, a string a
/// <see cref="string"/>, a bool a <see cref="bool"/>, a member of a built-in enum an <see cref="EnumValue"/>, and null is null. Numbers are always finite.
/// This class holds what the language says about them.
/// </summary>
internal static class Values
{
    /// <summary>The text form of a value: what print writes and what + joins to a string.</summary>
    public static string Text(object? value) => value switch
    {
        null => "null",
        bool flag => flag ? "true" : "false",
        double number => NumberText(number),
        string text => text,
        EnumValue member => member.ToString(),
        _ => value.ToString() ?? "",
    };

    /// <summary>false, null, 0 and "" are falsy; every other value is truthy.</summary>
    public static bool IsTruthy(object? value) => value switch
    {
        null => false,
        bool flag => flag,
        double number => number != 0,
        string text => text.Length > 0,
        _ => true,
    };

    /// <summary>== of the language: values of different kinds are never equal.</summary>
    public static bool AreEqual(object? left, object? right) => (left, right) switch
    {
        (null, null) => true,
        (bool a, bool b) => a == b,
        (double a, double b) => a == b,
        (string a, string b) => string.Equals(a, b, StringComparison.Ordinal),
        (EnumValue a, EnumValue b) => a == b,
        _ => false,
    };

    public static bool IsWholeNumber(object? value) => value is double number && Math.Floor(number) == number;

    /// <summary>The kind of a value, as it reads in an error message: "a number", "a string" …</summary>
    public static string Kind(object? value) => value switch
    {
        null => "null",
        bool => "a bool",
        double => "a number",
        string => "a string",
        EnumValue member => $"the enum value {member}",
        _ => "something else",
    };

    /// <summary>
    /// Whole values without a decimal part, other values in the shortest form that reads back as the same
    /// number. Always with '.', never with an exponent, whatever the culture of the computer.
    /// </summary>
    private static string NumberText(double number)
    {
        if (number == 0)
        {
            return "0"; // Also negative zero.
        }

        var shortest = number.ToString("R", CultureInfo.InvariantCulture);
        var exponentAt = shortest.IndexOf('E');
        return exponentAt < 0 ? shortest : WithoutExponent(shortest, exponentAt);
    }

    /// <summary>"1.5E+20" -> "150000000000000000000", "-1E-07" -> "-0.0000001".</summary>
    private static string WithoutExponent(string text, int exponentAt)
    {
        var sign = text[0] == '-' ? "-" : "";
        var mantissa = text[sign.Length..exponentAt];
        var exponent = int.Parse(text.AsSpan(exponentAt + 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

        var pointAt = mantissa.IndexOf('.');
        var digits = mantissa.Replace(".", "");
        var digitsBeforePoint = (pointAt < 0 ? mantissa.Length : pointAt) + exponent;

        if (digitsBeforePoint <= 0)
        {
            return sign + "0." + new string('0', -digitsBeforePoint) + digits;
        }

        if (digitsBeforePoint >= digits.Length)
        {
            return sign + digits + new string('0', digitsBeforePoint - digits.Length);
        }

        return sign + digits[..digitsBeforePoint] + "." + digits[digitsBeforePoint..];
    }
}
