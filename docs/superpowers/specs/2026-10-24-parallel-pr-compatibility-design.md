# Parallel PR compatibility hook design

## Intent

Generalize the CI duration improvement from Icod.Expressions for future .NET repositories created from `uniblab/.github`. Long source-pinned consumer checks should overlap ordinary Staging validation without copying a product's commands or safe-path assumptions into the shared template.

## Approaches

- **Hard-code Expressions probes:** immediate reuse there, but the template would reference nonexistent paths in other products. Rejected.
- **Make all repositories classify paths:** can skip important consumer coverage because safe exclusions differ by product. Rejected.
- **Optional repository-owned hook:** the template supplies concurrent jobs and a stable invocation; the product owns the probe and its inputs. Chosen because absence preserves the existing validation graph.

## Contract

If `.github/scripts/validate-pr-compatibility.ps1` exists and the repository has a root solution, the PR workflow invokes it with `-Configuration Staging` on independent Windows x64, Linux x64, and macOS x64 jobs. The jobs depend on metadata detection only and overlap the ordinary PR validation matrix. The hook prepares its own inputs and reports native command failures. No hook means the optional matrix is skipped. Main and release workflows are unchanged.

Both the copied `.github/workflows/pull-request.yaml` and catalog `workflow-templates/pull-request.yml` must have the same behavior. Document the hook and its separate workspace contract in the README, setup checklist, and packaging guidance. A repo-specific classifier can be added in that repository after its safety is proven.
