using PVNext.Core.Testing;

namespace PVNext.Core.Tests;

public sealed class TestPlanSerializerTests
{
    [Fact]
    public void RoundTripPreservesPlanAndSteps()
    {
        var source = TestPlan.CreateDemo();

        var json = TestPlanSerializer.Serialize(source);
        var restored = TestPlanSerializer.Deserialize(json);

        Assert.Equal(TestPlan.CurrentFormatVersion, restored.FormatVersion);
        Assert.Equal(source.Name, restored.Name);
        Assert.Equal(source.Resource, restored.Resource);
        Assert.Equal(source.Steps.Count, restored.Steps.Count);
        Assert.Equal(source.Steps[3].Command, restored.Steps[3].Command);
    }

    [Fact]
    public void NewerFormatIsRejectedWithClearMessage()
    {
        var plan = TestPlan.CreateDemo();
        plan.FormatVersion = TestPlan.CurrentFormatVersion + 1;

        var exception = Assert.Throws<NotSupportedException>(
            () => TestPlanSerializer.Deserialize(TestPlanSerializer.Serialize(plan)));

        Assert.Contains("newer", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
