# Basit APK Emülatörü

Windows 10 ve 11 x64 için Android APK çalıştırıcısı. Google'ın Android Emulator motoruyla bir sanal Android cihazını açabilir, Windows'tan APK seçip kurabilirsin.

## Hızlı başlangıç

Kurulumdan sonra **APK Emulator.exe** dosyasını aç. Doğrudan **Android’i başlat** dersen varsayılan **Android 15 · Boş** cihazı açılır. Sürüm seçtiğinde **Boş**, **F-Droid** veya **Google Play** profiliyle devam edebilirsin.

| Android sürümü | API | Varsayılan RAM |
| --- | ---: | ---: |
| Android 15 | 35 | 2,5 GB |
| Android 16 | 36 | 3 GB |
| Android 17 | 37 | 4 GB |

**APK ekle** ile birden fazla dosya seçebilir veya dosyaları başlatıcıya sürükleyebilirsin. Seçilen APK'lar kurulur ve Android ana ekranda kalır. Başlatıcı sistem tepsisine geçtikten sonra Android penceresinin yan panelinden tam ekrana geçebilir veya yeni APK ekleyebilirsin.

Başlatıcının **⋯** menüsünde RAM, sanal SD kart ve yazılı onayla sıfırlama bulunur. Android içindeki **Tarayıcı** ve **APK Kitaplığı** web sayfalarını ve cihazdaki APK dosyalarını açar.

## Kurulum

Depoyu indir veya klonla. **APK Emulator** klasöründe PowerShell açıp aşağıdaki komutu çalıştır.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Kurulum.ps1
```

Kurulum, Android araçlarını ve sistem imajlarını Google'dan, F-Droid istemcisini kendi resmî deposundan indirir. Tam kurulum yaklaşık 9 GB indirir. Kurulumdan sonra **APK Emulator.exe** dosyasını aç.

Her sürüm ve mağaza seçimi ayrı bir sanal cihaz kullanır. Google Play profili, Play Store'u ve oturum açmak için gerekli Google sistem bileşenlerini içerir. Diğer isteğe bağlı Google uygulamaları ilk açılışta Android kullanıcı hesabından kaldırılır.

## Kaynak kod

- [Windows başlatıcısı](APK%20Emulator/Launcher.cs)
- [Android yardımcı uygulamaları](APK%20Emulator/AndroidTools)
- [Kullanım kılavuzu](APK%20Emulator/Kullan%C4%B1m.md)

Başlatıcıyı yeniden derlemek için **APK Emulator** klasöründe Windows'un .NET Framework derleyicisini çalıştır.

```powershell
$sources = (Get-ChildItem -File -Filter '*.cs').FullName
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe '/out:APK Emulator.exe' /reference:System.Windows.Forms.dll /reference:System.Drawing.dll @sources
```
