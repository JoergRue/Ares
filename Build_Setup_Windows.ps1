<#
.SYNOPSIS
    Builds the Windows installer of Ares (Editor + Player) with VS 2022 MSBuild and Inno Setup 5.

.DESCRIPTION
    1. Stamps the version into all AssemblyInfo.cs, Setup\*.iss and Version.java files
       (what the root ant build.xml, target updateVersions, did). Files keep their bytes
       except for the version numbers.
    2. Rebuilds Ares.sln in Release against the .NET 4.8 reference assemblies.
    3. Copies the Windows files into build\Ares (Windows part of the NAnt target prepareSetup).
    4. Compiles Setup\Ares_Setup.iss into build\output\Ares-<Version>-Setup.exe.

    Not included: the Mono/Linux player, the MeisterGeister plugin, the portable zips.
    The Java Controller is included only if build\Ares\Controller\Ares.Controller.exe exists,
    i.e. it was built beforehand with ant (Ares.Controller\Ares.Controller\ant, target prepareSetup).
    Logs go to tmp\setup-build.log (MSBuild) and tmp\setup-iscc.log (Inno Setup).

.EXAMPLE
    .\Build_Setup_Windows.ps1 -Version 3.4.0

.EXAMPLE
    .\Build_Setup_Windows.ps1 -Version 3.4.0 -Sign -SignToolDir "C:\Program Files (x86)\Windows Kits\10\bin\10.0.22621.0\x86"
    Signs setup and uninstaller via CodeSigning\sign.cmd (needs the certificate files next to it).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version,

    [switch]$SkipVersionStamp,

    [switch]$Sign,

    [string]$SignToolDir,

    [string]$MSBuild = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe',

    [string]$InnoSetupCompiler = 'C:\Program Files (x86)\Inno Setup 5\ISCC.exe'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repo = $PSScriptRoot
$logDir = Join-Path $repo 'tmp'
$releaseBin = Join-Path $repo 'bin\Release'
$aresDir = Join-Path $repo 'build\Ares'
$playerEditorDir = Join-Path $aresDir 'Player_Editor'
$setupScript = Join-Path $repo 'Setup\Ares_Setup.iss'

# Latin-1 maps every byte to one char and back, so files keep their encoding, BOM and line endings.
$byteTransparent = [System.Text.Encoding]::GetEncoding(28591)

function Update-VersionInFile([string]$Path, [string]$Pattern, [string]$Replacement) {
    $original = $byteTransparent.GetString([System.IO.File]::ReadAllBytes($Path))
    $updated = [regex]::Replace($original, $Pattern, $Replacement)
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllBytes($Path, $byteTransparent.GetBytes($updated))
        Write-Host "  stamped $Path"
    }
}

function Get-SourceFiles([string]$Filter) {
    Get-ChildItem -Path $repo -Filter $Filter -File -Recurse |
        Where-Object { $_.FullName -notmatch '\\(bin|obj|build|tmp|\.vs|\.git|packages)\\' }
}

function Set-ProductVersion {
    Write-Host "Stamping version $Version ..."
    $fourPartVersion = $Version + '.0'
    foreach ($file in Get-SourceFiles 'AssemblyInfo.cs') {
        # The MeisterGeister plugin keeps its own AssemblyVersion (as in build.xml).
        if ($file.FullName -notlike '*\Ares.MGPlugin\Properties\AssemblyInfo.cs') {
            Update-VersionInFile $file.FullName 'AssemblyVersion\("\d+\.\d+\.\d+\.\d+"\)' ('AssemblyVersion("' + $fourPartVersion + '")')
        }
        Update-VersionInFile $file.FullName 'AssemblyFileVersion\("\d+\.\d+\.\d+\.\d+"\)' ('AssemblyFileVersion("' + $fourPartVersion + '")')
    }
    foreach ($file in Get-ChildItem -Path (Join-Path $repo 'Setup') -Filter '*.iss' -File) {
        Update-VersionInFile $file.FullName '#define MyAppVersion "\d+\.\d+\.\d+"' ('#define MyAppVersion "' + $Version + '"')
    }
    foreach ($file in Get-SourceFiles 'Version.java') {
        Update-VersionInFile $file.FullName 'Version\.parse\("\d+\.\d+\.\d+"\)' ('Version.parse("' + $Version + '")')
    }
}

