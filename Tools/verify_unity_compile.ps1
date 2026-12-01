# Verify Unity code (Core/Game/Framework/Presentation + Main.cs) compiles without launching Unity.
# Usage: pwsh Tools/verify_unity_compile.ps1 [-UnityVersion "6000.0.82f1"]
param(
    [string]$UnityVersion = "6000.0.82f1"
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path $PSScriptRoot -Parent
$unityManaged = "D:\Program Files\Unity\Hub\Editor\$UnityVersion\Editor\Data\Managed\UnityEngine"
$scriptAsm = Join-Path $projectRoot 'Library\ScriptAssemblies'
$tmp = Join-Path $projectRoot 'Temp\compile_check'
New-Item -ItemType Directory -Force -Path $tmp | Out-Null

if (-not (Test-Path $unityManaged)) {
    Write-Host "Unity engine DLLs not found: $unityManaged" -ForegroundColor Red
    Write-Host "Specify with -UnityVersion, or edit the path in this script." -ForegroundColor Yellow
    exit 1
}

$refs = @()
Get-ChildItem $unityManaged -Filter '*.dll' | ForEach-Object {
    $refs += "<Reference Include='$($_.BaseName)'><HintPath>$($_.FullName)</HintPath></Reference>"
}
foreach ($name in @('UnityEngine.UI', 'Unity.InputSystem', 'Unity.AI.Navigation', 'Unity.TextMeshPro', 'Unity.Addressables', 'Unity.ResourceManager')) {
    $p = Join-Path $scriptAsm "$name.dll"
    if (Test-Path $p) {
        $refs += "<Reference Include='$name'><HintPath>$p</HintPath></Reference>"
    }
}

$src = $projectRoot.Replace('\', '/')
$csproj = @"
<Project Sdk='Microsoft.NET.Sdk'>
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <LangVersion>9.0</LangVersion>
    <OutputType>Library</OutputType>
    <NoWarn>CS0649;CS0067;CS0414</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include='$src/Packages/com.leopotam.ecslite/src/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/Core/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/Game/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/Framework/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/Presentation/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/HotUpdate/**/*.cs' />
    <Compile Include='$src/Assets/Scripts/Main.cs' />
  </ItemGroup>
  <ItemGroup>
    $($refs -join "`n    ")
  </ItemGroup>
</Project>
"@
Set-Content -Path (Join-Path $tmp 'Compile.csproj') -Value $csproj -Encoding UTF8

Write-Host "=== Compiling Unity code (Core/Game/Framework/Presentation + Main) ===" -ForegroundColor Cyan
dotnet build (Join-Path $tmp 'Compile.csproj') -v quiet
