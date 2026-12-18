# Compila GoCleaner.exe y el instalador GoCleaner-Setup.exe con el compilador de C# incluido en Windows (.NET Framework 4.8 + WPF).
# Uso:  powershell -ExecutionPolicy Bypass -File build.ps1 [-Test] [-NoSetup]
#   -Test     genera además GoCleaner-test.exe, que no pide permisos de administrador (para pruebas)
param([switch]$Test, [switch]$NoSetup)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$csc = "$fw\csc.exe"
$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $out | Out-Null

$ico = Join-Path $root 'build\GoCleaner.ico'
if (-not (Test-Path $ico)) { & (Join-Path $root 'build\make-icon.ps1') -Out $ico }

$common = @('/nologo', '/optimize+', '/platform:x64', '/target:winexe', '/langversion:5', "/lib:$fw\WPF",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Xaml.dll', '/r:System.Windows.Forms.dll', '/r:Microsoft.VisualBasic.dll', '/r:System.Management.dll',
    '/r:WindowsBase.dll', '/r:PresentationCore.dll', '/r:PresentationFramework.dll',
    "/win32icon:$ico")
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$xaml = '/resource:' + (Join-Path $root 'ui\MainWindow.xaml') + ',GoCleaner.MainWindow.xaml'
$manifest = Join-Path $root 'build\app.manifest'

$app = Join-Path $out 'GoCleaner.exe'
& $csc @common "/win32manifest:$manifest" $xaml "/out:$app" @src
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de GoCleaner.exe' }

if ($Test) {
    $testManifest = Join-Path $env:TEMP 'gocleaner-test.manifest'
    (Get-Content $manifest -Raw) -replace 'requireAdministrator', 'asInvoker' | Set-Content $testManifest -Encoding UTF8
    & $csc @common "/win32manifest:$testManifest" $xaml "/out:$(Join-Path $out 'GoCleaner-test.exe')" @src
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de prueba' }
}

if (-not $NoSetup) {
    $setup = Join-Path $out 'GoCleaner-Setup.exe'
    & $csc @common "/win32manifest:$manifest" "/resource:$app,GoCleaner.exe" "/out:$setup" (Join-Path $root 'setup\Setup.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del instalador' }
}

Get-ChildItem $out -Filter *.exe | Select-Object Name, @{n = 'KB'; e = { [math]::Round($_.Length / 1KB) } }
