#!/usr/bin/env bash
# Generate an ASP.NET Identity PasswordHasher hash for Admin:PasswordHash.
set -euo pipefail

if [[ $# -lt 1 ]]; then
  echo "Usage: $0 <password>" >&2
  exit 1
fi

PASSWORD="$1"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"

TMP="$(mktemp -d)"
cleanup() { rm -rf "$TMP"; }
trap cleanup EXIT

cat > "$TMP/Program.cs" <<'EOF'
using Microsoft.AspNetCore.Identity;
var hasher = new PasswordHasher<string>();
Console.WriteLine(hasher.HashPassword("admin", args[0]));
EOF

cat > "$TMP/Hash.csproj" <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
EOF

dotnet run --project "$TMP/Hash.csproj" -v q -- "$PASSWORD"
