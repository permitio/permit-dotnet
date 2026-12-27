# Replace the HTML that DocFX leaves in its Markdown pages.
/^#### Inherited Members$/{
  N
  :members
  N
  /\n$/!b members
  d
}
s|<a id="[^"]*"></a> ||
# In headings and links, DocFX escapes characters that need no escape.
/^ ?[[#`]/s|\\(.)|\1|g
s|<pre><code class="lang-csharp">|```csharp\
|
s|</code></pre>|\
```|
s|</?p>|\
|g
s|</?code>|`|g
# A reference has the text that the comment gives it, or else the name without the namespace, the
# number of type parameters and the parameters.
:text
s|(<xref href="[^"?]*\?text=[^"]*)\+|\1 |
t text
s|<xref href="[^"?]*\?text=([^"]*)"[^>]*></xref>|\1|g
s|<xref href="(PermitSDK\.(Api\.)?)?([^"(%]*)(%60+[0-9]+)?([^"(%]*)[^"]*"[^>]*></xref>|`\3\5`|g
s|&lt;|<|g
s|&gt;|>|g
s|&quot;|"|g
s|&amp;|\&|g
