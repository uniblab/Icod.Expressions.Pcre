# Parallel PR Compatibility Hook Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add opt-in, parallel source-pinned PR compatibility validation to the shared .NET template.

**Architecture:** Metadata discovers the hook, then the optional x64 matrix and ordinary Staging matrix depend only on metadata. Each compatibility runner invokes a repository-owned self-contained script.

**Tech Stack:** GitHub Actions YAML, PowerShell, Markdown.

**Spec:** `docs/superpowers/specs/2026-10-24-parallel-pr-compatibility-design.md`

## Global Constraints

- Local Debug, PR Staging, main/tag Release.
- One root solution; no repository-name-derived paths.
- Both workflow copies share behavior.
- Product-specific exclusions remain in the product repository.

## Review Focus

- Hook absent: optional matrix must skip.
- Hook present: three x64 jobs must run and failures must fail the PR.
- No solution: normal and optional matrices must skip.
- Jobs have separate workspaces: hook must prepare its own inputs.
- Core Staging validation must not wait for optional compatibility jobs.

---

### Task 1: Shared PR workflow copies

**Files:**
- Modify: `.github/workflows/pull-request.yaml`
- Modify: `workflow-templates/pull-request.yml`

**Interfaces:**
- Consumes: `.github/scripts/validate-pr-compatibility.ps1 -Configuration Staging` when it exists.
- Produces: metadata output `has_compatibility_hook` and three independent compatibility matrix jobs.

- [ ] **Step 1:** Add metadata detection and optional matrix to both workflows.
- [ ] **Step 2:** Parse both YAML files and assert absent-hook skip condition, three distinct x64 runners, and no dependency on `validate`.
- [ ] **Step 3:** Compare the normalized job graphs.

### Task 2: Template guidance

**Files:**
- Modify: `README.md`
- Modify: `TEMPLATE-SETUP.md`
- Modify: `packaging/README.md`

**Interfaces:**
- Consumes: Task 1 hook path and parameter.
- Produces: documented opt-in and self-contained job contract.

- [ ] **Step 1:** Explain the optional hook and default absence in setup and overview.
- [ ] **Step 2:** Document separate workspace, native exit codes, safe concurrency, and repository-specific skip rules.
- [ ] **Step 3:** Check links, hook spelling, and complete diff before opening PR.
