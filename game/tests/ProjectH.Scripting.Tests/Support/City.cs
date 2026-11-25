using System.Globalization;
using System.Reflection;
using System.Runtime.ExceptionServices;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 "How to read them": "The city is a new CityState() with the given properties set before the run",
/// and "Afterwards means the properties of that same object after Run / RunProject returns".
///
/// A snapshot is every public property of the six module objects, read through the public contract, keyed as
/// "Module.Property" ("Housing.BuildingCount"). The calculated Economy.Profit and Health.OperationalCost are in
/// it too, so "every property is unchanged" covers them.
/// Spec 018 adds the patient lists Health.Queue and Health.InRooms, hidden from scripts: they are not numbers, so they
/// are left out of the snapshot (the health tests compare them patient by patient).
/// </summary>
public static class City
{
    /// <summary>The six module objects of a CityState, in the order of the spec's M1 table.</summary>
    public static readonly string[] Modules = ["Population", "Economy", "Housing", "Commercial", "Industry", "Health"];

    /// <summary>A new CityState() with <paramref name="set"/> applied: "The city: …".</summary>
    public static CityState Make(Action<CityState>? set = null)
    {
        var city = new CityState();
        set?.Invoke(city);
        return city;
    }

    /// <summary>"new ScriptOptions(City: city)", with MaxSteps where the criterion states it.</summary>
    public static ScriptOptions Options(CityState city, int? maxSteps = null)
        => maxSteps is int steps ? new ScriptOptions(MaxSteps: steps, City: city) : new ScriptOptions(City: city);

    /// <summary>The module object of a CityState: city.Population, city.Economy, …</summary>
    public static object Module(CityState city, string module)
    {
        var property = typeof(CityState).GetProperty(module, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"CityState has no public property {module} (spec 006 Contract).");
        return Invoke(() => property.GetValue(city))
            ?? throw new InvalidOperationException($"city.{module} is null (spec 006 Contract: module objects are not null).");
    }

    /// <summary>The public instance properties of one module object's type, in declaration order.</summary>
    public static PropertyInfo[] PropertiesOf(object moduleObject)
        => moduleObject.GetType()
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(property => property.MetadataToken)
            .ToArray();

    /// <summary>Every public property of the six module objects, as numbers.</summary>
    public static IReadOnlyDictionary<string, double> Snapshot(CityState city)
    {
        var values = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var module in Modules)
        {
            var moduleObject = Module(city, module);
            foreach (var property in PropertiesOf(moduleObject).Where(IsNumber))
            {
                var value = Invoke(() => property.GetValue(moduleObject));
                values[$"{module}.{property.Name}"] = Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }
        }

        return values;
    }

    private static bool IsNumber(PropertyInfo property)
        => property.PropertyType == typeof(int) || property.PropertyType == typeof(double) || property.PropertyType == typeof(long);

    /// <summary>
    /// "Afterwards …": the city now holds the <paramref name="before"/> values, except the ones given in
    /// <paramref name="changed"/>, which must hold the given value. Every name in <paramref name="changed"/> must be a
    /// property of the snapshot, so a typo in a test fails loudly.
    /// </summary>
    public static List<string> AfterwardsProblems(
        IReadOnlyDictionary<string, double> before,
        CityState city,
        params (string Property, double Value)[] changed)
    {
        var expected = new Dictionary<string, double>(before, StringComparer.Ordinal);
        foreach (var (property, value) in changed)
        {
            if (!expected.ContainsKey(property))
            {
                throw new ArgumentException($"\"{property}\" is not a property of the city snapshot.", nameof(changed));
            }

            expected[property] = value;
        }

        var now = Snapshot(city);
        var problems = new List<string>();
        foreach (var (property, value) in expected)
        {
            var actual = now.TryGetValue(property, out var found) ? found : double.NaN;
            if (!actual.Equals(value))
            {
                var wasChanged = changed.Any(change => change.Property == property);
                problems.Add(wasChanged
                    ? $"Afterwards: expected city.{property} == {Show(value)}, but it is {Show(actual)}."
                    : $"Afterwards: expected city.{property} unchanged at {Show(value)}, but it is {Show(actual)}.");
            }
        }

        return problems;
    }

    private static string Show(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Calls through reflection and rethrows what the property itself threw (NotImplementedException in RED).</summary>
    private static object? Invoke(Func<object?> call)
    {
        try
        {
            return call();
        }
        catch (TargetInvocationException wrapped) when (wrapped.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(wrapped.InnerException).Throw();
            throw;
        }
    }
}
