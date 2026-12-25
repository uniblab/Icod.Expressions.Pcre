# PCRE smoke tests

This directory keeps the original sample paths because the xUnit project also
compiles the shared case files. The executable now references the standalone
library project directly. Its assembly name is `Icod.Expressions.Pcre.Smoke`.

Run the following from the repository root to execute the consumer and verify
all 49 result records.

```powershell
./samples/PackageSmoke/Verify-Smoke.ps1 -Configuration Staging
```

The record names retain their original spelling for compatibility with the
fixtures. These checks run without creating or restoring a candidate package.
