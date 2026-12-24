using PermitSDK.Internal;

namespace PermitTests;

/// <summary>Routes for tests that need another path than one of the SDK.</summary>
internal static class TestRoutes
{
    public static readonly Route GetUser = Get(Target.Api, "/users/{user_id}");

    public static readonly Route GetUserFromPdp = Get(Target.Pdp, "/users/{user_id}");

    public static Route Get(Target target, string template) =>
        new("Users.GetAsync", target, HttpMethod.Get, template, Retry.AfterFailure);
}
