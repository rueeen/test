# RQL with unity-mcp-cli

`unity-mcp-cli rql '<query>'` runs one query, or several separated by `;` (at most 10). A query ending in `set` / `call` changes the editor, all or nothing
(`--dry-run` shows the change without making it; `--max-targets <n>` allows more targets). Any other query only
reads. A shell that strips the double quotes: put the query in a file and pass `-f <file>`.
Several statements in a change: each ends in `set` / `call` and is its own all-or-nothing change; the first that
fails stops the rest, and the earlier ones stay (and are saved). `--max-targets` counts per statement; `--dry-run`
checks each statement without the earlier ones' changes.

Stages: where, select a b, sort x [desc], first N, count, get <member>, set a = expr, call Method(args).
Operators: == != < <= > >= and or not, contains, starts-with, ends-with, x in [a, b], $ is Light.

## Sources and members

- `unity-mcp-cli rql --schema`: every source (objects, editor, unity.assets(...), ...) and type.
- `unity-mcp-cli rql --schema <Type>`: one type's members and methods (e.g. `GameObject`, `Light`, `Editor`).
- The whole language reference: `unity-mcp-cli tools rql-query`.

## Anything RQL cannot reach

`unity-mcp-cli exec '<C# code>'` runs C# in the editor; the last expression is the result. Longer code: write a .cs
file outside Assets/ and pass `exec -f <file>`.
