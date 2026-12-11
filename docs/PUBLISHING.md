# Publishing Endbar

Repository: <https://github.com/junyong300/Endbar>  
Default branch: `main`

## Create and connect a public repository

This repository has already been created and connected to `origin`. For a different GitHub
account or a new project, authenticate with GitHub CLI and run this once from an existing local
Git repository:

```powershell
gh auth login
gh repo create OWNER/REPOSITORY --public --source . --remote origin --push
```

For Endbar, the repository name is `junyong300/Endbar`. Do not run the creation command again for
this checkout; its `origin` already points to that public repository.

## Push code changes

Clone the repository once on a new machine:

```powershell
git clone https://github.com/junyong300/Endbar.git
cd Endbar
```

Make and review your changes, then commit and push them to `main`:

```powershell
git status
git add -A
git diff --cached
git commit -m "Describe the change"
git push origin main
```

The push starts the **Build** GitHub Actions workflow. It builds Windows and macOS and produces
the two release packages as a workflow artifact. A normal code push does not publish an app update.

## Publish an app update

1. Choose the next version, for example `1.4.2`.
2. Set `<Version>` and `<InformationalVersion>` in `Endbar.Windows/Endbar.Windows.csproj` and
   `Endbar.Mac/Endbar.Mac.csproj` to that same version.
3. Add a `## 1.4.2 — YYYY-MM-DD` section at the top of `CHANGELOG.md` with user-facing `-` bullets.
   These bullets appear in the app's What's New panel.
4. Commit and push the version and changelog changes:

   ```powershell
   git add CHANGELOG.md Endbar.Windows/Endbar.Windows.csproj Endbar.Mac/Endbar.Mac.csproj
   git diff --cached
   git commit -m "Prepare Endbar 1.4.2"
   git push origin main
   ```

5. Publish a GitHub Release using the matching tag. With GitHub CLI:

   ```powershell
   gh release create v1.4.2 --repo junyong300/Endbar --title "Endbar 1.4.2" --notes "Release notes"
   ```

   Or use GitHub's **Releases → Draft a new release**, enter tag `v1.4.2`, and publish it. Make
   sure the version commit has reached `main` first. The `v` is part of the tag; the version in
   both project files and the changelog does not include it.

Publishing the release starts the workflow. It checks that the tag matches the project version,
packages one Windows x64 ZIP and one universal macOS ZIP, builds `latest.json` from `CHANGELOG.md`,
and attaches all three files to that release. Do not upload different archives manually. Do not
reuse a published version or tag; increment the version for each update.

## Verify the update is available

- Open the release page and confirm it has `Endbar-<version>-windows-x64.zip`,
  `Endbar-<version>-macos-universal.zip`, and `latest.json`.
- Check **Actions → Build** and confirm the run for the release tag succeeded.
- Confirm the stable updater manifest opens at:
  `https://github.com/junyong300/Endbar/releases/latest/download/latest.json`
- The manifest should show the new version, changelog bullets, absolute release asset URLs, and
  SHA-256 checksums. CI-built apps embed this stable URL, so future updates and What's New notes
  are read from GitHub Releases.

An older locally installed build may have no embedded update URL. Set the URL above once in
**Settings → Updates → Update source**, then check for updates. New release builds do this
automatically.

## Local package (optional)

For local packaging checks, run:

```powershell
powershell -ExecutionPolicy Bypass -File tools/package-release.ps1
```

This writes packages under ignored `dist/release/`. Without a GitHub release base URL, the local
manifest uses package-relative asset links and the binaries do not get the public update URL. Use
the published GitHub Release workflow for public updates.
