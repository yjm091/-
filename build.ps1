param([switch]$Verify, [switch]$Inno)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Invoke-DotnetBuild {
    param([string[]]$Arguments)
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet 执行失败，退出码 $LASTEXITCODE" }
}
Invoke-DotnetBuild @('publish','src/MiniDesk/MiniDesk.csproj','-c','Release','-r','win-x64','--self-contained','false','-p:PublishSingleFile=true','-p:DebugType=None','-p:DebugSymbols=false','-p:NuGetAudit=false','-o','artifacts/current/publish')
Invoke-DotnetBuild @('publish','installer/MiniDeskSetup.csproj','-c','Release','-r','win-x64','--self-contained','false','-p:PublishSingleFile=true','-p:DebugType=None','-p:DebugSymbols=false','-p:NuGetAudit=false','-o','artifacts/current/installer')
if ($Verify) {
    Invoke-DotnetBuild @('run','--project','tests/MiniDesk.Verify/MiniDesk.Verify.csproj','-c','Release','-p:NuGetAudit=false','--','artifacts/reports')
}
if ($Inno) {
    $compiler = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    if (-not $compiler) { $compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe' }
    if (-not (Test-Path -LiteralPath $compiler)) { throw '未找到 Inno Setup 编译器。' }
    & $compiler 'installer/MiniDesk.iss'
    if ($LASTEXITCODE -ne 0) { throw 'Inno Setup 编译失败。' }
}
