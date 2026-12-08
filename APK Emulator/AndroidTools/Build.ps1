param(
    [Parameter(Mandatory=$true)][string]$Jdk,
    [Parameter(Mandatory=$true)][string]$Platform,
    [Parameter(Mandatory=$true)][string]$BuildTools,
    [switch]$SamplesOnly
)

$ErrorActionPreference = 'Stop'
$Jdk = (Resolve-Path -LiteralPath $Jdk).Path
$Platform = (Resolve-Path -LiteralPath $Platform).Path
$BuildTools = (Resolve-Path -LiteralPath $BuildTools).Path
$env:JAVA_HOME = $Jdk
$androidJar = Join-Path $Platform 'android.jar'
$keyDir = Join-Path $env:LOCALAPPDATA 'BasitApkEmulator'
New-Item -ItemType Directory -Force -Path $keyDir | Out-Null
$key = Join-Path $keyDir 'tools-local.jks'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('basit-apk-build-' + [Guid]::NewGuid().ToString('N'))
$out = Join-Path (Split-Path $PSScriptRoot) 'Uygulamalar'
New-Item -ItemType Directory -Force -Path $stage,$out | Out-Null

function Invoke-Tool($path, [string[]]$arguments) {
    & $path @arguments
    if ($LASTEXITCODE -ne 0) { throw "Android tool failed ($LASTEXITCODE): $path" }
}

function Build-Dex($name, [string[]]$sources) {
    $classes = "$name-classes"
    $dex = "$name-dex"
    $jar = "$name.jar"
    New-Item -ItemType Directory -Path $classes,$dex | Out-Null
    Invoke-Tool (Join-Path $Jdk 'bin\javac.exe') (@('-encoding','UTF-8','--release','8','-classpath',$androidJar,'-d',$classes) + $sources)
    Invoke-Tool (Join-Path $Jdk 'bin\jar.exe') @('cf',$jar,'-C',$classes,'.')
    Invoke-Tool (Join-Path $BuildTools 'd8.bat') @('--min-api','24','--lib',$androidJar,'--output',$dex,$jar)
}

function Build-Apk($manifest, $dex, $filename) {
    Invoke-Tool (Join-Path $BuildTools 'aapt2.exe') @('link','-I',$androidJar,'--manifest',$manifest,'-o','unsigned.apk')
    Invoke-Tool (Join-Path $Jdk 'bin\jar.exe') @('uf','unsigned.apk','-C',$dex,'classes.dex')
    Invoke-Tool (Join-Path $BuildTools 'zipalign.exe') @('-f','4','unsigned.apk','aligned.apk')
    Invoke-Tool (Join-Path $BuildTools 'apksigner.bat') @('sign','--ks',$key,'--ks-pass','pass:android','--out',$filename,'aligned.apk')
    Invoke-Tool (Join-Path $BuildTools 'apksigner.bat') @('verify',$filename)
    Copy-Item -LiteralPath $filename -Destination $out -Force
}

Push-Location -LiteralPath $stage
try {
    if (!(Test-Path -LiteralPath $key)) {
        Invoke-Tool (Join-Path $Jdk 'bin\keytool.exe') @('-genkeypair','-keystore',$key,'-storepass','android',
            '-alias','tools','-keyalg','RSA','-keysize','2048','-validity','10000','-dname','CN=Basit APK Local')
    }
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src') -Destination $stage -Recurse
    if (!$SamplesOnly) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ToolManifest.xml') -Destination $stage
        Build-Dex 'tools' @(Get-ChildItem 'src\com\basitapk\tools' -Filter '*.java' | ForEach-Object { 'src\com\basitapk\tools\' + $_.Name })
        Build-Apk 'ToolManifest.xml' 'tools-dex' 'APK-Araclari.apk'
    }
    $sampleBuilder = Join-Path $PSScriptRoot 'TestApkleriniDerle.ps1'
    if (Test-Path -LiteralPath $sampleBuilder) {
        & $sampleBuilder
    } elseif ($SamplesOnly) {
        throw 'Yerel test APK derleme dosyasi bulunamadi.'
    }
} finally {
    Pop-Location
    $resolved = [IO.Path]::GetFullPath($stage)
    if ($resolved.StartsWith((Join-Path ([IO.Path]::GetTempPath()) 'basit-apk-build-'), [StringComparison]::OrdinalIgnoreCase)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
