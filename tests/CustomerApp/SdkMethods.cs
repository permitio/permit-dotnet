// Not the code of a customer: it finds the methods of the SDK that a project never calls.
// PermitTests uses this file too.
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using PermitSDK;

/// <summary>The public methods of the SDK, and which of them an assembly calls.</summary>
internal static class SdkMethods
{
    private const BindingFlags Declared =
        BindingFlags.Instance
        | BindingFlags.Static
        | BindingFlags.Public
        | BindingFlags.DeclaredOnly;

    /// <summary>All of them, without those that every record or object has.</summary>
    public static IReadOnlyList<MethodInfo> All { get; } =
    [
        .. typeof(Permit)
            .Assembly.GetExportedTypes()
            .SelectMany(type => type.GetMethods(Declared))
            .Where(method =>
                !method.Name.StartsWith('<')
                && !method.IsSpecialName
                && method.Name != nameof(Equals)
                && method.GetBaseDefinition().DeclaringType == method.DeclaringType
            ),
    ];

    /// <summary>
    /// Returns the methods that no code of an assembly calls. It reads the compiled code, which
    /// names each overload that it calls. A call by reflection does not count.
    /// </summary>
    public static IEnumerable<MethodInfo> NotCalledBy(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var code = file.GetMetadataReader();
        var called = code
            .MemberReferences.Where(member => IsMethodOfAType(code.GetMemberReference(member)))
            .Select(member =>
                assembly.ManifestModule.ResolveMethod(MetadataTokens.GetToken(member))
            )
            .ToHashSet();
        return All.Where(method => !called.Contains(method));
    }

    /// <summary>
    /// Returns the name of a method with the types that tell its overloads apart.
    /// </summary>
    public static string TextOf(MethodInfo method) =>
        $"{method.DeclaringType!.Name}.{method.Name}("
        + string.Join(
            ", ",
            method.GetParameters().Select(parameter => parameter.ParameterType.Name)
        )
        + ")";

    private static bool IsMethodOfAType(MemberReference member) =>
        member.Parent.Kind == HandleKind.TypeReference
        && member.GetKind() == MemberReferenceKind.Method;
}
