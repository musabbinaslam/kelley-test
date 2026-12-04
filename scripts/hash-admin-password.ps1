# Generate an ASP.NET Identity PasswordHasher hash for Admin:PasswordHash.
param(
    [Parameter(Mandatory = $true)]
    [string]$Password
)

$ErrorActionPreference = "Stop"
$Tmp = Join-Path ([System.IO.Path]::GetTempPath()) ("livewire-hash-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $Tmp | Out-Null

@"
using Microsoft.AspNetCore.Identity;
var hasher = new PasswordHasher<string>();
Console.WriteLine(hasher.HashPassword("admin", args[0]));
"@ | Set-Content -Path (Join-Path $Tmp "Program.cs")

@"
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
"@ | Set-Content -Path (Join-Path $Tmp "Hash.csproj")

try {
    dotnet run --project (Join-Path $Tmp "Hash.csproj") -v q -- $Password
}
finally {
    Remove-Item -Recurse -Force $Tmp
}
