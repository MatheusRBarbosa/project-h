namespace ProjectH.Scripting.Runtime;

/// <summary>
/// A member of a built-in enum, such as TaxType.HOUSING (spec 020 N3). Equal only to the same member of the same
/// enum; prints as Enum.MEMBER.
/// </summary>
internal sealed record EnumValue(string Enum, string Member)
{
    public override string ToString() => $"{Enum}.{Member}";
}
