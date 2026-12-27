using PermitSDK;

namespace PermitTests;

/// <summary>
/// What the options of every list have in common. It finds them by reflection, so new options need
/// no change here.
/// </summary>
public class ListOptionsTests
{
    private static readonly Dictionary<string, object?> Billing = new() { ["owner"] = "billing" };

    /// <summary>All options, with a page and with filters.</summary>
    public static TheoryData<string> Names =>
        [
            .. typeof(ListOptions)
                .Assembly.GetExportedTypes()
                .Where(type => type.IsAssignableTo(typeof(ListOptions)))
                .Select(type => type.Name),
        ];

    [Theory]
    [MemberData(nameof(Names))]
    public void The_text_for_a_log_has_each_filter_and_no_type_name(string name)
    {
        var type = typeof(ListOptions).Assembly.GetType($"PermitSDK.{name}", throwOnError: true)!;
        var options = Activator.CreateInstance(type)!;
        var properties = type.GetProperties();
        foreach (var property in properties)
        {
            property.SetValue(options, ValueOf(property.PropertyType));
        }
        var text = options.ToString()!;
        Assert.All(properties, property =>
            Assert.Contains($" {property.Name} = ", text, StringComparison.Ordinal)
        );
        Assert.DoesNotContain("System.", text, StringComparison.Ordinal);
    }

    /// <summary>
    /// The models of the same objects hide or show their attributes in the same way.
    /// </summary>
    [Fact]
    public void The_text_for_a_log_hides_the_attributes_that_the_models_hide()
    {
        ListOptions[] options =
        [
            new RoleListOptions { Attributes = Billing },
            new TenantListOptions { Attributes = Billing },
            new ResourceActionListOptions { Attributes = Billing },
            new ResourceActionGroupListOptions { Attributes = Billing },
            new ResourceListOptions { TypeAttributes = Billing },
        ];
        Assert.Equal(
            [
                "RoleListOptions { Page = 1, Attributes = [REDACTED], IncludeTotalCount = False }",
                "TenantListOptions { Page = 1, Attributes = [REDACTED],"
                    + " IncludeTotalCount = False }",
                "ResourceActionListOptions { Page = 1, Attributes = [REDACTED] }",
                "ResourceActionGroupListOptions { Page = 1, Attributes = [REDACTED] }",
                "ResourceListOptions { Page = 1, TypeAttributes = [REDACTED],"
                    + " IncludeBuiltIn = False, IncludeTotalCount = False }",
            ],
            options.Select(value => value.ToString())
        );
    }

    /// <summary>Returns options for each filter of a list, with only that filter set.</summary>
    internal static IEnumerable<(string Filter, ListOptions Options)> WithOneFilter(Type type)
    {
        foreach (var filter in type.GetProperties().Where(found => found.DeclaringType == type))
        {
            var options = (ListOptions)Activator.CreateInstance(type)!;
            filter.SetValue(options, ValueOf(filter.PropertyType));
            yield return (filter.Name, options);
        }
    }

    private static object ValueOf(Type type)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;
        if (value == typeof(string))
        {
            return "text";
        }
        if (value == typeof(int))
        {
            return 2;
        }
        if (value == typeof(bool))
        {
            return true;
        }
        if (value == typeof(DateTimeOffset))
        {
            return DateTimeOffset.UnixEpoch;
        }
        if (value == typeof(IReadOnlyList<string>))
        {
            return new[] { "text" };
        }
        return value == typeof(IReadOnlyDictionary<string, object?>)
            ? Billing
            : Activator.CreateInstance(value, "text")!;
    }
}
