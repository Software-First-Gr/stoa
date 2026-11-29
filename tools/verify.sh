#!/usr/bin/env bash
# The release check: pack the template, install it into a throwaway template cache, generate a solution
# with and without the sample, and run every suite in both. Needs the .NET 11 SDK, Docker and Node 18+.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
WORK="${1:-$(mktemp -d)}"
HIVE="$WORK/hive"
rm -rf "$ROOT/artifacts" "$HIVE" "$WORK/Shop" "$WORK/Empty"
dotnet pack "$ROOT/SoftwareFirst.Stoa.Templates.csproj" -o "$ROOT/artifacts" -v q -nologo
dotnet new install "$ROOT"/artifacts/SoftwareFirst.Stoa.Templates.*.nupkg --debug:custom-hive "$HIVE" >/dev/null
cd "$WORK"
dotnet new stoa -n Shop --debug:custom-hive "$HIVE" >/dev/null
dotnet new stoa -n Empty --sample false --debug:custom-hive "$HIVE" >/dev/null
for app in Shop Empty; do
  echo "== $app"
  if grep -rn --include='*.cs' --include='*.props' --include='*.csproj' -E '#if|templateSourceOnly|StoaApp' "$WORK/$app"; then
    echo "Template leftovers in $app"; exit 1
  fi
  (cd "$WORK/$app" && npx --yes no-qa-team run complete)
done
echo "Verified in $WORK"
