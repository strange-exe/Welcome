# Builds the Welcome installer: runs the tests, publishes a self-contained win-x64 build, compiles
# installer\Welcome.iss with Inno Setup 7, and writes the setup's SHA-256 next to it.
# Output: publish\installer\Welcome-<version>-setup.exe and .sha256 (publish\ is ignored by git).
# Never runs the app or the setup it builds. -Iscc names ISCC.exe; otherwise the usual Inno Setup 7 folders are tried.
param([string]$Iscc = '')
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'src\Welcome\Welcome.csproj'

# The version comes from the project file, so the exe, the setup name and the release tag all match.
$version = ([xml](Get-Content -Raw $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Version in $project must look like 1.2.3 (found '$version')" }

if ($Iscc) {
    if (-not (Test-Path $Iscc -PathType Leaf)) { throw "ISCC.exe not found at $Iscc" }
} else {
    $Iscc = @(
        (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Programs\Inno Setup 7\ISCC.exe'),
        (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 7\ISCC.exe'),
        (Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'Inno Setup 7\ISCC.exe')
    ) | Where-Object { Test-Path $_ -PathType Leaf } | Select-Object -First 1
    if (-not $Iscc) { throw 'Inno Setup 7 (ISCC.exe) not found; install it or pass -Iscc <path>' }
}

dotnet test (Join-Path $root 'tests\Welcome.Tests') -c Release
if ($LASTEXITCODE) { throw "tests failed ($LASTEXITCODE)" }

$app = Join-Path $root 'publish\app'
$out = Join-Path $root 'publish\installer'
if (Test-Path $app) { Remove-Item -Recurse -Force -LiteralPath $app }
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -Filter 'Welcome-*-setup.*' | Remove-Item

dotnet publish $project -c Release -r win-x64 --self-contained true -p:DebugType=none -o $app
if ($LASTEXITCODE) { throw "dotnet publish failed ($LASTEXITCODE)" }
foreach ($f in @('Welcome.exe', 'web\greet.html', 'web\settings.html', 'WebView2Loader.dll')) {
    if (-not (Test-Path (Join-Path $app $f))) { throw "publish output is missing $f" }
}

& $Iscc /Qp "/DAppVersion=$version" "/DPublishDir=$app" "/O$out" (Join-Path $root 'installer\Welcome.iss')
if ($LASTEXITCODE) { throw "ISCC.exe failed ($LASTEXITCODE)" }

$setup = Join-Path $out "Welcome-$version-setup.exe"
if (-not (Test-Path $setup)) { throw "ISCC.exe did not write $setup" }
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$setup.sha256", "$hash  Welcome-$version-setup.exe`n", [Text.UTF8Encoding]::new($false))
'{0}  {1:N1} MB  sha256 {2}' -f $setup, ((Get-Item $setup).Length / 1MB), $hash
