namespace ProjectH.Scripting.API;

// Contract of spec 007 (city-state node and modules panel): a description of the built-in modules for hosts,
// so a host (the modules panel) does not keep its own copy of the list. See CityModules.All.

/// <summary>A method of a built-in module as a host shows it: its name and its parameter names, in order.</summary>
public sealed record ModuleMethod(string Name, IReadOnlyList<string> Parameters);

/// <summary>A built-in module as a host shows it: its script-visible variables and methods, in the order of spec 006 M1.</summary>
public sealed record ModuleInfo(string Name, IReadOnlyList<string> Variables, IReadOnlyList<ModuleMethod> Methods);
