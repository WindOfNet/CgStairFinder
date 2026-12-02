# Build src/CgStairFinder.sln with the MSBuild from Visual Studio / Build Tools (located via vswhere).
param(
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'

$vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) {
    Write-Host 'vswhere.exe not found. Install "Build Tools for Visual Studio" with the .NET desktop build tools workload.' -ForegroundColor Red
    exit 1
}

$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) {
    Write-Host 'MSBuild.exe not found. Install "Build Tools for Visual Studio" with the .NET desktop build tools workload.' -ForegroundColor Red
    exit 1
}

# /restore: 測試專案 (SDK 風格) 需要先還原 NuGet 套件
$msbuildArgs = @('/restore', "/p:Configuration=$Configuration", '/p:Platform=Any CPU', '/m', '/v:minimal', '/nologo')

# Newer Build Tools no longer ship the .NET Framework 4.6 targeting pack.
# If it is missing, use Microsoft's reference-assembly NuGet package instead (cached per user).
$tfm = 'v4.6'
$systemRefAsm = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) "Reference Assemblies\Microsoft\Framework\.NETFramework\$tfm\mscorlib.dll"
if (-not (Test-Path $systemRefAsm)) {
    $pkgId = 'Microsoft.NETFramework.ReferenceAssemblies.net46'
    $pkgVer = '1.0.3'
    $pkgDir = Join-Path $env:LOCALAPPDATA "CgStairFinder\refasm\$pkgId.$pkgVer"
    $root = Join-Path $pkgDir 'build'
    if (-not (Test-Path (Join-Path $root ".NETFramework\$tfm\mscorlib.dll"))) {
        Write-Host "Downloading $pkgId $pkgVer (.NET Framework $tfm reference assemblies)..."
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        $zip = Join-Path ([IO.Path]::GetTempPath()) "$pkgId.$pkgVer.zip"
        Invoke-WebRequest "https://www.nuget.org/api/v2/package/$pkgId/$pkgVer" -OutFile $zip -UseBasicParsing
        if (Test-Path $pkgDir) { Remove-Item $pkgDir -Recurse -Force }
        Expand-Archive $zip -DestinationPath $pkgDir
        Remove-Item $zip
    }
    $msbuildArgs += "/p:TargetFrameworkRootPath=$root\"
    $msbuildArgs += "/p:FrameworkPathOverride=$root\.NETFramework\$tfm"
}

$sln = Join-Path $PSScriptRoot '..\src\CgStairFinder.sln'
& $msbuild $sln @msbuildArgs
exit $LASTEXITCODE
