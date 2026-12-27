# Generated clients of 1.x

Version 2.0 has no public generated clients. This page lists every call of the two clients that 1.x
generated from the current specs, `PermitSDK.OpenAPI.PermitClient` for the API and
`PermitSDK.PDP.OpenAPI.PermitClient` for the PDP, with the method that replaces it. The entry
[DOTNET-2-29](../MIGRATION.md#dotnet-2-29--generated-clients) explains the change. The last section
lists the [models with another name](#models-with-another-name).

- Each call has a synchronous and an `Async` form in 1.x. The tables name it without `Async`.
- A method in the tables belongs to a service of the client: `Users.GetAsync` is
  `permit.Users.GetAsync`. `Permit.CheckAsync` is `permit.CheckAsync`.
- The project and the environment are no arguments any more. They come from the API key or from
  `WithScope`.
- "Through the PDP" means that the 1.x call wrote to the PDP and not to the API. In 2.0 the same
  method does that on the service that its `WithWaitForSync` returns.

## API calls with a method in 2.0

187 calls.

| 1.x call | 2.0 method |
| --- | --- |
| `Add_user_to_tenant` | `Tenants.AddUserAsync` |
| `Approve_access_request` | `AccessRequests.ApproveAsync` |
| `Approve_access_request_v2_elements__proj_id___env_id__config__elements_config_id__access_requests__access_request_id__approve_put` | `Elements.ApproveAccessRequestAsync` |
| `Approve_operation_approval` | `Elements.ApproveOperationApprovalAsync` |
| `Approve_user_invite` | `UserInvites.ApproveAsync` |
| `Assign_group_to_group` | `Groups.JoinGroupAsync` |
| `Assign_permissions_to_resource_role` | `ResourceRoles.AssignPermissionsAsync` |
| `Assign_permissions_to_role` | `Roles.AssignPermissionsAsync` |
| `Assign_role` | `RoleAssignments.AssignAsync` |
| `Assign_role_to_group` | `Groups.AssignRoleToGroupAsync` |
| `Assign_role_to_user` | `Users.AssignRoleAsync` |
| `Assign_set_permissions` | `ConditionSetRules.CreateAsync` |
| `Assign_user_to_group` | `Groups.AssignUserToGroupAsync` |
| `Associate_policy_guard_scope` | `PolicyGuards.AssociateProjectAsync` |
| `Bulk_assign_role` | `RoleAssignments.BulkAssignAsync` |
| `Bulk_create_or_replace_roles` | `Roles.BulkReplaceAsync` |
| `Bulk_create_relationship_tuples` | `RelationshipTuples.BulkCreateAsync` |
| `Bulk_create_tenants` | `Tenants.BulkCreateAsync` |
| `Bulk_create_users` | `Users.BulkCreateAsync` |
| `Bulk_delete_relationship_tuples` | `RelationshipTuples.BulkDeleteAsync` |
| `Bulk_delete_resource_instances` | `ResourceInstances.BulkDeleteAsync` |
| `Bulk_delete_tenants` | `Tenants.BulkDeleteAsync` |
| `Bulk_delete_users` | `Users.BulkDeleteAsync` |
| `Bulk_replace_resource_instances` | `ResourceInstances.BulkReplaceAsync` |
| `Bulk_replace_users` | `Users.BulkReplaceAsync` |
| `Bulk_unassign_role` | `RoleAssignments.BulkUnassignAsync` |
| `Cancel_access_request` | `AccessRequests.CancelAsync` |
| `Cancel_access_request_v2_elements__proj_id___env_id__config__elements_config_id__access_requests__access_request_id__cancel_put` | `Elements.CancelAccessRequestAsync` |
| `Cancel_operation_approval` | `Elements.CancelOperationApprovalAsync` |
| `Copy_environment` | `Environments.CopyAsync` |
| `Copy_environment_async` | `Environments.StartCopyAsync` |
| `Create_access_request` | `AccessRequests.CreateAsync` |
| `Create_access_request_v2_elements__proj_id___env_id__config__elements_config_id__access_requests_post` | `Elements.CreateAccessRequestAsync` |
| `Create_api_key` | `ApiKeys.CreateAsync` |
| `Create_condition_set` | `ConditionSets.CreateAsync` |
| `Create_elements_config` | `ElementsConfigs.CreateAsync` |
| `Create_environment` | `Environments.CreateAsync` |
| `Create_group` | `Groups.CreateAsync` |
| `Create_implicit_grant` | `ResourceRoles.CreateRoleDerivationAsync` |
| `Create_operation_approval` | `Elements.CreateOperationApprovalAsync` |
| `Create_policy_guard_rule` | `PolicyGuards.CreateRuleAsync` |
| `Create_policy_guard_scope` | `PolicyGuards.CreateScopeAsync` |
| `Create_project` | `Projects.CreateAsync` |
| `Create_proxy_config` | `ProxyConfigs.CreateAsync` |
| `Create_relationship_tuple` | `RelationshipTuples.CreateAsync` |
| `Create_resource` | `Resources.CreateAsync` |
| `Create_resource_action` | `ResourceActions.CreateAsync` |
| `Create_resource_action_group` | `ResourceActionGroups.CreateAsync` |
| `Create_resource_attribute` | `ResourceAttributes.CreateAsync` |
| `Create_resource_instance` | `ResourceInstances.CreateAsync` |
| `Create_resource_relation` | `ResourceRelations.CreateAsync` |
| `Create_resource_role` | `ResourceRoles.CreateAsync` |
| `Create_role` | `Roles.CreateAsync` |
| `Create_tenant` | `Tenants.CreateAsync` |
| `Create_user` | `Users.CreateAsync` |
| `Create_user_attribute` | `UserAttributes.CreateAsync` |
| `Create_user_invite` | `UserInvites.CreateAsync` |
| `Delete_api_key` | `ApiKeys.DeleteAsync` |
| `Delete_condition_set` | `ConditionSets.DeleteAsync` |
| `Delete_elements_config` | `ElementsConfigs.DeleteAsync` |
| `Delete_environment` | `Environments.DeleteAsync` |
| `Delete_group` | `Groups.DeleteAsync` |
| `Delete_implicit_grant` | `ResourceRoles.DeleteRoleDerivationAsync` |
| `Delete_policy_guard_rule` | `PolicyGuards.DeleteRuleAsync` |
| `Delete_policy_guard_scope` | `PolicyGuards.DeleteScopeAsync` |
| `Delete_project` | `Projects.DeleteAsync` |
| `Delete_proxy_config` | `ProxyConfigs.DeleteAsync` |
| `Delete_relationship_tuple` | `RelationshipTuples.DeleteAsync` |
| `Delete_resource` | `Resources.DeleteAsync` |
| `Delete_resource_action` | `ResourceActions.DeleteAsync` |
| `Delete_resource_action_group` | `ResourceActionGroups.DeleteAsync` |
| `Delete_resource_attribute` | `ResourceAttributes.DeleteAsync` |
| `Delete_resource_instance` | `ResourceInstances.DeleteAsync` |
| `Delete_resource_relation` | `ResourceRelations.DeleteAsync` |
| `Delete_resource_role` | `ResourceRoles.DeleteAsync` |
| `Delete_role` | `Roles.DeleteAsync` |
| `Delete_tenant` | `Tenants.DeleteAsync` |
| `Delete_tenant_user` | `Tenants.RemoveUserAsync` |
| `Delete_user` | `Users.DeleteAsync` |
| `Delete_user_attribute` | `UserAttributes.DeleteAsync` |
| `Delete_user_invite` | `UserInvites.DeleteAsync` |
| `Deny_access_request` | `AccessRequests.DenyAsync` |
| `Deny_access_request_v2_elements__proj_id___env_id__config__elements_config_id__access_requests__access_request_id__deny_put` | `Elements.DenyAccessRequestAsync` |
| `Deny_operation_approval` | `Elements.DenyOperationApprovalAsync` |
| `Disassociate_policy_guard_scope` | `PolicyGuards.DisassociateProjectAsync` |
| `Get_access_request` | `AccessRequests.GetAsync` |
| `Get_access_request_v2_elements__proj_id___env_id__config__elements_config_id__access_requests__access_request_id__get` | `Elements.GetAccessRequestAsync` |
| `Get_api_key` | `ApiKeys.GetAsync` |
| `Get_api_key_scope` | `Permit.GetScopeAsync` |
| `Get_condition_set` | `ConditionSets.GetAsync` |
| `Get_condition_set_ancestors` | `ConditionSets.GetAncestorsAsync` |
| `Get_condition_set_descendants` | `ConditionSets.GetDescendantsAsync` |
| `Get_copy_environment_async_result` | `Environments.GetCopyResultAsync` |
| `Get_detailed_audit_log` | `AuditLogs.GetAsync` |
| `Get_direct_group` | `Groups.GetAsync` |
| `Get_elements_config` | `ElementsConfigs.GetAsync` |
| `Get_environment` | `Environments.GetAsync` |
| `Get_environment_api_key` | `ApiKeys.GetEnvironmentKeyAsync` |
| `Get_operation_approval` | `Elements.GetOperationApprovalAsync` |
| `Get_policy_guard_scope` | `PolicyGuards.GetScopeAsync` |
| `Get_project` | `Projects.GetAsync` |
| `Get_proxy_config` | `ProxyConfigs.GetAsync` |
| `Get_resource` | `Resources.GetAsync` |
| `Get_resource_action` | `ResourceActions.GetAsync` |
| `Get_resource_action_group` | `ResourceActionGroups.GetAsync` |
| `Get_resource_attribute` | `ResourceAttributes.GetAsync` |
| `Get_resource_instance` | `ResourceInstances.GetAsync` |
| `Get_resource_relation` | `ResourceRelations.GetAsync` |
| `Get_resource_role` | `ResourceRoles.GetAsync` |
| `Get_resource_role_ancestors` | `ResourceRoles.GetAncestorsAsync` |
| `Get_resource_role_descendants` | `ResourceRoles.GetDescendantsAsync` |
| `Get_role` | `Roles.GetAsync` |
| `Get_role_ancestors` | `Roles.GetAncestorsAsync` |
| `Get_role_descendants` | `Roles.GetDescendantsAsync` |
| `Get_tenant` | `Tenants.GetAsync` |
| `Get_user` | `Users.GetAsync` |
| `Get_user_attribute` | `UserAttributes.GetAsync` |
| `Get_user_invite` | `UserInvites.GetAsync` |
| `List_access_requests` | `AccessRequests.ListAllAsync`, `AccessRequests.ListAsync` |
| `List_access_requests_v2_elements__proj_id___env_id__config__elements_config_id__access_requests_get` | `Elements.ListAccessRequestsAsync`, `Elements.ListAllAccessRequestsAsync` |
| `List_api_keys` | `ApiKeys.ListAllAsync`, `ApiKeys.ListAsync` |
| `List_audit_logs` | `AuditLogs.ListAllAsync`, `AuditLogs.ListAsync` |
| `List_condition_sets` | `ConditionSets.ListAllAsync`, `ConditionSets.ListAsync` |
| `List_direct_group` | `Groups.ListAllAsync`, `Groups.ListAsync` |
| `List_elements_configs` | `ElementsConfigs.ListAllAsync`, `ElementsConfigs.ListAsync` |
| `List_environments` | `Environments.ListAllAsync`, `Environments.ListAsync` |
| `List_group_children` | `Groups.ListAllChildrenAsync`, `Groups.ListChildrenAsync` |
| `List_group_parents` | `Groups.ListAllParentsAsync`, `Groups.ListParentsAsync` |
| `List_group_roles` | `Groups.ListAllRolesAsync`, `Groups.ListRolesAsync` |
| `List_group_users` | `Groups.ListAllUsersAsync`, `Groups.ListUsersAsync` |
| `List_operation_approvals` | `Elements.ListAllOperationApprovalsAsync`, `Elements.ListOperationApprovalsAsync` |
| `List_pdp_configs` | `Pdps.ListAllAsync`, `Pdps.ListAsync` |
| `List_policy_guard_rules` | `PolicyGuards.ListAllRulesAsync`, `PolicyGuards.ListRulesAsync` |
| `List_policy_guard_scopes` | `PolicyGuards.ListAllScopesAsync`, `PolicyGuards.ListScopesAsync` |
| `List_projects` | `Projects.ListAllAsync`, `Projects.ListAsync` |
| `List_proxy_configs` | `ProxyConfigs.ListAllAsync`, `ProxyConfigs.ListAsync` |
| `List_relationship_tuples` | `RelationshipTuples.ListAllAsync`, `RelationshipTuples.ListAsync` |
| `List_relationship_tuples_detailed` | `RelationshipTuples.ListAllDetailedAsync`, `RelationshipTuples.ListDetailedAsync` |
| `List_resource_action_groups` | `ResourceActionGroups.ListAllAsync`, `ResourceActionGroups.ListAsync` |
| `List_resource_actions` | `ResourceActions.ListAllAsync`, `ResourceActions.ListAsync` |
| `List_resource_attributes` | `ResourceAttributes.ListAllAsync`, `ResourceAttributes.ListAsync` |
| `List_resource_instances` | `ResourceInstances.ListAllAsync`, `ResourceInstances.ListAsync` |
| `List_resource_instances_detailed` | `ResourceInstances.ListAllDetailedAsync`, `ResourceInstances.ListDetailedAsync` |
| `List_resource_relations` | `ResourceRelations.ListAllAsync`, `ResourceRelations.ListAsync` |
| `List_resource_roles` | `ResourceRoles.ListAllAsync`, `ResourceRoles.ListAsync` |
| `List_resources` | `Resources.ListAllAsync`, `Resources.ListAsync` |
| `List_role_assignments` | `RoleAssignments.ListAllAsync`, `RoleAssignments.ListAsync`, `Users.ListAllAssignedRolesAsync` |
| `List_role_assignments_detailed` | `RoleAssignments.ListAllDetailedAsync`, `RoleAssignments.ListDetailedAsync` |
| `List_roles` | `Roles.ListAllAsync`, `Roles.ListAsync` |
| `List_set_permissions` | `ConditionSetRules.ListAllAsync`, `ConditionSetRules.ListAsync` |
| `List_tenant_users` | `Tenants.ListAllTenantUsersAsync`, `Tenants.ListTenantUsersAsync` |
| `List_tenants` | `Tenants.ListAllAsync`, `Tenants.ListAsync` |
| `List_user_attributes` | `UserAttributes.ListAllAsync`, `UserAttributes.ListAsync` |
| `List_user_invites` | `UserInvites.ListAllAsync`, `UserInvites.ListAsync` |
| `List_users` | `Users.ListAllAsync`, `Users.ListAsync` |
| `Remove_group_from_group` | `Groups.LeaveGroupAsync` |
| `Remove_permissions_from_resource_role` | `ResourceRoles.RemovePermissionsAsync` |
| `Remove_permissions_from_role` | `Roles.RemovePermissionsAsync` |
| `Remove_role_from_group` | `Groups.RemoveRoleFromGroupAsync` |
| `Remove_user_from_group` | `Groups.RemoveUserFromGroupAsync` |
| `Replace_resource` | `Resources.ReplaceAsync` |
| `Replace_user` | `Users.SyncAsync` |
| `Rotate_api_key` | `ApiKeys.RotateSecretAsync` |
| `Stats_environments` | `Environments.GetStatsAsync` |
| `Unassign_role` | `RoleAssignments.UnassignAsync` |
| `Unassign_role_from_user` | `Users.UnassignRoleAsync` |
| `Unassign_set_permissions` | `ConditionSetRules.DeleteAsync` |
| `Update_access_request_reviewer` | `AccessRequests.UpdateReviewerAsync` |
| `Update_access_request_reviewer_v2_elements__proj_id___env_id__config__elements_config_id__access_requests__access_request_id__reviewer_patch` | `Elements.UpdateAccessRequestReviewerAsync` |
| `Update_condition_set` | `ConditionSets.UpdateAsync` |
| `Update_elements_config` | `ElementsConfigs.UpdateAsync` |
| `Update_environment` | `Environments.UpdateAsync` |
| `Update_implicit_grants_conditions` | `ResourceRoles.UpdateRoleDerivationConditionsAsync` |
| `Update_operation_approval_reviewer` | `Elements.UpdateOperationApprovalReviewerAsync` |
| `Update_project` | `Projects.UpdateAsync` |
| `Update_proxy_config` | `ProxyConfigs.UpdateAsync` |
| `Update_resource` | `Resources.UpdateAsync` |
| `Update_resource_action` | `ResourceActions.UpdateAsync` |
| `Update_resource_action_group` | `ResourceActionGroups.UpdateAsync` |
| `Update_resource_attribute` | `ResourceAttributes.UpdateAsync` |
| `Update_resource_instance` | `ResourceInstances.UpdateAsync` |
| `Update_resource_role` | `ResourceRoles.UpdateAsync` |
| `Update_role` | `Roles.UpdateAsync` |
| `Update_tenant` | `Tenants.UpdateAsync` |
| `Update_user` | `Users.UpdateAsync` |
| `Update_user_attribute` | `UserAttributes.UpdateAsync` |
| `Update_user_invite` | `UserInvites.UpdateAsync` |

## PDP calls with a method in 2.0

19 calls.

| 1.x call | 2.0 method |
| --- | --- |
| `Assign_user_role_facts_users__user_id__roles_post` | `Users.AssignRoleAsync`, through the PDP |
| `Authorized_users_authorized_users_post` | `Permit.GetAuthorizedUsersAsync` |
| `Create_relationship_tuple_facts_relationship_tuples_post` | `RelationshipTuples.CreateAsync`, through the PDP |
| `Create_resource_instance_facts_resource_instances_post` | `ResourceInstances.CreateAsync`, through the PDP |
| `Create_role_assignment_facts_role_assignments_post` | `RoleAssignments.AssignAsync`, through the PDP |
| `Create_tenant_facts_tenants_post` | `Tenants.CreateAsync`, through the PDP |
| `Create_user_facts_users_post` | `Users.CreateAsync`, through the PDP |
| `Delete_role_assignment_facts_role_assignments_delete` | `RoleAssignments.UnassignAsync`, through the PDP |
| `Get_User_Permissions_user_permissions_post` | `Permit.GetUserPermissionsAsync` |
| `Get_User_Tenants_user_tenants_post` | `Permit.GetUserTenantsAsync` |
| `Is_allowed_all_tenants_allowed_all_tenants_post` | `Permit.CheckInAllTenantsAsync` |
| `Is_allowed_allowed_post` | `Permit.CheckAsync` |
| `Is_allowed_bulk_allowed_bulk_post` | `Permit.BulkCheckAsync`, `Permit.FilterObjectsAsync` |
| `Is_allowed_url_allowed_url_post` | `Permit.CheckUrlAsync` |
| `List_role_assignments_local_role_assignments_get` | `Permit.ListAllLocalRoleAssignmentsAsync`, `Permit.ListLocalRoleAssignmentsAsync` |
| `Sync_user_facts_users__user_id__put` | `Users.SyncAsync`, through the PDP |
| `Unassign_user_role_facts_users__user_id__roles_delete` | `Users.UnassignRoleAsync`, through the PDP |
| `Update_resource_instance_facts_resource_instances__instance_id__patch` | `ResourceInstances.UpdateAsync`, through the PDP |
| `Update_user_facts_users__user_id__patch` | `Users.UpdateAsync`, through the PDP |

## Calls without a method in 2.0

82 calls. Send the request yourself if you need one, as in the example of
[DOTNET-2-29](../MIGRATION.md#dotnet-2-29--generated-clients).

### Account admin

Account and organization administration: organizations, members, invites, the API history, the
activity log and data export, which the dashboard and the CLI cover.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Cancel_invite` | API | `DELETE /v2/orgs/{org_id}/invites/{invite_id}` |
| `Create_organization` | API | `POST /v2/orgs` |
| `Create_organization_members` | API | `POST /v2/members` |
| `Delete_organization` | API | `DELETE /v2/orgs/{org_id}` |
| `Delete_organization_member` | API | `DELETE /v2/members/{member_id}` |
| `Delete_organization_permissions` | API | `DELETE /v2/members` |
| `Get_active_organization` | API | `GET /v2/orgs/active/org` |
| `Get_api_event_v2_history__event_id__get` | API | `GET /v2/history/{event_id}` |
| `Get_authenticated_member` | API | `GET /v2/members/me` |
| `Get_organization` | API | `GET /v2/orgs/{org_id}` |
| `Get_organization_member` | API | `GET /v2/members/{member_id}` |
| `Get_request_body_v2_history__event_id__request_get` | API | `GET /v2/history/{event_id}/request` |
| `Get_response_body_v2_history__event_id__response_get` | API | `GET /v2/history/{event_id}/response` |
| `Invite_members_to_organization` | API | `POST /v2/orgs/{org_id}/invites` |
| `List_activity_events` | API | `GET /v2/activity` |
| `List_activity_types` | API | `GET /v2/activity/types` |
| `List_api_events_v2_history_get` | API | `GET /v2/history` |
| `List_organization_invites` | API | `GET /v2/orgs/{org_id}/invites` |
| `List_organization_members` | API | `GET /v2/members` |
| `List_organizations` | API | `GET /v2/orgs` |
| `Stats_organization` | API | `GET /v2/orgs/{org_id}/stats` |
| `Update_organization` | API | `PATCH /v2/orgs/{org_id}` |
| `Update_organization_member` | API | `PATCH /v2/members/{member_id}` |

### Dashboard only

Setup forms and helpers of the dashboard: email configurations and templates, and the check of a
JWKS URL.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Create_or_update_email_configuration` | API | `POST /v2/facts/{proj_id}/{env_id}/email_configurations` |
| `Get_email_configuration` | API | `GET /v2/facts/{proj_id}/{env_id}/email_configurations` |
| `Get_template_by_type` | API | `GET /v2/facts/{proj_id}/{env_id}/email_templates/{template_type}` |
| `List_templates` | API | `GET /v2/facts/{proj_id}/{env_id}/email_templates/` |
| `Send_test_email` | API | `POST /v2/facts/{proj_id}/{env_id}/email_configurations/send_test_email` |
| `Send_test_email_by_type` | API | `POST /v2/facts/{proj_id}/{env_id}/email_templates/{template_type}/send_test_email` |
| `Test_jwks_by_url` | API | `POST /v2/projects/{proj_id}/envs/{env_id}/test_jwks` |
| `Update_template_by_type` | API | `POST /v2/facts/{proj_id}/{env_id}/email_templates/{template_type}` |

### Deprecated

Deprecated in the spec; the SDK uses the route that replaces it, where there is one.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Get_api_event` | API | `GET /v2/deprecated/history/{event_id}` |
| `Get_group` | API | `GET /v2/schema/{proj_id}/{env_id}/groups/{group_instance_key}` |
| `Get_policy_store_details_policy_store_config_get` | PDP | `GET /policy-store/config` |
| `Get_request_body` | API | `GET /v2/deprecated/history/{event_id}/request` |
| `Get_response_body` | API | `GET /v2/deprecated/history/{event_id}/response` |
| `List_activity_events_v2_deprecated_activity_get` | API | `GET /v2/deprecated/activity` |
| `List_activity_types_v2_deprecated_activity_types_get` | API | `GET /v2/deprecated/activity/types` |
| `List_api_events` | API | `GET /v2/deprecated/history` |
| `List_group` | API | `GET /v2/schema/{proj_id}/{env_id}/groups` |

### Elements session

Routes that the embedded pages of Permit Elements call with the session of a logged-in user. An
application manages users, roles and invites, and reads audit logs, with its API key.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Elements_assign_role_to_user` | API | `POST /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/users/{user_id}/roles` |
| `Elements_create_user` | API | `POST /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/users` |
| `Elements_delete_user` | API | `DELETE /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/users/{user_id}` |
| `Elements_list_audit_logs` | API | `GET /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/audit_logs` |
| `Elements_list_roles` | API | `GET /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/roles` |
| `Elements_list_users` | API | `GET /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/users` |
| `Elements_unassign_role_from_user` | API | `DELETE /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/users/{user_id}/roles` |
| `Get_elements_config_runtime` | API | `GET /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/runtime` |
| `List_elements_user_invites` | API | `GET /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/user-invites` |
| `Set_config_active` | API | `POST /v2/elements/{proj_id}/{env_id}/config/{elements_config_id}/data/active` |

### Integration

Routes that an API gateway or a database integration calls directly (Kong, nginx, Trino), not an
application.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Is_allowed_kong_kong_post` | PDP | `POST /kong` |
| `Is_allowed_nginx_nginx_allowed_post` | PDP | `POST /nginx_allowed` |

### Operator

Routes for whoever runs a PDP: its configuration and keys, callbacks, reloads, connectivity and
health checks; an application does not call them.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Disable_debug_audit_logs` | API | `PUT /v2/pdps/{proj_id}/{env_id}/configs/{pdp_id}/debug-audit-logs/disable` |
| `Enable_debug_audit_logs` | API | `PUT /v2/pdps/{proj_id}/{env_id}/configs/{pdp_id}/debug-audit-logs/enable` |
| `Get_callback_by_key_callbacks__key__delete` | PDP | `DELETE /callbacks/{key}` |
| `Get_callback_by_key_callbacks__key__get` | PDP | `GET /callbacks/{key}` |
| `Get_pdp_config_values` | API | `GET /v2/pdps/{proj_id}/{env_id}/configs/{pdp_id}/values` |
| `Health_opa_healthcheck_healthchecks_opa_healthy_get` | PDP | `GET /healthchecks/opa/healthy` |
| `List_callbacks_callbacks_get` | PDP | `GET /callbacks` |
| `Migrate_shards` | API | `POST /v2/pdps/{proj_id}/{env_id}/configs/migrate-shards` |
| `Ready_opa_healthcheck_healthchecks_opa_ready_get` | PDP | `GET /healthchecks/opa/ready` |
| `Register_callback_callbacks_post` | PDP | `POST /callbacks` |
| `Rotate_pdp_api_key` | API | `POST /v2/pdps/{proj_id}/{env_id}/configs/{pdp_id}/rotate-api-key` |
| `System_opa_healthcheck_healthchecks_opa_system_get` | PDP | `GET /healthchecks/opa/system` |
| `Trigger_policy_data_update_data_updater_trigger_post` | PDP | `POST /data-updater/trigger` |
| `Trigger_policy_update_policy_updater_trigger_post` | PDP | `POST /policy-updater/trigger` |

### PDP data

Internal routes that serve the data of an environment to its PDPs, which read it through OPAL; an
application does not call them.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Get_all_data` | API | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}` |
| `Get_all_relationships_data` | API | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}/relationships` |
| `Get_all_resource_instances_data` | API | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}/resource_instances` |
| `Get_all_role_assignments_data` | API | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}/role_assignments` |
| `Get_all_users_data` | API | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}/users` |

### Project setup

One-time setup of a project: policy Git repositories and the OPAL scope configuration, which the CLI
and Terraform cover.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Activate_policy_repo` | API | `PUT /v2/projects/{proj_id}/repos/{repo_id}/activate` |
| `Create_policy_repo` | API | `POST /v2/projects/{proj_id}/repos` |
| `Delete_policy_repo` | API | `DELETE /v2/projects/{proj_id}/repos/{repo_id}` |
| `Disable_active_policy_repo` | API | `PUT /v2/projects/{proj_id}/repos/disable` |
| `Get_active_policy_repo` | API | `GET /v2/projects/{proj_id}/repos/active` |
| `Get_policy_repo` | API | `GET /v2/projects/{proj_id}/repos/{repo_id}` |
| `Get_scope_config` | API | `GET /v2/projects/{proj_id}/{env_id}/opal_scope` |
| `List_policy_repos` | API | `GET /v2/projects/{proj_id}/repos` |
| `Reset_scope_config` | API | `DELETE /v2/projects/{proj_id}/{env_id}/opal_scope` |
| `Set_scope_config` | API | `PUT /v2/projects/{proj_id}/{env_id}/opal_scope` |

### Testing tool

A testing tool that only selected organizations can use.

| 1.x call | Server | REST call |
| --- | --- | --- |
| `Run_audit_log_replay` | API | `POST /v2/audit-log-replay` |

## Calls that the API spec no longer has

| 1.x call | REST call in 1.x |
| --- | --- |
| `Get_all_data_optimized` | `GET /v2/internal/opal_data/{org_id}/{proj_id}/{env_id}/optimized` |

## Models with another name

The models of `PermitSDK.OpenAPI.Models` are in `PermitSDK.Api`. Most keep their name, but without
`_` and with `Api` and `Pdp` in place of `API` and `PDP`, so `APIKeyRead` is `ApiKeyRead`. The table
has the others. Some models have no class in 2.0:

- `PaginatedResult_RoleRead_` is `Page<RoleRead>`.
- In place of a model that only holds a list, such as `UserCreateBulkOperation` or `RoleList`, a
  method takes or returns the list.
- A property with a class of its own, such as `Resource_id` or `Project_object`, has a plain type.
- The models of calls without a method, such as `OrganizationRead`, are gone.

| 1.x model | 2.0 model |
| --- | --- |
| `AccessRequestApproved`, `AccessRequestCanceled`, `AccessRequestDenied` | `AccessRequestRead` |
| `AccessRequestRead` in a list | `AccessRequestListItem` |
| `ActionObj` | `AuditLogAction` |
| `APIKeyScopeRead` | `PermitSDK.Scope` |
| `AuditLogModel` | `AuditLogRead` |
| `AuditLogObjectsModel` | `AuditLogObjects` |
| `BulkRoleUnAssignmentReport` | `BulkRoleUnassignmentReport` |
| `ConditionSet` | `PolicyGuardConditionSet` |
| `DetailedAuditLogModel` | `AuditLogDetailedRead` |
| `ElementsUserInviteApprove` | `UserInviteApprove` |
| `ElementsUserInviteCreate` | `UserInviteCreate` |
| `ElementsUserInviteRead` | `UserInviteRead` |
| `ElementsUserInviteUpdate` | `UserInviteUpdate` |
| `EnvironmentReadWithEmailConfig` | `EnvironmentRead` |
| `EnvironmentStats` | `EnvironmentWithStatistics` |
| `ErrorCode` | `ApiErrorCode` |
| `GroupRead` | `GroupWithMembers` |
| `GroupReadSchema` | `GroupRead` |
| `GroupRoleReadSchema` | `GroupRoleRead` |
| `GroupRoleResourceReadOnly` | `GroupRoleResource` |
| `GroupUserReadSchema` | `GroupUserRead` |
| `JwksObj` | `Jwks` |
| `MappingRuleUrl_type`, `MappingRuleUpdateUrl_type` | `MappingRuleUrlType` |
| `MemberAccessObj` | `ApiKeyObjectType` |
| `Methods` | `MappingRuleHttpMethod` |
| `OperationApprovalApproved`, `OperationApprovalCanceled`, `OperationApprovalDenied` | `OperationApprovalRead` |
| `OperationApprovalList` | `OperationApprovalListItem` |
| `Permit_backend__schemas__schema_derived_role_rule__DerivationSettings` | `RoleDerivationSettings` |
| `RelationshipTupleBlockRead` | `RelationshipTupleSummary` |
| `ResourceAttributes` | `AuditLogResourceAttribute` |
| `ResourceInstanceBlockRead` | `ResourceInstanceSummary` |
| `ResourceTypeObj` | `AuditLogResource` |
| `Secret`, `Secret2`, `Secret3` | `ProxyConfigSecret` |
| `StrippedRelationBlockRead` | `RelationSummary` |
| `TaskStatus` | `TaskResultStatus` |
| `TenantBlockRead` | `TenantSummary` |
| `TenantObj` | `AuditLogTenant` |
| `UserObj` | `AuditLogUser` |

The models of `PermitSDK.PDP.OpenAPI` are in `PermitSDK`. Most queries, such as `Query` and
`UserTenantsQuery`, are now the arguments of a method. In place of an `AuthorizationResult`, a
method returns the decision.

| 1.x model | 2.0 model |
| --- | --- |
| `_ResourceDetails` | `ResourceDetails` |
| `_TenantDetails` | `TenantDetails` |
| `_UserPermissionsResult` | `ObjectPermissions` |
| `AuthorizationQuery` of a bulk check | `CheckRequest` |
| `AuthorizedUsersResult` | `AuthorizedUsers` |
| `RoleAssignment` | `LocalRoleAssignment` |
