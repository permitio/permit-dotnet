using System.Net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PermitSDK;
using PermitSDK.OpenAPI.Models;

namespace Documents;

/// <summary>Writes and reads users and their roles.</summary>
public sealed class Users(Permit permit)
{
    public async Task Hire(string key)
    {
        var user = new UserCreate
        {
            Key = key,
            Attributes = new { hired = DateTime.UtcNow, level = 3 }, // DOTNET-2-35
        };
        await permit.Api.SyncUser(user);
    }

    public async Task Import(string key, string json)
    {
        var profile = JObject.Parse(json); // DOTNET-2-35
        var user = new UserCreate { Key = key, Attributes = profile }; // DOTNET-2-35
        await permit.Api.SyncUser(user);
    }

    public async Task ClearDescription(string role)
    {
        await permit.Api.UpdateRole(role, new RoleUpdate { Description = null }); // DOTNET-2-14
    }

    public async Task Delete(string email)
    {
        await permit.Api.DeleteUser(Uri.EscapeDataString(email)); // DOTNET-2-17
    }

    public async Task DeleteTenant(string name)
    {
        await permit.Api.DeleteTenant(WebUtility.UrlEncode(name)); // DOTNET-2-17
    }

    public async Task<int> Level(string key)
    {
        var user = await permit.Api.GetUser(key);
        var attributes = (JObject)user.Attributes; // DOTNET-2-12
        JToken level = attributes["level"]; // DOTNET-2-12
        return level.Value<int>();
    }

    public async Task<string> Department(string key)
    {
        var user = await permit.Api.GetUser(key);
        dynamic attributes = user.Attributes; // DOTNET-2-12
        return attributes.department;
    }

    public async Task<Profile> Profile(string key)
    {
        var user = await permit.Api.GetUser(key);
        var json = user.Attributes.ToString(); // DOTNET-2-12
        return JsonConvert.DeserializeObject<Profile>(json); // DOTNET-2-12
    }

    public async Task<DateTime[]> Dates(string key)
    {
        var user = await permit.Api.GetUser(key);
        var attributes = (JObject)user.Attributes; // DOTNET-2-12
        var hired = (DateTime)attributes["hired"]; // DOTNET-2-19
        var promoted = attributes.Value<DateTime>("promoted"); // DOTNET-2-19
        return [hired, promoted, user.Created_at.LocalDateTime]; // DOTNET-2-19
    }

    public async Task<string> Export(string key)
    {
        return JsonConvert.SerializeObject(await permit.Api.GetUser(key)); // DOTNET-2-13
    }

    public async Task<string> ExportRole(string key)
    {
        var role = await permit.Api.GetRole(key);
        return System.Text.Json.JsonSerializer.Serialize(role); // DOTNET-2-13
    }

    public async Task<string[]> Ids(string key)
    {
        var user = await permit.Api.GetUser(key);
        return
        [
            user.Id.ToString(), // DOTNET-2-34
            $"user-{user.Id}", // DOTNET-2-34
            user.Organization_id.ToString(), // DOTNET-2-34
        ];
    }

    public static string Describe(UserInTenant member)
    {
        if (member.Status == UserStatus.Active) // DOTNET-2-18
        {
            return "active";
        }
        return member.Status != UserStatus.Pending ? "left" : "invited"; // DOTNET-2-18
    }

    public static bool CanLogIn(UserInTenant member)
    {
        return member.Status switch // DOTNET-2-18
        {
            UserStatus.Pending => false,
            _ => true,
        };
    }

    public async Task<List<string>> Roles(string key)
    {
        var assignments = await permit.Api.ListAssignedRoles(key); // DOTNET-2-33
        return [.. assignments.Data.Select(assignment => assignment.Role)];
    }

    public async Task<List<RoleRead>> AllRoles()
    {
        var roles = new List<RoleRead>();
        for (var number = 1; ; number++)
        {
            var page = await permit.Api.ListRoles(page: number, perPage: 100); // DOTNET-2-33
            roles.AddRange(page.Data);
            if (number >= page.Page_count || roles.Count >= page.Total_count) // DOTNET-2-33
            {
                return roles;
            }
        }
    }
}

/// <summary>The attributes of a user.</summary>
public sealed record Profile(string Department, int Level);
