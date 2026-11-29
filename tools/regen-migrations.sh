#!/usr/bin/env bash
# Rebuilds the template's two migrations from scratch: "Initial" (users, always) and "Reservations" (sample only),
# then marks the sample's parts of the model snapshot with #if (sample) so `--sample false` gets a clean snapshot.
set -euo pipefail
cd "$(dirname "$0")/../template"
M=src/StoaApp.Infrastructure/Persistence/Migrations
rm -f "$M"/*.cs
EF="dotnet ef migrations add -p src/StoaApp.Infrastructure -s src/StoaApp.Infrastructure -o Persistence/Migrations"
dotnet tool restore >/dev/null
StoaSample=false $EF Initial >/dev/null
$EF Reservations >/dev/null
python3 - "$M/AppDbContextModelSnapshot.cs" <<'PY'
import re, sys
p = sys.argv[1]; s = open(p).read()
# Wrap every modelBuilder.Entity block that belongs to the sample's SlotAggregate.
# The block ends at the first "});" indented like the block's own first brace (inner blocks are indented deeper).
pattern = re.compile(r'(\n([ \t]*)modelBuilder\.Entity\("[^"]*\.SlotAggregate\.[^"]*", b =>\n([ \t]*)\{\n.*?\n\3\}\);\n)', re.S)
s = pattern.sub(lambda m: '\n#if (sample)' + m.group(1) + '#endif\n', s)
open(p, 'w').write(s)
PY
grep -c '#if (sample)' "$M/AppDbContextModelSnapshot.cs"
