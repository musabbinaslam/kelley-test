#!/usr/bin/env bash
# Publish LiveWire.Web into dist/ for Mac/Linux (Phases 0–4 artifacts).
# Windows: also run scripts/build-installer.ps1 for the MSI.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"

if ! command -v dotnet >/dev/null 2>&1; then
  if [[ -x "$HOME/.dotnet/dotnet" ]]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$HOME/.dotnet:$PATH"
  else
    echo "dotnet not found." >&2
    exit 1
  fi
fi

DIST="$ROOT/dist"
WEB_OUT="$DIST/LiveWire.Web"
rm -rf "$WEB_OUT"
mkdir -p "$DIST"

echo "dotnet test..."
dotnet test LiveWire.sln --nologo -v q

echo "Publishing LiveWire.Web → $WEB_OUT"
dotnet publish server/LiveWire.Web/LiveWire.Web.csproj \
  -c Release \
  -o "$WEB_OUT" \
  --nologo

cp -f docs/schema.sql "$DIST/schema.sql"
cp -f docs/DEMO-CHECKLIST.md "$DIST/DEMO-CHECKLIST.md"
cp -f installer/LiveWire.Installer/payload/common/INSTALL.txt "$DIST/INSTALL.txt"

cat > "$DIST/README.txt" <<'EOF'
LiveWire dist/
==============

LiveWire.Web/     Published ASP.NET Core app (Release).
                  Configure with environment / user-secrets before run:
                    LiveWire__ApiKey
                    Admin__Username
                    Admin__PasswordHash
                  Then: dotnet LiveWire.Web.dll
                  Default URL in Development launch profile: http://localhost:5241

schema.sql        SQLite schema (matches EF migration).
DEMO-CHECKLIST.md Recording checklist.
INSTALL.txt       Indicator MSI install notes (also inside the MSI).

Windows only — MSI:
  Run scripts\build-installer.ps1 after building platform binaries.
  Output: dist\LiveWireEmaCross.msi
EOF

echo "dist ready: $DIST"
ls -la "$DIST"
