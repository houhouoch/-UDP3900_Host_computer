namespace PVNext.Core.Security;

public enum UserRole
{
    Operator,
    Engineer,
    Administrator
}

public enum AppCapability
{
    RunPublishedPlan,
    SendManualCommand,
    EditPlan,
    PublishPlan,
    ManageUsers
}

public static class RolePolicy
{
    public static bool IsAllowed(UserRole role, AppCapability capability) => role switch
    {
        UserRole.Operator => capability == AppCapability.RunPublishedPlan,
        UserRole.Engineer => capability is AppCapability.RunPublishedPlan
            or AppCapability.SendManualCommand
            or AppCapability.EditPlan
            or AppCapability.PublishPlan,
        UserRole.Administrator => true,
        _ => false
    };
}
