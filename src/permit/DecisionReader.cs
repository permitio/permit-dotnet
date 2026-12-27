using System.Collections.Generic;
using System.Text.Json;
using PermitSDK.Models;

namespace PermitSDK
{
    /// <summary>
    /// Reads the decisions in a reply of the PDP. A decision is an object with one boolean "allow".
    /// </summary>
    internal static class DecisionReader
    {
        internal static bool ReadDecision(string reply)
        {
            var root = JsonSerializer.Deserialize<JsonElement>(reply);
            var allow = ReadBoolean(root);
            // Also refuses a reply whose other fields don't have the form of the model.
            root.Deserialize<PermitCheck>();
            return allow;
        }

        /// <exception cref="JsonException">The reply doesn't answer each check once.</exception>
        internal static List<bool> ReadDecisions(string reply, int checks)
        {
            var decisions = GetAllow(JsonSerializer.Deserialize<JsonElement>(reply));
            if (decisions.ValueKind != JsonValueKind.Array || decisions.GetArrayLength() != checks)
            {
                throw new JsonException(
                    $"The PDP didn't send one decision for each of {checks} checks."
                );
            }
            var results = new List<bool>(checks);
            foreach (var decision in decisions.EnumerateArray())
            {
                results.Add(ReadBoolean(decision));
            }
            return results;
        }

        private static bool ReadBoolean(JsonElement decision)
        {
            var allow = GetAllow(decision);
            if (allow.ValueKind != JsonValueKind.True && allow.ValueKind != JsonValueKind.False)
            {
                throw new JsonException("The PDP sent an \"allow\" that isn't true or false.");
            }
            return allow.GetBoolean();
        }

        private static JsonElement GetAllow(JsonElement reply)
        {
            if (reply.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException("The PDP sent a decision that isn't an object.");
            }
            JsonElement? allow = null;
            foreach (var property in reply.EnumerateObject())
            {
                if (!property.NameEquals("allow"))
                {
                    continue;
                }
                if (allow != null)
                {
                    throw new JsonException("The PDP sent a decision with a second \"allow\".");
                }
                allow = property.Value;
            }
            return allow ?? throw new JsonException("The PDP sent a decision without \"allow\".");
        }
    }
}
