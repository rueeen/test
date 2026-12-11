# Install unity-mcp-cli and the plugin

## Prerequisites

Node.js 22.14 or later and npm are required.
Check existing installations first:

```powershell
node --version
npm.cmd --version
```

If needed, install a supported Node.js LTS release from https://nodejs.org/ and reopen the terminal.
Use the Windows installer and reopen PowerShell. The examples use .cmd launchers to avoid npm PowerShell execution-policy restrictions.

## Install and verify

```powershell
npm.cmd install -g unity-mcp-cli
unity-mcp-cli.cmd --version
```

Alternatively, use npm's temporary runner without a global installation:

```powershell
npx.cmd unity-mcp-cli --version
```

Replace the leading `unity-mcp-cli.cmd` with `npx.cmd unity-mcp-cli` in subsequent examples when using this option.

## Add the plugin to a project

A project with `Packages/manifest.json` without `com.ivanmurzak.unity.mcp` needs the plugin once (run in the project folder):

```powershell
unity-mcp-cli.cmd install-plugin
```

The next editor command imports it. To connect an MCP client as well: `unity-mcp-cli.cmd setup-mcp claude-code`.

## Troubleshooting

- `node` or `npm.cmd` not found: finish installing Node.js, check PATH, and reopen the terminal.
- `unity-mcp-cli.cmd` not found: reopen the terminal, check the npm global executable directory in PATH, or use `npx.cmd unity-mcp-cli`.
- Global npm installation denied: use a user-owned Node.js installation or the npx alternative.
- Exit 7 (editor unreachable): check that the plugin is installed (above), then read the message for the cause.
