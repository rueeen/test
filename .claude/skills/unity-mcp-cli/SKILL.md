---
name: unity-mcp-cli
description: "How to use unity-mcp-cli on this Unity project: read before the first editor command (scenes, GameObjects, components, assets). Editing scripts alone needs only `unity-mcp-cli compile` (file:line errors)."
metadata:
  generated-by: unity-mcp
  ai-game-dev: include
---

# unity-mcp-cli

Run it in the project folder. The first editor command starts a headless editor and keeps it warm: no `--help`,
`status` or `open` needed. Scripts (.cs) are plain files: edit them, then run `compile`.
Plugin missing (`Packages/manifest.json` without `com.ivanmurzak.unity.mcp`)? Run `unity-mcp-cli install-plugin` first.

## Scenes, GameObjects, assets: `unity-mcp-cli rql '<query>'`

A query ending in `set` / `call` changes the editor; others only read. Strings inside take double quotes.
Several queries in one call: separate them with `;` (a change: each ends in `set` / `call`).

```
rql 'editor | call OpenScene("Assets/Scenes/Forest.unity")'  # open a scene (writes no file): objects lists the OPEN scenes only
rql 'editor | call NewScene("Assets/Scenes/Cave.unity")'  # a new scene (camera + light), saved at that path, now open
rql 'editor | call CreateGameObject({name: "Ball", primitive: "Sphere", position: [1, 0.5, 0]})'  # create (meters, Y up)
rql 'objects | where name starts-with "Tree" | select name transform.position transform.localScale'  # read
rql 'objects | where name contains "Enemy" | count'  # count
rql 'objects | where name starts-with "Rock" | set transform.localScale = transform.localScale * 1.5'  # change (vectors compute per axis)
rql 'objects | get components | where $ is Light | set intensity = 2'  # components
rql 'objects | where name == "Old" | call Destroy()'  # delete
rql 'unity.assets("t:Material", "Assets/Materials") | select name shader.name'  # assets of a type under a folder
```

- `objects` lists only the open scenes (OpenScene first). A `set` / `call` is saved to disk at once.
- The output of `set` / `call` lists each change (old, new) and the files written: that is the check, no re-read needed.
- A wrong source or member fails with the valid names.

## Other commands

`exec '<C# code>'` · `tools [name]` · `compile` · `test` · `close` · most commands take `--format json`

Exit codes: 2 fix the command line (NOT_FOUND: no such tool, see `tools`); 6 failed, the message says why (NOT_AUTHENTICATED: run `login`); 7 editor unreachable; 8 tests failed; 14 timeout; 17 busy, retry; 18 a dialog blocks the editor: `dialog`, then `dialog --press "<button>"`.

Only when needed: [references/rql.md](references/rql.md) (operators, sources, members),
[references/install.md](references/install.md) (install the CLI or plugin), the `ai-game-dev-app` skill (images, 3D, audio).
