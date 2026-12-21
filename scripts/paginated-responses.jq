# The SDK exposes the paginated representation of endpoints with two response shapes.
select(.paths | type == "object" and length > 0) |
(.paths[][] | objects | .responses[]?.content[]?.schema | objects | select(.anyOf)) |= (
  [.anyOf[] | select(."$ref"? // "" | startswith("#/components/schemas/PaginatedResult_"))][0]
  as $page | if $page then del(.anyOf) + $page else . end
)
