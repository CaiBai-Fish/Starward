param(
    [string] $Architecture = "x64",
    [string] $Version = "0.1.0",
    [string] $Output = "build/Starward"
)

$ErrorActionPreference = "Stop";

$env:Path += ';C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\';
$env:Path += ';C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\';

dotnet publish src/Starward -c Release -r "win-$Architecture" -o "$Output/app-$Version" -p:Platform=$Architecture -p:Version=$Version;
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE.";
}

msbuild src/Starward.Launcher "-property:Configuration=Release;Platform=$Architecture;OutDir=$(Resolve-Path "$Output/")";
if ($LASTEXITCODE -ne 0) {
    throw "Launcher build failed with exit code $LASTEXITCODE.";
}

Set-Content "$Output/version.ini" -Value "version=$Version";

Remove-Item "$Output/Starward.pdb" -Force -ErrorAction SilentlyContinue;
Remove-Item "$Output/app-$Version/Starward-N.pdb" -Force -ErrorAction SilentlyContinue;
