# AI Log

## 2026-11-16: Scope interview and first drafts

**What I did**
- Read AGENTS.md, ran an 8-question scope interview, and drafted `design-doc.md` and `scope.md`.
- Sized the Must list at about 28.5 hrs against the 32 hr budget (4 weeks x 8 hrs).

**What had to be corrected**
- I had put dodge in Should. You meant dodge as a Must, with only block and parry deferred. Moved it to Must (M5) and rebalanced week 2.
- Light/heavy mapping confirmed: light = horizontal sweep, heavy = vertical strike.

**Unsure about**
- The Must list leaves only about 3.5 hrs of buffer, which may be too tight for combat feel tuning.
- Camera angle, combo-cancel rules and the exact enemy numbers are still open.
- Asset and model choices are deferred; the tool comparison is part of the process and will be logged here.

## 2026-11-16: Merge Unity ignore/attribute files to repo root

**What I did**
- Folded `game/.gitignore` (newer upstream Unity template) into the root `.gitignore`, prefixing every `/`-anchored rule with `/game/` so it maps onto the Unity project folder. Unanchored rules (`*.csproj`, `*.log`, `.vs/`, ...) were left as-is since they already match at any depth.
- Folded `game/.gitattributes` into the root `.gitattributes`, keeping `* text=auto` first and remapping the only two path rules (`Assets/Plugins/**`, `Packages/packages-lock.json` -> `game/...`). The `[attr]` macros now live in a top-level file, which is where git requires them.
- Deleted `game/.gitignore` and `game/.gitattributes` after the merge (both untracked, so no history lost).
- Verified with `git check-ignore -v` and `git check-attr --all` that Library/Temp/Logs/UserSettings/Build/ServerData, `.csproj`/`.sln`, JetBrains plugin, StreamingAssets/aa, Addressables, InitTestScene and SceneDependencyCache are ignored under `game/`, while `game/Assets/Scripts/Foo.cs`, `docs/*` and root files stay tracked; attributes resolve to `unity-yaml`/`eol=lf`, `diff=csharp`, and `lfs`.

**What had to be corrected**
- Nothing yet.

**Unsure about**
- The previous root `.gitignore` was the older Unity template applied at repo root, so its paths never matched `/game`. Anything already committed under those paths without `-f` would need `git rm --cached` once it lands; nothing in `game/` is tracked yet.
- `git lfs install` has not been run in this repo (no `.git/hooks/pre-push`), so LFS-tracked binaries will be filtered into pointers but their objects are not guaranteed to upload on push until the hooks are installed.
