using PVNext.Core.Security;

namespace PVNext.Core.Tests;

public sealed class AuthorizationTests
{
    [Fact]
    public void OperatorCanRunButCannotEditOrSendScpi()
    {
        Assert.True(RolePolicy.IsAllowed(UserRole.Operator, AppCapability.RunPublishedPlan));
        Assert.False(RolePolicy.IsAllowed(UserRole.Operator, AppCapability.EditPlan));
        Assert.False(RolePolicy.IsAllowed(UserRole.Operator, AppCapability.SendManualCommand));
    }

    [Fact]
    public void AdministratorHasEveryCapability()
    {
        foreach (var capability in Enum.GetValues<AppCapability>())
        {
            Assert.True(RolePolicy.IsAllowed(UserRole.Administrator, capability));
        }
    }
}
