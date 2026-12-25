#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT

curl --fail --silent --show-error --location --retry 3 \
  https://raw.githubusercontent.com/PCRE2Project/pcre2/7978954dbd2efc6f2196869290553cf1871b4ce6/maint/Unicode.tables/DerivedGeneralCategory.txt \
  --output "$scratch/DerivedGeneralCategory.txt"
dotnet run --project tools/GeneratePcreUnicodeCategories -c Staging -- --verify \
  "$scratch/DerivedGeneralCategory.txt" src/Pcre/PcreUnicodeCategories.Data.cs
curl --fail --silent --show-error --location --retry 3 \
  https://raw.githubusercontent.com/PCRE2Project/pcre2/7978954dbd2efc6f2196869290553cf1871b4ce6/maint/Unicode.tables/CaseFolding.txt \
  --output "$scratch/CaseFolding.txt"
dotnet run --project tools/GeneratePcreUnicodeCaseFold -c Staging -- --verify \
  "$scratch/CaseFolding.txt" src/Pcre/PcreUtf8CaseFold.Data.cs
for unicode_script_source in Scripts.txt ScriptExtensions.txt PropertyValueAliases.txt; do
  curl --fail --silent --show-error --location --retry 3 \
    "https://raw.githubusercontent.com/PCRE2Project/pcre2/7978954dbd2efc6f2196869290553cf1871b4ce6/maint/Unicode.tables/$unicode_script_source" \
    --output "$scratch/$unicode_script_source"
done
dotnet run --project tools/GeneratePcreUnicodeScripts -c Staging -- --verify \
  "$scratch/Scripts.txt" "$scratch/ScriptExtensions.txt" "$scratch/PropertyValueAliases.txt" \
  src/Pcre/PcreUnicodeScripts.Data.cs
for unicode_property_source in PropList.txt DerivedCoreProperties.txt emoji-data.txt BidiMirroring.txt DerivedBidiClass.txt PropertyAliases.txt; do
  curl --fail --silent --show-error --location --retry 3 \
    "https://raw.githubusercontent.com/PCRE2Project/pcre2/7978954dbd2efc6f2196869290553cf1871b4ce6/maint/Unicode.tables/$unicode_property_source" \
    --output "$scratch/$unicode_property_source"
done
dotnet run --project tools/GeneratePcreUnicodeProperties -c Staging -- --verify \
  "$scratch/PropList.txt" "$scratch/DerivedCoreProperties.txt" "$scratch/emoji-data.txt" \
  "$scratch/BidiMirroring.txt" "$scratch/DerivedBidiClass.txt" "$scratch/PropertyAliases.txt" \
  "$scratch/PropertyValueAliases.txt" src/Pcre/PcreUnicodeProperties.Data.cs
curl --fail --silent --show-error --location --retry 3 \
  https://raw.githubusercontent.com/PCRE2Project/pcre2/7978954dbd2efc6f2196869290553cf1871b4ce6/maint/Unicode.tables/GraphemeBreakProperty.txt \
  --output "$scratch/GraphemeBreakProperty.txt"
dotnet run --project tools/GeneratePcreUnicodeGraphemes -c Staging -- --verify \
  "$scratch/GraphemeBreakProperty.txt" "$scratch/emoji-data.txt" src/Pcre/PcreUnicodeGraphemes.Data.cs
