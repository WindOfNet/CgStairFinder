# 建置並執行測試 (MSTest, .NET Framework 4.8).
#   -CgDir     魔力寶貝安裝目錄, 用於實際地圖檔的整合測試; 不指定時沿用環境變數 CGSTAIRFINDER_CGDIR, 都沒有則略過整合測試
#   -Filter    vstest 的測試篩選, e.g. "TestCategory!=Integration" 只跑單元測試
#   -NoBuild   不重新建置
param(
    [string]$Configuration = 'Debug',
    [string]$CgDir,
    [string]$Filter,
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'

if (-not $NoBuild) {
    & (Join-Path $PSScriptRoot 'build.ps1') -Configuration $Configuration
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$vswhere = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vstest = & $vswhere -latest -products * -find '**\TestWindow\vstest.console.exe' | Select-Object -First 1
if (-not $vstest) {
    Write-Host 'vstest.console.exe not found. Install "Build Tools for Visual Studio" with the .NET desktop build tools workload.' -ForegroundColor Red
    exit 1
}

if ($CgDir) { $env:CGSTAIRFINDER_CGDIR = $CgDir }

$dll = Join-Path $PSScriptRoot "..\src\CgStairFinder.Tests\bin\$Configuration\net48\CgStairFinder.Tests.dll"
$vstestArgs = @($dll, '/Logger:console;verbosity=normal')
if ($Filter) { $vstestArgs += "/TestCaseFilter:$Filter" }

& $vstest @vstestArgs
exit $LASTEXITCODE
