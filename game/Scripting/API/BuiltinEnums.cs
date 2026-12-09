using ProjectH.Scripting.Runtime;

namespace ProjectH.Scripting.API;

/// <summary>A built-in enum as a host shows it: its name and its members, in order (spec 020 N1).</summary>
public sealed record EnumInfo(string Name, IReadOnlyList<string> Members);

/// <summary>
/// The language's built-in enums, TaxType and ServiceType (spec 020), ZoneType (spec 033), SurplusMode (spec 035), EducationLevel (spec 043), TransportMode (spec 045), LeisureType (spec 046), IndustryTier (spec 050) and WorldEconomy (spec 051). Usable in every file without an import; their
/// names are reserved. This is the one place their members and descriptions are written.
/// </summary>
public static class BuiltinEnums
{
    internal const string TaxType = "TaxType";
    internal const string ServiceType = "ServiceType";
    internal const string ZoneType = "ZoneType";
    internal const string SurplusMode = "SurplusMode";
    internal const string EducationLevel = "EducationLevel";
    internal const string TransportMode = "TransportMode";
    internal const string LeisureType = "LeisureType";
    internal const string IndustryTier = "IndustryTier";
    internal const string WorldEconomy = "WorldEconomy";

    // Each enum and member carries its description: spec 020 N7, drafted under D-042 / D-064.
    private static readonly BuiltinEnum[] Ordered =
    [
        new(
            TaxType,
            "The kinds of building that pay tax: houses, commercial, industry and offices. Use one with Economy.set_tax_rate.",
            [
                ("HOUSING", "The tax on houses, paid from the salaries of the people who have a job."),
                ("COMMERCIAL", "The tax on commercial buildings, paid from what the shops sell."),
                ("INDUSTRY", "The tax on industry, paid from what industry makes."),
                ("OFFICE", "The tax on offices."),
            ]),
        new(
            ServiceType,
            "The city services that can get extra money. Use one with Economy.set_budget.",
            [
                ("HEALTH", "Health care: hospitals and the staff who treat sick people."),
                ("SECURITY", "The police: stations, patrol cars and the officers who crew them."),
                ("EMERGENCY", "The fire service: fire stations, fire trucks and the firefighters who crew them."),
                ("EDUCATION", "The schools of every level and their teachers."),
            ]),
        new(
            ZoneType,
            "The kinds of building a district can allow. Use them with Administration.create_district and Administration.set_zones.",
            [
                ("HOUSING", "Houses, where people live."),
                ("COMMERCIAL", "Commercial buildings: the shops."),
                ("INDUSTRY", "Industry buildings: workshops that make goods."),
                ("OFFICE", "Office buildings, where people who finished university work."),
            ]),
        new(
            SurplusMode,
            "What happens to utility left over each month. Use one with Utilities.set_surplus.",
            [
                ("WASTE", "Left-over utility is not used and is lost."),
                ("SELL", "Left-over utility is sold at Economy.utility_export_price."),
                ("STORE", "Left-over utility is kept in storage as far as it fits; the rest is lost. It is used when the city runs short."),
            ]),
        new(
            EducationLevel,
            "The levels of education, from none to advanced.",
            [
                ("NONE", "No education: where the founding people start, and half of all newcomers. No school teaches it."),
                ("BASIC", "Basic education, taught at schools."),
                ("MIDDLE", "Middle education, taught at high schools. Needs basic first."),
                ("ADVANCED", "Advanced education, taught at universities. Needs middle first."),
            ]),
        new(
            TransportMode,
            "The kinds of transport line. Use them with Transport.create_line.",
            [
                ("BUS", "Buses: cheap stops that reach the houses close by."),
                ("METRO", "The metro: costly underground stations that reach much farther."),
            ]),
        new(
            LeisureType,
            "The kinds of leisure place. Use them with the Leisure methods.",
            [
                ("PARK", "A green park. Every kind of place costs, reaches and gives the same; only its look differs."),
                ("SPORTS_COURT", "An open sports court. Every kind of place costs, reaches and gives the same; only its look differs."),
                ("PLAZA", "A small paved plaza. Every kind of place costs, reaches and gives the same; only its look differs."),
            ]),
        new(
            IndustryTier,
            "The three kinds of industry. Each one needs the goods of the one below.",
            [
                ("BASIC", "Basic industry: raw goods such as grain, ore and wood. Anyone can work there."),
                ("INTERMEDIATE", "Processing industry: turns basic goods into processed goods. Needs workers who finished at least high school."),
                ("HIGH_TECH", "High-tech industry: turns processed goods into high-value products. Needs workers who finished university."),
            ]),
        new(
            WorldEconomy,
            "The three states of the world economy.",
            [
                ("BOOM", "Other countries are doing well: prices abroad are 30 % higher, more tourists come and fewer people move in."),
                ("NORMAL", "The usual prices, newcomers and tourists."),
                ("RECESSION", "Other countries are doing badly: prices abroad are 30 % lower, fewer tourists come and more people move in."),
            ]),
    ];

