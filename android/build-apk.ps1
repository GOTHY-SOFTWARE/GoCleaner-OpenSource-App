# Compila y firma GoCleaner.apk sin Gradle: aapt2 + javac + d8 + zipalign + apksigner.
# Requisitos: JDK 17 y Android SDK (platforms;android-34, build-tools;34.0.0).
# Uso:  powershell -ExecutionPolicy Bypass -File android\build-apk.ps1 [-Sdk <ruta>] [-Jdk <ruta>]
param(
    [string]$Sdk = $(if ($env:ANDROID_HOME) { $env:ANDROID_HOME } else { "$env:USERPROFILE\Android\sdk" }),
    [string]$Jdk = $(if ($env:JAVA_HOME) { $env:JAVA_HOME } else { "$env:USERPROFILE\Android\jdk-17" })
)
$ErrorActionPreference = 'Continue'   # los errores se detectan con $LASTEXITCODE
$here = $PSScriptRoot
$bt = Join-Path $Sdk 'build-tools\34.0.0'
$jar = Join-Path $Sdk 'platforms\android-34\android.jar'
foreach ($p in $bt, $jar, "$Jdk\bin\javac.exe") { if (-not (Test-Path $p)) { throw "No se encontró $p. Revisá -Sdk / -Jdk (ver README)." } }
$env:JAVA_HOME = $Jdk
$env:PATH = "$Jdk\bin;$env:PATH"

$out = Join-Path $here 'build'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force "$out\gen", "$out\classes", "$out\dex" | Out-Null

if (-not (Test-Path "$here\res\mipmap-mdpi\ic_launcher.png")) { & "$here\make-icons.ps1" }

Write-Host '1/6 Recursos (aapt2)…'
& "$bt\aapt2.exe" compile --dir "$here\res" -o "$out\res.zip"
if ($LASTEXITCODE) { throw 'aapt2 compile falló' }
& "$bt\aapt2.exe" link -o "$out\base.apk" -I $jar --manifest "$here\AndroidManifest.xml" --java "$out\gen" "$out\res.zip"
if ($LASTEXITCODE) { throw 'aapt2 link falló' }

Write-Host '2/6 Java (javac)…'
$src = @(Get-ChildItem "$here\src", "$out\gen" -Recurse -Filter *.java | ForEach-Object { $_.FullName })
& "$Jdk\bin\javac.exe" -nowarn -encoding UTF-8 -source 8 -target 8 -bootclasspath $jar -classpath "$bt\core-lambda-stubs.jar" -d "$out\classes" @src 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -notmatch '^Note:|warning' }
if ($LASTEXITCODE) { throw 'javac falló' }

Write-Host '3/6 Dex (d8)…'
$classes = @(Get-ChildItem "$out\classes" -Recurse -Filter *.class | ForEach-Object { $_.FullName })
& "$bt\d8.bat" --release --min-api 26 --lib $jar --output "$out\dex" @classes
if ($LASTEXITCODE) { throw 'd8 falló' }

Write-Host '4/6 Empaquetado…'
Copy-Item "$out\base.apk" "$out\unsigned.apk"
Push-Location "$out\dex"
& "$bt\aapt.exe" add "$out\unsigned.apk" classes.dex | Out-Null
Pop-Location
if ($LASTEXITCODE) { throw 'aapt add falló' }
& "$bt\zipalign.exe" -p -f 4 "$out\unsigned.apk" "$out\aligned.apk"
if ($LASTEXITCODE) { throw 'zipalign falló' }

Write-Host '5/6 Firma (apksigner)…'
# La clave de firma NO se sube al repo. Si no existe, se crea una nueva (las actualizaciones deben firmarse con la misma clave).
$ks = Join-Path $here 'signing\gocleaner.jks'
$props = Join-Path $here 'signing\keystore.properties'
if (-not (Test-Path $ks)) {
    New-Item -ItemType Directory -Force (Split-Path $ks) | Out-Null
    $pass = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 24 | ForEach-Object { [char]$_ })
    & "$Jdk\bin\keytool.exe" -genkeypair -keystore $ks -alias gocleaner -keyalg RSA -keysize 2048 -validity 10000 `
        -storepass $pass -keypass $pass -dname "CN=GoCleaner, O=Gothy Software, C=AR" 2>&1 | Out-Null
    "storePassword=$pass" | Set-Content $props -Encoding ASCII
    Write-Host "   Clave nueva creada en $ks (guardala: sin ella no se pueden publicar actualizaciones)."
}
$pass = ((Get-Content $props) -replace '^storePassword=', '')
$apk = Join-Path $here '..\dist\GoCleaner.apk'
New-Item -ItemType Directory -Force (Split-Path $apk) | Out-Null
& "$bt\apksigner.bat" sign --v4-signing-enabled false --ks $ks --ks-key-alias gocleaner --ks-pass "pass:$pass" --key-pass "pass:$pass" --out $apk "$out\aligned.apk"
if ($LASTEXITCODE) { throw 'apksigner falló' }

Write-Host '6/6 Verificación…'
& "$bt\apksigner.bat" verify --print-certs $apk | Select-Object -First 2
$apk = (Resolve-Path $apk).Path
Write-Host ("APK listo: {0} ({1:N0} KB)" -f $apk, ((Get-Item $apk).Length / 1KB))
