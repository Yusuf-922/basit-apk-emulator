$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'BasitApkEmulator'
New-Item -ItemType Directory -Force -Path $root | Out-Null

function Install-Package($Package) {
    $destination = Join-Path $root $Package.Destination
    if (Test-Path -LiteralPath (Join-Path $destination $Package.Marker)) { return }

    $stage = Join-Path $root ('setup-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        Push-Location -LiteralPath $stage
        try {
            Write-Host ("Indiriliyor: " + $Package.Name)
            $download = Join-Path $stage 'package.zip'
            & curl.exe --fail --location --progress-bar --retry 2 --max-time 1800 $Package.Url --output $download
            if ($LASTEXITCODE -ne 0) { throw "Indirme basarisiz: $($Package.Name)" }
            if ((Get-FileHash -LiteralPath $download -Algorithm SHA1).Hash -ne $Package.Hash) {
                throw "Dosya dogrulanamadi: $($Package.Name)"
            }

            Write-Host ("Kuruluyor: " + $Package.Name)
            if ($Package.Entry) {
                & tar.exe -xf package.zip $Package.Entry
            } else {
                & tar.exe -xf package.zip
            }
            if ($LASTEXITCODE -ne 0) { throw "Arsiv acilamadi: $($Package.Name)" }
            New-Item -ItemType Directory -Force -Path $destination | Out-Null
            Move-Item -LiteralPath (Join-Path $stage $Package.Source) -Destination $destination
            if (!(Test-Path -LiteralPath (Join-Path $destination $Package.Marker))) {
                throw "Kurulum dogrulanamadi: $($Package.Name)"
            }
        } finally { Pop-Location }
    } finally {
        $resolved = [IO.Path]::GetFullPath($stage)
        if ($resolved.StartsWith((Join-Path $root 'setup-'), [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

function Install-FDroid {
    $directory = Join-Path $PSScriptRoot 'Uygulamalar'
    $destination = Join-Path $directory 'F-Droid.apk'
    $expectedHash = 'DAC55A0D17B1EDF7E7286B48CFBD70C7C52FBB32A00AF062C68830A437C47959'
    if ((Test-Path -LiteralPath $destination) -and
        (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -eq $expectedHash) { return }

    New-Item -ItemType Directory -Force -Path $directory | Out-Null
    $download = Join-Path $directory ('fdroid-' + [Guid]::NewGuid().ToString('N') + '.tmp')
    $url = 'https://f-droid.org/repo/org.fdroid.fdroid_2000053.apk'
    try {
        Write-Host 'Indiriliyor: F-Droid'
        & curl.exe --fail --location --progress-bar --retry 2 --max-time 180 $url --output $download
        if ($LASTEXITCODE -ne 0) { throw 'F-Droid indirilemedi.' }
        if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $expectedHash) {
            throw 'F-Droid APK dosyasi dogrulanamadi.'
        }
        Move-Item -LiteralPath $download -Destination $destination -Force
    } finally {
        if (Test-Path -LiteralPath $download) { Remove-Item -LiteralPath $download }
    }
}

$repository = 'https://dl.google.com/android/repository/'
$packages = @(
    @{ Name = 'ADB'; Url = $repository + 'platform-tools_r37.0.3-win.zip'
       Hash = '7fea85bc18d0480bc81d3603952d666f49496e5a'
       Destination = '.'; Source = 'platform-tools'; Marker = 'platform-tools\adb.exe' },
    @{ Name = 'APK araci'; Url = $repository + 'build-tools_r35_windows.zip'
       Hash = 'af059bb67cf7786f45ee0db85e2d24985df1b4b6'
       Destination = '.'; Source = 'android-15\aapt2.exe'; Marker = 'aapt2.exe'; Entry = 'android-15/aapt2.exe' },
    @{ Name = 'Android Emulator'; Url = $repository + 'emulator-windows_x64-16970787.zip'
       Hash = '7599293267e61ce67423f87848ff8219da09258b'
       Destination = '.'; Source = 'emulator'; Marker = 'emulator\emulator.exe' },
    @{ Name = 'Android 17 AOSP'; Url = $repository + 'sys-img/android/x86_64-37.0_r06.zip'
       Hash = '8842a57a6b146423debb46c1496a9c0986aa1b9e'
       Destination = 'system-images\android-37.0\default'; Source = 'x86_64'; Marker = 'x86_64\system.img' },
    @{ Name = 'Android 16 AOSP'; Url = $repository + 'sys-img/android/x86_64-36_r02.zip'
       Hash = '829c076e8ff448a336097ae25a355b495ba36e2c'
       Destination = 'system-images\android-36\default'; Source = 'x86_64'; Marker = 'x86_64\system.img' },
    @{ Name = 'Android 15'; Url = $repository + 'sys-img/android/x86_64-35_r02.zip'
       Hash = '2d857d170c0d1b827149565da34b3383e5306f7f'
       Destination = 'system-images\android-35\default'; Source = 'x86_64'; Marker = 'x86_64\system.img' },
    @{ Name = 'Android 15 Google Play'; Url = $repository + 'sys-img/google_apis_playstore/x86_64-35_r09.zip'
       Hash = '2f0054868e6aab3c098acd3decba17a82aed4176'
       Destination = 'system-images\android-35\google_apis_playstore'; Source = 'x86_64'; Marker = 'x86_64\system.img' },
    @{ Name = 'Android 16 Google Play'; Url = $repository + 'sys-img/google_apis_playstore/x86_64-36_r07.zip'
       Hash = '16fa3c441d29fde6c9eea2f766eecf77032d68b4'
       Destination = 'system-images\android-36\google_apis_playstore'; Source = 'x86_64'; Marker = 'x86_64\system.img' },
    @{ Name = 'Android 17 Google Play'; Url = $repository + 'sys-img/google_apis_playstore/x86_64-37.0_r08.zip'
       Hash = '7ba53fe131fad2cfc3de2b88e32fde5c529fc9c7'
       Destination = 'system-images\android-37.0\google_apis_playstore'; Source = 'x86_64'; Marker = 'x86_64\system.img' }
)

foreach ($package in $packages) { Install-Package $package }
Install-FDroid
Write-Host 'Kurulum tamamlandi. APK Emulator.exe dosyasini acabilirsin.'
