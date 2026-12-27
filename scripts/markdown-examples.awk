# Write each C# example of a Markdown file as a class of its own, with the errors at the lines of the
# Markdown file. An example is the body of an async method. "permit" is the client, "args" are the
# arguments of the application, and the "using" lines go to the top.
#
# Variables: fence is the line that opens an example, folder is for the new files, and page is the
# path of the Markdown file in an error.
$0 == fence {
  first = NR + 1
  usings = body = ""
  next
}
first && $0 == "```" {
  file = folder "/Line" first ".cs"
  printf "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n" >file
  printf "using System.Threading.Tasks;\nusing PermitSDK;\n%s\nnamespace Examples;\n", usings >file
  printf "\ninternal static class Line%d\n{\n", first >file
  printf "    internal static readonly Permit permit = null!;\n" >file
  printf "    internal static readonly string[] args = [];\n\n" >file
  printf "    internal static async Task Run()\n    {\n" >file
  printf "#line %d \"%s\"\n%s#line default\n    }\n}\n", first, page, body >file
  close(file)
  first = 0
}
first && /^using [A-Za-z.]+;$/ {
  usings = usings $0 "\n"
  body = body "\n"
  next
}
first {
  body = body $0 "\n"
}
