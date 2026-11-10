using ProjectH.Core;

namespace ProjectH.Core.Tests;

/// <summary>
/// Proves the test runner works and the core assembly is referenced.
/// Delete this file once the first real feature has tests.
/// </summary>
public class SanityTests
{
    [Fact]
    public void Core_assembly_is_loaded_by_the_test_runner()
    {
        Assert.Equal(CoreInfo.Name, typeof(CoreInfo).Assembly.GetName().Name);
    }
}
