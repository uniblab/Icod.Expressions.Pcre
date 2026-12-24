# Template setup checklist

Use this checklist immediately after creating a repository from `uniblab/.github`.

## 1. Create the solution and projects

Keep exactly one `.sln` or `.slnx` file in the repository root. The CI/CD and packaging scripts discover it automatically; its filename does not need to match the GitHub repository name.

Add all projects that participate in build/test/package operations to that solution. Package metadata such as `PackageId`, `PackageVersion`, `TargetFramework`, `PackageReadmeFile`, and `AssemblyName` remains authoritative in MSBuild project files.

## 2. Establish package versioning

The release workflow accepts tags of the form `v<semver>`. It packs the solution and publishes only `.nupkg` files whose nuspec version exactly matches the tag version.

This permits independently versioned packages in the same solution. Packages not matching the release tag are validated during normal CI but are not published by that tagged release.

## 3. Review executable archive behavior

Projects with MSBuild `OutputType` equal to `Exe` or `WinExe` are included automatically in release ZIP archives. If the repository contains no executable projects, the archive matrix is skipped.

The default release RIDs are:

```text
win-x64
win-arm64
linux-x64
linux-arm64
osx-x64
osx-arm64
```

## 4. Configure NuGet Trusted Publishing

Create a GitHub environment named `Release`.

Create an Actions secret named `NUGET_USER` containing the NuGet.org profile name authorized to publish the release packages.

In NuGet.org, create a Trusted Publishing policy naming:

```text
Repository owner: uniblab
Repository:       <new repository name>
Workflow file:    release.yaml
Environment:      Release
```

## 5. Review repository documentation and licensing

Replace this template's root README with the product README when the repository is initialized. Keep, rename, or remove the supplied license reference files as appropriate for the product.

`workflow-templates/` is maintained here for GitHub workflow-template compatibility. It is harmless in repositories created from this template and may be removed from ordinary product repositories if desired.

## 6. Test locally

Windows:

```text
build.cmd
```

Unix-like hosts:

```text
./build.sh
```

The local default sequence is:

```text
clean → restore → build → test → pack → validate
```

and always uses the `Debug` configuration.

## 7. Confirm CI escalation

A pull request must run `Staging` validation. A push to `main` must run authoritative `Release` distribution validation. A release tag must point to a commit contained in the repository's default branch and publishes under `Release`.

## 8. Add independent PR compatibility checks when needed

For long-running source-pinned consumer or integration checks, create `.github/scripts/validate-pr-compatibility.ps1` in the product repository. The PR workflow detects this optional file and runs it in separate Windows, Linux, and macOS x64 jobs alongside ordinary Staging validation. The hook receives `-Configuration Staging` and must prepare its own build/package inputs in each job.

If the repository does not have such checks, leave the hook absent; the optional matrix is skipped. Do not copy another product's path exclusion rules without proving they are safe for this repository. See `packaging/README.md` for the full contract.
