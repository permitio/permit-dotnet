s/[[:blank:]]*$//
# HttpClient.Timeout ends with the headers unless the client also waits for the body.
s/HttpCompletionOption\.ResponseHeadersRead/HttpCompletionOption.ResponseContentRead/
s/\(Task\.Run(async () => await .*CancellationToken\.None)\)/\1.ConfigureAwait(false)/
# Both DELETE endpoints return either an assignment (200) or no content (204).
# Let NSwag's dedicated 204 branch handle the empty body before any deserialization.
/public virtual .*RoleAssignmentRead.* Unassign_role/ {
  s/RoleAssignmentRead/RoleAssignmentRead?/
}
/public virtual async .* Unassign_role/,/^        }/ {
  /if (status_ == 204)/,/^                        }/ {
    /string responseText_/d
    s/throw new PermitApiException("Role assignment removed successfully".*/return null;/
  }
  b
}
s/if (status_ == 200)/if (status_ >= 200 \&\& status_ < 300)/g
s/Required = Newtonsoft.Json.Required.DisallowNull/Required = Newtonsoft.Json.Required.Default/g
