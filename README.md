# Icod C#/.NET repository template

This repository is the canonical starting point for new Icod C#/.NET repositories. It combines a complete repository skeleton, local build tooling, package/release tooling, GitHub Actions workflows, workflow-template metadata, and a reusable default-branch ruleset recipe.

The expected use case is C# development on .NET 10. The template supports one or many `.csproj` projects, class libraries, executable tools, multi-package solutions, and independently versioned NuGet packages.

## Validation ladder

| Lifecycle | Configuration | Purpose |
| --- | --- | --- |
| local `build.cmd` / `build.sh` | `Debug` | clean, restore, build, test, pack, exact package validation |
| pull request | `Staging` | Windows/Linux/macOS pre-merge validation |
| default branch | `Release` | authoritative six-platform Windows/Linux/macOS x64/ARM64 validation |
| `v*` tag whose commit is in the default branch | `Release` | build and publish immutable release artifacts |

## Template contract

The repository deliberately does **not** derive solution/project/package paths from the GitHub repository name.

Instead:

- exactly one `.sln` or `.slnx` file is discovered in the repository root;
- C# projects are discovered from that solution;
- package identity/version/readme metadata comes from MSBuild or the generated `.nupkg`;
- executable projects are discovered from MSBuild `OutputType`; and
- GitHub repository metadata is used only for GitHub-owned facts such as repository/owner/default-branch names and release display names.

A tagged release publishes only NuGet packages whose actual nuspec version equals the `v<semver>` tag version. Independently versioned packages may therefore coexist in one solution without being released accidentally.

If the solution contains `Exe` or `WinExe` projects, tagged releases also create framework-dependent single-file ZIP archives for Windows, Linux, and macOS on x64 and ARM64. Library-only repositories skip the archive matrix automatically.

## Repository contents

```text
.github/
  scripts/
    verify-package-artifact.cmd
    verify-package-artifact.ps1
    verify-package-artifact.sh
  workflows/
    distribution-validation.yaml
    main.yaml
    pull-request.yaml
    release.yaml
packaging/
  BuildReleaseArchive.ps1
  Get-RepositoryMetadata.ps1
  Invoke-Build.ps1
  README.md
  RepositoryTools.psm1
  SelectReleasePackages.ps1
  VerifyDistribution.ps1
  VerifyPackageArtifact.ps1
workflow-templates/
  distribution-validation.yml
  distribution-validation.properties.json
  main.yml
  main.properties.json
  pull-request.yml
  pull-request.properties.json
  release.yml
  release.properties.json
build.cmd
build.sh
main.json
TEMPLATE-SETUP.md
```

## Local build workflow

Windows:

```text
build.cmd
```

Unix-like hosts:

```text
./build.sh
```

Both wrappers delegate to `packaging/Invoke-Build.ps1`, so local Windows and Unix behavior cannot drift. The default sequence is:

```text
clean → restore → build → test → pack → validate
```

and always uses `Debug`.

Individual stages may also be requested, for example:

```text
build.cmd test
./build.sh pack
```

## GitHub Actions workflow

The copied repository receives four workflows:

- `pull-request.yaml`: `Staging` validation on Windows, Linux, and macOS; the Linux job also packs and validates NuGet artifacts. An optional repository compatibility hook runs in separate x64 jobs alongside validation.
- `main.yaml`: authoritative `Release` distribution verification on Windows/Linux/macOS x64 and ARM64.
- `distribution-validation.yaml`: manually run the same six-platform verifier in `Debug`, `Staging`, or `Release`.
- `release.yaml`: validate a `v<semver>` tag, build release packages and optional executable archives in parallel, publish NuGet.org and GitHub Packages in parallel, then create the GitHub Release after all applicable gates succeed.

The optional `.github/scripts/validate-pr-compatibility.ps1` hook is for additional source-pinned consumer or integration checks. Its jobs run independently of the normal PR matrix. See `packaging/README.md` for the hook contract, build/release graph, and customization points.

## Workflow templates

`workflow-templates/` follows GitHub's documented workflow-template format: each `.yml` workflow has a same-basename `.properties.json` metadata file. The default-branch workflow template uses GitHub's `$default-branch` placeholder.

GitHub's native shared-workflow-template discovery is documented for organization-owned `.github` repositories. This personal-account repository still keeps the exact portable format so the catalog is canonical and can be moved to an organization unchanged if desired.

## Creating a repository from this template

GitHub template repositories copy the default branch's directory structure and files into a new repository with a fresh history. After this repository is marked as a template, use **Use this template → Create a new repository**, then follow `TEMPLATE-SETUP.md`.

Do **not** select **Include all branches** for ordinary project creation; the default branch contains the complete intended repository skeleton.

## Required release configuration

Tagged NuGet publication uses NuGet Trusted Publishing. Each publishing repository needs:

- a GitHub environment named `Release`;
- an Actions secret named `NUGET_USER` containing the authorized NuGet.org profile name; and
- a NuGet.org Trusted Publishing policy naming the repository, `release.yaml`, and the `Release` environment.

GitHub Packages and GitHub Release creation use the workflow-provided `GITHUB_TOKEN` with job-scoped permissions.

## Default-branch protection

`main.json` is a repository-neutral GitHub ruleset recipe targeting `~DEFAULT_BRANCH`. It blocks branch deletion and force pushes and requires changes to flow through pull requests. GitHub can import rulesets from JSON through **Settings → Rules → Rulesets → New ruleset → Import a ruleset**.

## One required repository setting

The repository contents can be maintained through normal Git operations, but GitHub's **Template repository** setting is repository metadata rather than a file. After this overhaul is merged, enable it once under:

**Settings → General → Template repository**

After that, `uniblab/.github` can serve as the single source template for new C#/.NET development repositories.


Test execution uses packaging/Invoke-Tests.ps1 to run target frameworks concurrently. Optional single-project TRX contracts can verify frozen subsets from the full run without repeating discovery; see packaging/README.md.
