# Security

## Report a problem

Please don't open a public issue. Use GitHub's **[private report form](https://github.com/everylunchroo/glint/security/advisories/new)**, which only the maintainer can read.

Say what you found, how to reproduce it, and which version you have (right-click `Glint.exe` › **Properties › Details**).

Only the [latest release](https://github.com/everylunchroo/glint/releases/latest) gets fixes.

## What Glint can access

| Access | Why | Limit |
|---|---|---|
| Keyboard | To notice <kbd>PrtSc</kbd>, and <kbd>Delete</kbd> if you turn that on | Other keys are passed on and never stored |
| Screen | To take the capture you asked for | Only when you start one |
| Clipboard | To put the capture or its text there | Never read |
| Files | Captures in `Pictures\Glint`, settings and error log in `%LOCALAPPDATA%\Glint` | Nothing else, unless you choose a place with **Save as** |
| Network | Not used | There is no networking code |

Glint runs with normal user rights and never asks for administrator access.

## Check a download

Releases are built by [GitHub Actions](.github/workflows/release.yml) from the tagged code. To confirm that yours was:

```powershell
gh attestation verify .\Glint.exe --repo everylunchroo/glint
```

Each release also lists its checksum in `SHA256SUMS.txt`.
