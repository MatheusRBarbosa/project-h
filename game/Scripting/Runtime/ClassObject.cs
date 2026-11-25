using ProjectH.Scripting.API;
using ProjectH.Scripting.Parser;

namespace ProjectH.Scripting.Runtime;

/// <summary>
/// What the code of one file can reach besides its own variables: the functions of main.ai (main.ai only),
/// the classes and built-in city modules the file imports, the class it belongs to (reached through 'this'; null
/// in main.ai), and the scope its functions see as their top level (main.ai's top-level variables; null for
/// methods, which see none).
/// </summary>
internal sealed class CodeContext(
    IReadOnlyDictionary<string, FunctionDefinition> functions,
    IReadOnlyDictionary<string, ClassObject> imports,
    IReadOnlyDictionary<string, CityModule> modules,
    ClassObject? self,
    Scope? topLevel)
{
    public IReadOnlyDictionary<string, FunctionDefinition> Functions { get; } = functions;

    public IReadOnlyDictionary<string, ClassObject> Imports { get; } = imports;

    public IReadOnlyDictionary<string, CityModule> Modules { get; } = modules;

    public ClassObject? Self { get; } = self;

    public Scope? TopLevel { get; } = topLevel;
}

/// <summary>
/// The single shared object of a class, for one run: its attribute values and what its methods can reach.
/// Every file that imports the class reaches this same object.
/// </summary>
internal sealed class ClassObject
{
    private static readonly IReadOnlyDictionary<string, FunctionDefinition> NoFunctions = new Dictionary<string, FunctionDefinition>();

    private readonly Dictionary<string, AttributeDefinition> _attributes = new(StringComparer.Ordinal);

    /// <summary>The attributes that have a value: during set-up, the ones set so far.</summary>
    private readonly Dictionary<string, object?> _values = new(StringComparer.Ordinal);

    public ClassObject(
        ClassDefinition definition,
        IReadOnlyDictionary<string, ClassObject> imports,
        IReadOnlyDictionary<string, CityModule> modules)
    {
        Definition = definition;
        foreach (var attribute in definition.Attributes)
        {
            _attributes.Add(attribute.Name.Text, attribute);
        }

        Context = new CodeContext(NoFunctions, imports, modules, self: this, topLevel: null);
    }

    public ClassDefinition Definition { get; }

    public string Name => Definition.Name.Text;

    /// <summary>What the methods and attribute values of this class can reach.</summary>
    public CodeContext Context { get; }

    public bool TryGetAttribute(string name, out AttributeDefinition attribute) => _attributes.TryGetValue(name, out attribute!);

    public bool TryGetMethod(string name, out MethodDefinition method) => Definition.Methods.TryGetValue(name, out method!);

    /// <summary>The value of an attribute. False while the attribute has not been set yet.</summary>
    public bool TryGetValue(string name, out object? value) => _values.TryGetValue(name, out value);

    public void SetValue(string name, object? value) => _values[name] = value;
}
