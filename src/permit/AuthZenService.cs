using System.Globalization;
using System.Text.Json;
using PermitSDK.Internal;

namespace PermitSDK;

/// <summary>
/// The AuthZEN Authorization API of the PDP, for an application that already uses its terms.
/// <see cref="Permit.CheckAsync"/> and the other methods of the client ask the same PDP.
/// </summary>
/// <remarks>
/// Every question has the context of the client, <see cref="PermitClientOptions.Context"/>, but not
/// its default tenant. Name the tenant with <see cref="AuthZenResource.Tenant"/>.
/// </remarks>
public class AuthZenService
{
    private readonly Caller caller;
    private readonly DecisionDefaults defaults;

    internal AuthZenService(Caller caller, DecisionDefaults defaults) =>
        (this.caller, this.defaults) = (caller, defaults);

    /// <summary>
    /// Creates a service for test doubles. A method that the double does not override throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    protected AuthZenService()
        : this(Caller.OfTestDouble, DecisionDefaults.OfTestDouble) { }

    /// <summary>
    /// Returns the addresses of the AuthZEN API, as the PDP writes them. The cloud PDP answers this
    /// without checking the API key.
    /// </summary>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The addresses.</returns>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<AuthZenMetadata> GetMetadataAsync(
        CancellationToken cancellationToken = default
    ) =>
        caller.SendAsync(
            new Call(Routes.AuthZen.GetMetadata),
            AuthZenMetadata.ReadJson,
            cancellationToken
        );

    /// <summary>Returns whether a subject may do an action on a resource.</summary>
    /// <example>
    /// <code>
    /// var document = new AuthZenResource("document") { Id = "report-7", Tenant = "acme" };
    /// var answer = await permit.AuthZen.EvaluateAsync(
    ///     new AuthZenEvaluation(new AuthZenSubject("user", "anna"), "read", document)
    /// );
    /// Console.WriteLine(answer.Decision ? "anna may read it" : "anna may not read it");
    /// </code>
    /// </example>
    /// <param name="evaluation">The question.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The decision.</returns>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    /// <exception cref="PermitException">
    /// There is no decision. An error never looks like one: an application that wants to deny then
    /// catches this.
    /// </exception>
    public virtual Task<AuthZenDecision> EvaluateAsync(
        AuthZenEvaluation evaluation,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        return caller.SendAsync(
            new Call(Routes.AuthZen.Evaluate).WithBody(
                WithDefaults(evaluation),
                AuthZenEvaluation.WriteJson
            ),
            AuthZenDecision.ReadJson,
            cancellationToken
        );
    }

    /// <summary>Asks several questions with one request.</summary>
    /// <remarks>
    /// Split a list of thousands. The limits of the PDP container are the same as for
    /// <see cref="Permit.BulkCheckAsync"/>.
    /// </remarks>
    /// <param name="evaluations">The questions. Without any, the client sends nothing.</param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>A decision for each question, in the same order.</returns>
    /// <exception cref="ArgumentException">
    /// JSON does not have one of the values. Then the client sends none of the questions.
    /// </exception>
    /// <exception cref="PermitUnexpectedResponseException">
    /// The reply does not have one decision for each question.
    /// </exception>
    /// <exception cref="PermitException">The call failed for another reason.</exception>
    public virtual Task<IReadOnlyList<AuthZenDecision>> BulkEvaluateAsync(
        IReadOnlyList<AuthZenEvaluation> evaluations,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(evaluations);
        IReadOnlyList<AuthZenEvaluation> asked =
        [
            .. evaluations.Select(evaluation =>
                evaluation is null
                    ? throw new ArgumentException("An evaluation is null.", nameof(evaluations))
                    : WithDefaults(evaluation)
            ),
        ];
        var call = new Call(Routes.AuthZen.BulkEvaluate);
        var count = asked.Count;
        return count == 0
            ? caller.AnswerAsync<IReadOnlyList<AuthZenDecision>>(call.Route, [], cancellationToken)
            : caller.SendAsync(
                call.WithBody(asked, WriteEvaluations),
                json => ReadDecisions(json, count),
                cancellationToken
            );
    }

    /// <summary>
    /// Returns the subjects who may do an action on a resource. It reads all pages, within one time
    /// limit.
    /// </summary>
    /// <remarks>
    /// The PDP finds users, whatever the type is, and nobody for a resource without a
    /// <see cref="AuthZenResource.Tenant"/>. The PDP container finds a user whom only an
    /// attribute-based rule allows if the context has <c>enable_abac_authorized_users</c> set to
    /// true. It decides on such a rule without the context. The cloud PDP does not evaluate such
    /// rules.
    /// </remarks>
    /// <param name="subjectType">The type of the subjects, such as <c>user</c>.</param>
    /// <param name="action">The key of the action, such as <c>read</c>.</param>
    /// <param name="resource">The object or the resource type.</param>
    /// <param name="context">
    /// Values for the PDP. They win over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The subjects.</returns>
    /// <exception cref="ArgumentException">
    /// The type or the action is blank, or JSON does not have one of the values.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<AuthZenSubject>> SearchSubjectsAsync(
        string subjectType,
        string action,
        AuthZenResource resource,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subjectType);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(resource);
        return SearchAsync(
            Routes.AuthZen.SearchSubjects,
            fields =>
            {
                fields.Required("subject", subjectType, WriteType);
                fields.Required("action", action, AuthZenEvaluation.WriteAction);
                fields.Required("resource", resource, AuthZenResource.WriteJson);
            },
            context,
            AuthZenSubject.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Returns the objects of a type on which a subject has a role. This is not a decision. It
    /// reads all pages, within one time limit.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The PDP does not look at the action. It finds each object on which the subject has a role,
    /// whatever the role allows, and none that only a role in the tenant allows. Ask
    /// <see cref="BulkEvaluateAsync"/> about the objects before you allow anything.
    /// </para>
    /// <para>
    /// A result does not name the tenant of the object, and an evaluation needs it. Set
    /// <see cref="AuthZenResource.Tenant"/> first. <see cref="Permit.GetUserPermissionsAsync"/>
    /// names the tenant of each object.
    /// </para>
    /// <para>
    /// The PDP container returns the attributes that the object had at the time of the search as
    /// the properties of a result, and an evaluation of the result sends them. To decide with the
    /// attributes that Permit has then, set <see cref="AuthZenResource.Properties"/> to an empty
    /// dictionary. The cloud PDP does not return the attributes of an object.
    /// </para>
    /// </remarks>
    /// <param name="subject">Who acts.</param>
    /// <param name="action">The key of the action, which AuthZEN requires.</param>
    /// <param name="resourceType">The key of the resource type, such as <c>document</c>.</param>
    /// <param name="context">
    /// Values for the PDP. They win over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>The objects.</returns>
    /// <exception cref="ArgumentException">
    /// The action or the type is blank, the type has a colon, or JSON does not have one of the
    /// values.
    /// </exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<AuthZenResource>> SearchResourcesAsync(
        AuthZenSubject subject,
        string action,
        string resourceType,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        Resource.CheckType(resourceType, "The search finds the objects of a whole type.");
        return SearchAsync(
            Routes.AuthZen.SearchResources,
            fields =>
            {
                fields.Required("subject", subject, AuthZenSubject.WriteJson);
                fields.Required("action", action, AuthZenEvaluation.WriteAction);
                fields.Required("resource", resourceType, WriteType);
            },
            context,
            AuthZenResource.ReadJson,
            cancellationToken
        );
    }

    /// <summary>
    /// Returns the actions that the roles of a subject on a resource allow. It reads all pages,
    /// within one time limit.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The PDP leaves out what a role in the tenant allows. For a resource type, it returns each
    /// action that the subject may do on at least one object of the type. Ask
    /// <see cref="EvaluateAsync"/> about an object before you allow anything on it.
    /// </para>
    /// <para>
    /// Pass a resource without a tenant here, because the PDP container can find nothing with one.
    /// An evaluation needs the tenant.
    /// </para>
    /// </remarks>
    /// <param name="subject">Who acts.</param>
    /// <param name="resource">The object or the resource type.</param>
    /// <param name="context">
    /// Values for the PDP. They win over <see cref="PermitClientOptions.Context"/>.
    /// </param>
    /// <param name="cancellationToken">Ends the call.</param>
    /// <returns>
    /// The actions, each with its resource type, such as <c>document:read</c>. An evaluation takes
    /// only the part after the colon.
    /// </returns>
    /// <exception cref="ArgumentException">JSON does not have one of the values.</exception>
    /// <exception cref="PermitException">The call failed.</exception>
    public virtual Task<IReadOnlyList<string>> SearchActionsAsync(
        AuthZenSubject subject,
        AuthZenResource resource,
        IReadOnlyDictionary<string, object?>? context = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(resource);
        return SearchAsync(
            Routes.AuthZen.SearchActions,
            fields =>
            {
                fields.Required("subject", subject, AuthZenSubject.WriteJson);
                fields.Required("resource", resource, AuthZenResource.WriteJson);
            },
            context,
            json => json.Object("AuthZenAction").Required("name", JsonInput.Text),
            cancellationToken
        );
    }

    private AuthZenEvaluation WithDefaults(AuthZenEvaluation evaluation) =>
        evaluation with
        {
            Context = defaults.ContextWith(evaluation.Context),
        };

    /// <summary>Returns the results of all pages of a search.</summary>
    /// <param name="route">The operation.</param>
    /// <param name="writeQuestion">Writes the fields that are the same for every page.</param>
    /// <param name="context">The context of the customer.</param>
    /// <param name="read">Reads a result.</param>
    /// <param name="cancellationToken">Ends the search.</param>
    private Task<IReadOnlyList<T>> SearchAsync<T>(
        Route route,
        Action<JsonObjectOutput> writeQuestion,
        IReadOnlyDictionary<string, object?>? context,
        JsonRead<T> read,
        CancellationToken cancellationToken
    )
    {
        var merged = defaults.ContextWith(context);
        List<T> found = [];
        HashSet<string> tokens = [];
        return caller.WithinLimitAsync(route, ReadAllAsync, cancellationToken);

        async Task<IReadOnlyList<T>> ReadAllAsync(CancellationToken stop)
        {
            // AuthZEN writes an empty token when there is no other page.
            var token = "";
            do
            {
                var call = new Call(route).WithBody(token, Write);
                token = await caller.SendAsync(call, AddPage, stop).ConfigureAwait(false);
            } while (token.Length > 0);
            return [.. found];
        }

        void Write(JsonOutput json, string token)
        {
            var fields = json.Object("AuthZenSearch");
            writeQuestion(fields);
            fields.Optional("context", Values.UnlessEmpty(merged), JsonOutput.AnyObject);
            fields.Optional("page", token.Length > 0 ? token : null, WritePage);
            fields.End();
        }

        string AddPage(JsonInput json)
        {
            var fields = json.Object("AuthZenResults");
            found.AddRange(fields.Required("results", JsonInput.List(read)));
            var next = fields.Optional("page", ReadNextToken) ?? "";
            return next.Length == 0 || tokens.Add(next)
                ? next
                : throw new JsonException("the reply names a next page that it named before");
        }
    }

    private static void WriteType(JsonOutput json, string type)
    {
        var fields = json.Object("AuthZenType");
        fields.Required("type", type, JsonOutput.Text);
        fields.End();
    }

    private static void WriteEvaluations(
        JsonOutput json,
        IReadOnlyList<AuthZenEvaluation> evaluations
    )
    {
        var fields = json.Object("AuthZenEvaluations");
        fields.Required(
            "evaluations",
            evaluations,
            JsonOutput.List<AuthZenEvaluation>(AuthZenEvaluation.WriteJson)
        );
        fields.End();
    }

    private static void WritePage(JsonOutput json, string token)
    {
        var fields = json.Object("AuthZenPage");
        fields.Required("next_token", token, JsonOutput.Text);
        fields.End();
    }

    private static string ReadNextToken(JsonInput json) =>
        json.Object("AuthZenPage").Optional("next_token", JsonInput.Text) ?? "";

    private static IReadOnlyList<AuthZenDecision> ReadDecisions(JsonInput json, int evaluations)
    {
        var found = json.Object("AuthZenDecisions")
            .Required("evaluations", JsonInput.List(AuthZenDecision.ReadJson));
        return found.Count == evaluations
            ? found
            : throw new JsonException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"the reply has {found.Count} decisions for {evaluations} evaluations"
                )
            );
    }
}