function Invoke-ReleaseBuild {
    $buildLog = Join-Path $logDir 'setup-build.log'
    Write-Host "Building Ares.sln (Release), log: $buildLog ..."
    # The projects target .NET 4.0/4.5; VS 2022 only has the 4.8 reference assemblies.
    & $MSBuild (Join-Path $repo 'Ares.sln') /t:Rebuild /p:Configuration=Release /p:TargetFrameworkVersion=v4.8 /p:TargetFrameworkProfile= /v:m /nologo "/flp:LogFile=$buildLog;Verbosity=normal"
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed with exit code $LASTEXITCODE, see $buildLog"
    }
    foreach ($exe in 'Ares.Player.exe', 'Ares.Editor.exe', 'Ares.CmdLinePlayer.exe') {
        if (-not (Test-Path (Join-Path $releaseBin $exe))) {
            throw "Build output $exe is missing in $releaseBin"
        }
    }
}

function Copy-MatchingFiles([string]$SourceDir, [string]$TargetDir, [string[]]$Include, [string[]]$Exclude = @(), [switch]$Recurse) {
    $files = Get-ChildItem -Path $SourceDir -File -Recurse:$Recurse
    foreach ($file in $files) {
        $relativePath = $file.FullName.Substring($SourceDir.Length).TrimStart('\')
        $isIncluded = @($Include | Where-Object { $relativePath -like $_ -or $file.Name -like $_ }).Count -gt 0
        $isExcluded = @($Exclude | Where-Object { $relativePath -like $_ }).Count -gt 0
        if ($isIncluded -and -not $isExcluded) {
            $target = Join-Path $TargetDir $relativePath
            New-Item -ItemType Directory -Force -Path (Split-Path $target -Parent) | Out-Null
            Copy-Item -Path $file.FullName -Destination $target -Force
        }
    }
}

function Copy-SetupFiles {
    Write-Host "Copying files to $aresDir ..."
    # Only Player_Editor is rebuilt here; build\Ares\Controller may come from a separate ant build.
    if (Test-Path $playerEditorDir) {
        Remove-Item -Path $playerEditorDir -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $playerEditorDir | Out-Null

    Copy-MatchingFiles $releaseBin $playerEditorDir @('*.dll', '*.exe', '*.config') -Recurse
    $playersProject = Join-Path $repo 'Ares.Players'
    Copy-MatchingFiles (Join-Path $playersProject 'Images') (Join-Path $playerEditorDir 'Images') @('*') -Recurse
    Copy-MatchingFiles (Join-Path $playersProject 'Views') (Join-Path $playerEditorDir 'Views') @('*') -Exclude @('*.cshtml') -Recurse
    Copy-MatchingFiles $repo $playerEditorDir @('*.ico', 'WeifenLuo.WinFormsUI.License.txt', 'HtmlRendererLicence.txt', 'MouseKeyboardHooksLicence.txt', 'ServiceStackLicence.txt', 'RestSharpLicence.txt', 'ChromaprintLicence.txt', 'FfmpegLicence.txt', 'TipsOfTheDay.xml', 'TipsOfTheDay_de.xml')
    Copy-MatchingFiles (Join-Path $repo 'Libraries') $playerEditorDir @('*.dll', '*.exe')
    Copy-MatchingFiles $repo $aresDir @('*.txt') -Exclude @('WeifenLuo.WinFormsUI.License.txt')
}

function Invoke-SetupCompiler {
    $isccLog = Join-Path $logDir 'setup-iscc.log'
    $arguments = @('/Qp', "/DMyAppVersion=$Version")
    if ($Sign) {
        if (-not $SignToolDir) {
            throw '-Sign needs -SignToolDir (directory containing signtool.exe)'
        }
        $signScript = Join-Path $repo 'CodeSigning\sign.cmd'
        $arguments += '/DSIGN'
        $arguments += '/Ssignscript=' + $signScript + ' $q' + $SignToolDir.TrimEnd('\') + '\$q $f'
    }
    $arguments += $setupScript
    if (-not (Test-Path (Join-Path $aresDir 'Controller\Ares.Controller.exe'))) {
        Write-Host 'Java Controller not built (build\Ares\Controller), setup is built without it.'
    }
    Write-Host "Compiling setup, log: $isccLog ..."
    # ISCC reports errors on stderr; collect both streams without turning them into terminating errors.
    $ErrorActionPreference = 'Continue'
    $output = & $InnoSetupCompiler @arguments 2>&1 | ForEach-Object { "$_" }
    $exitCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    $output | Out-File -FilePath $isccLog -Encoding utf8
    $output | Write-Host
    if ($exitCode -ne 0) {
        throw "Inno Setup failed with exit code $exitCode, see $isccLog"
    }
    $setupExe = Join-Path $repo "build\output\Ares-$Version-Setup.exe"
    if (-not (Test-Path $setupExe)) {
        throw "Setup $setupExe was not created"
    }
    Write-Host "Setup created: $setupExe"
}

New-Item -ItemType Directory -Force -Path $logDir | Out-Null
if (-not $SkipVersionStamp) {
    Set-ProductVersion
}
Invoke-ReleaseBuild
Copy-SetupFiles
Invoke-SetupCompiler
