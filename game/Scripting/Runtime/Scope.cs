namespace ProjectH.Scripting.Runtime;

/// <summary>
/// The variables of one block. A name that is not here is looked up in the enclosing blocks.
/// </summary>
internal sealed class Scope(Scope? parent)
{
    private readonly Scope? _parent = parent;
    private readonly Dictionary<string, object?> _variables = new(StringComparer.Ordinal);

    /// <summary>Creates a variable in this block. False if this block already has one with that name.</summary>
    public bool TryDeclare(string name, object? value) => _variables.TryAdd(name, value);

    /// <summary>Reads the nearest variable with that name. False if there is none.</summary>
    public bool TryGet(string name, out object? value)
    {
        for (var scope = this; scope is not null; scope = scope._parent)
        {
            if (scope._variables.TryGetValue(name, out value))
            {
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>Changes the nearest variable with that name. False if there is none.</summary>
    public bool TryAssign(string name, object? value)
    {
        for (var scope = this; scope is not null; scope = scope._parent)
        {
            if (scope._variables.ContainsKey(name))
            {
                scope._variables[name] = value;
                return true;
            }
        }

        return false;
    }
}
