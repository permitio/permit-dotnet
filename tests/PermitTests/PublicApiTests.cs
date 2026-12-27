using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using PublicApiGenerator;

namespace PermitTests;

public class PublicApiTests
{
    private const string CustomerApp = "tests/CustomerApp";
    private static readonly Assembly Sdk = typeof(PermitSDK.Permit).Assembly;

    [Fact]
    public void The_public_api_is_the_reviewed_one()
    {
        var options = new ApiGeneratorOptions
        {
            IncludeAssemblyAttributes = false,
            ExcludeAttributes =
            [
                "System.Runtime.CompilerServices.AsyncIteratorStateMachineAttribute",
                "System.Runtime.CompilerServices.EnumeratorCancellationAttribute",
            ],
        };
        var actual = Sdk.GeneratePublicApi(options).ReplaceLineEndings("\n").TrimEnd() + "\n";
        Snapshot.Check("api/Permit.txt", actual);
    }

    [Fact]
    public void The_customer_project_creates_every_type_that_a_customer_can_create()
    {
        var files = Directory.EnumerateFiles(Repository.PathOf(CustomerApp), "*.cs");
        var source = string.Concat(files.Select(File.ReadAllText));
        var missing = Sdk.GetExportedTypes()
            .Where(type => !type.IsAbstract && !type.IsEnum && type.GetConstructors().Length > 0)
            .Select(type => type.Name.Split('`')[0])
            .Where(name => !Regex.IsMatch(source, $@"\bnew {name}\b"));
        Assert.Empty(missing);
    }

    /// <summary>A customer's test can create a reply and leave out what it does not need.</summary>
    [Fact]
    public void A_text_that_cannot_be_null_is_empty_in_a_new_object()
    {
        var nullability = new NullabilityInfoContext();
        var texts = Sdk.GetExportedTypes()
            .Where(type => !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null)
            .SelectMany(type => type.GetProperties(), (type, property) => (type, property))
            .Where(field => field.property.CanWrite)
            .Where(field => field.property.PropertyType == typeof(string))
            .Where(field => !field.property.IsDefined(typeof(RequiredMemberAttribute)))
            .Where(field =>
                nullability.Create(field.property).ReadState == NullabilityState.NotNull
            )
            .ToDictionary(
                field => $"{field.type.Name}.{field.property.Name}",
                field => field.property.GetValue(Activator.CreateInstance(field.type))
            );
        Assert.Contains("TenantDetails.Key", texts);
        Assert.All(texts, text => Assert.Equal("", text.Value));
    }

    [Fact]
    public void No_type_has_the_name_of_a_type_in_a_namespace_that_every_project_uses()
    {
        string[] namespaces =
        [
            "System",
            "System.Collections.Generic",
            "System.IO",
            "System.Linq",
            "System.Net.Http",
            "System.Threading",
            "System.Threading.Tasks",
        ];
        Assembly[] assemblies = [typeof(object).Assembly, typeof(HttpClient).Assembly];
        var used = assemblies
            .Concat([typeof(Enumerable).Assembly, typeof(Uri).Assembly])
            .SelectMany(assembly => assembly.GetExportedTypes())
            // A nested type such as Lock.Scope has its outer type in front of its name.
            .Where(type => !type.IsNested && namespaces.Contains(type.Namespace))
            .Select(type => type.Name)
            .ToHashSet();
        Assert.Contains("TaskStatus", used);
        Assert.DoesNotContain(Sdk.GetExportedTypes(), type => used.Contains(type.Name));
    }
}
