# Run in Windows PowerShell 5.1 or PowerShell 7. No package manager required.
param([Parameter(Mandatory=$true)][string]$FontPath,
      [string]$Destination=(Join-Path $PSScriptRoot 'work'),
      [switch]$Tests)
$ErrorActionPreference='Stop'
$ttf=(Resolve-Path -LiteralPath $FontPath).Path
if ((Get-FileHash -LiteralPath $ttf).Hash -ne 'f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a') {
    throw 'Expected unmodified LXGWWenKai-Medium.ttf v1.530'
}
$name='HOI4-ImGui-ZH-v1.0.0-win-x64'
$out=[IO.Path]::GetFullPath((Join-Path $Destination $name))
$archive=$out+'.zip'
if ((Test-Path -LiteralPath $out) -or (Test-Path -LiteralPath $archive)) {throw 'Choose a new destination.'}
New-Item -ItemType Directory -Path $out | Out-Null
$cc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    $common=@('/nologo','/platform:x64','/optimize+','/codepage:65001','/r:System.Web.Extensions.dll','/r:Microsoft.CSharp.dll','/resource:steam.json,steam.json','/resource:postern.json,postern.json','Localizer.cs','Player.cs')
    & $cc /target:winexe "/out:$out\HOI4-ImGui-ZH.exe" @common
    if($LASTEXITCODE -ne 0){throw 'Compile failed'}
    Copy-Item -LiteralPath $ttf -Destination "$out\LXGWWenKai-Medium.ttf"
    Copy-Item -LiteralPath 'OFL.txt' -Destination $out
    Copy-Item -LiteralPath 'validation\smoke-steam.txt' -Destination "$out\commands.txt"
    $guide=[IO.File]::ReadAllText("$PSScriptRoot\Guide.txt")
    [IO.File]::WriteAllText((Join-Path $out ([string][char]0x4f7f+[char]0x7528+[char]0x8bf4+[char]0x660e+'.txt')),$guide,[Text.UTF8Encoding]::new($true))
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($out,$archive,[IO.Compression.CompressionLevel]::Optimal,$true)
    Get-FileHash -LiteralPath $archive
    if($Tests) {
        $testdir=$out+'-tests'
        New-Item -ItemType Directory -Path $testdir | Out-Null
        Copy-Item "$out\LXGWWenKai-Medium.ttf" $testdir
        & $cc /target:exe /main:PlayerTests "/out:$testdir\PlayerTests.exe" @common PlayerTests.cs
        if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
    }
} finally {Pop-Location}