    private static readonly Dictionary<string, BuiltinEnum> ByName = Ordered.ToDictionary(item => item.Info.Name, StringComparer.Ordinal);

    /// <summary>TaxType, ServiceType, ZoneType, SurplusMode, EducationLevel, TransportMode, LeisureType, IndustryTier, then WorldEconomy, members in N1 order. Read-only.</summary>
    public static IReadOnlyList<EnumInfo> All { get; } = Array.AsReadOnly(Ordered.Select(item => item.Info).ToArray());

    /// <summary>N7. Case-sensitive. ArgumentNullException for null; ArgumentException for an unknown enum.</summary>
    public static string Describe(string enumName)
    {
        ArgumentNullException.ThrowIfNull(enumName);
        return Find(enumName).Description;
    }

    /// <summary>N7. Case-sensitive. ArgumentNullException for null; ArgumentException for an unknown enum or member.</summary>
    public static string Describe(string enumName, string member)
    {
        ArgumentNullException.ThrowIfNull(enumName);
        ArgumentNullException.ThrowIfNull(member);
        if (!Find(enumName).MemberDescriptions.TryGetValue(member, out var description))
        {
            throw new ArgumentException($"The enum {enumName} has no member named '{member}'.", nameof(member));
        }

        return description;
    }

    /// <summary>Whether <paramref name="name"/> is a built-in enum, with this exact case.</summary>
    internal static bool IsEnum(string name) => ByName.ContainsKey(name);

    /// <summary>The built-in enum whose name is <paramref name="name"/> ignoring case, or null.</summary>
    internal static string? NameIgnoringCase(string name)
        => Ordered.Select(item => item.Info.Name).FirstOrDefault(known => string.Equals(known, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The value Enum.MEMBER, or null when the enum has no such member (case-sensitive).</summary>
    internal static EnumValue? Value(string enumName, string member)
        => ByName.TryGetValue(enumName, out var found) && found.MemberDescriptions.ContainsKey(member)
            ? new EnumValue(enumName, member)
            : null;

    /// <summary>Every member of the enum as the player writes it, for error messages: "TaxType.HOUSING, TaxType.COMMERCIAL or TaxType.INDUSTRY".</summary>
    internal static string Options(string enumName)
    {
        var members = Find(enumName).Info.Members.Select(member => $"{enumName}.{member}").ToArray();
        return members.Length == 1 ? members[0] : string.Join(", ", members[..^1]) + " or " + members[^1];
    }

    private static BuiltinEnum Find(string enumName)
        => ByName.TryGetValue(enumName, out var found)
            ? found
            : throw new ArgumentException($"There is no built-in enum named '{enumName}'.", nameof(enumName));

    private sealed class BuiltinEnum
    {
        public BuiltinEnum(string name, string description, (string Member, string Description)[] members)
        {
            Info = new EnumInfo(name, Array.AsReadOnly(members.Select(member => member.Member).ToArray()));
            Description = description;
            MemberDescriptions = members.ToDictionary(member => member.Member, member => member.Description, StringComparer.Ordinal);
        }

        public EnumInfo Info { get; }

        public string Description { get; }

        public IReadOnlyDictionary<string, string> MemberDescriptions { get; }
    }
}
