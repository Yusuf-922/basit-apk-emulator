# APK Emülatörü

Windows 10 ve 11'in x64 sürümleri için APK çalıştırıcı. Sürüm seçmeden **Android’i başlat** dersen **Android 15 · Boş** açılır. **Android 15**, **Android 16** veya **Android 17** seçtiğinde mağaza ekranı açılır.

1. **APK Emulator.exe** dosyasını çift tıklayarak aç. Seçtiğin sürümde **Boş**, **F-Droid** veya **Google Play** ile devam edebilirsin.
2. Başlangıçta uygulama kurmak istersen **APK ekle** ile birden fazla dosya seçebilir veya dosyaları pencereye sürükleyebilirsin. **Başlat ve APK’ları kur** listedekileri kurar ve Android ana ekranı açık kalır.
3. Android açılınca başlatıcı Windows’un sistem tepsisine geçer. Tepsi simgesine çift tıklayarak veya EXE’yi tekrar açarak başlatıcıyı geri getirebilirsin.
4. Varsayılan RAM Android 15 için **2,5 GB**, Android 16 için **3 GB**, Android 17 için **4 GB**. Başlatıcıdaki **⋯ → Bellek ve depolama** menüsünden seçili sürümün RAM ve ek SD kart kapasitesini ayarlayabilirsin. Seçimler emülatörü kapatıp açtığında uygulanır.

Her Android sürümü ve mağaza seçimi ayrı bir sanal cihaz kullanır. **Boş**, cihazla birlikte bir mağaza kurulmayacağı anlamına gelir. Sonradan yüklediğin uygulamalar kendi cihazında saklanır.

**Google Play** profilinde Play Store ve oturum açmak için gereken Google sistem bileşenleri bulunur. İlk çalıştırmada Gmail, Chrome, YouTube ve diğer isteğe bağlı Google uygulamaları Android kullanıcısından kaldırılır. Kaldırmaya izin verilmeyen uygulamalar devre dışı bırakılır. [Android sistem imajları](https://developer.android.com/studio/run/managing-avds)

## Android’i sıfırlama

Başlatıcıda sürümü seçip **⋯ → Android’i sıfırla…** seçeneğini aç. Uyarıyı okuduktan sonra **evet onaylıyorum** yazıp **Enter** tuşuna bas. Seçili Android cihazındaki tüm uygulamalar, hesaplar, ayarlar, dosyalar ve sanal SD kartların içeriği silinir. Android temiz kurulumdan açılır ve başlatıcının yerleşik araçları yeniden kurulur.

## Emülatör yan paneli

- **⛶** tam ekrana geçer. Sağ üstteki **Tam ekrandan çık** pencere moduna döndürür.
- **+** ile Windows’tan birden fazla APK yükleyip açabilir veya Android’in **İndirilenler** klasörüne kopyalayabilirsin.

## Android içindeki uygulamalar

- **Tarayıcı** adres yazıp web sayfası açar.
- **APK Kitaplığı** Android dosyalarından bir veya birkaç APK seçer ve Android’in kurulum onayını açar. İlk kullanımda Android bu uygulama için kurulum izni isteyebilir.
- **F-Droid** mağaza ekranında onu seçtiğinde sanal cihaza kurulur. [Resmî F-Droid istemcisi](https://f-droid.org/packages/org.fdroid.fdroid/)
- **Play Store** için mağaza ekranından **Google Play** seçeneğini seç. Uygulamaları bir Google hesabıyla oturum açarak indirebilirsin.

## Başka bir bilgisayarda kurulum

Bu klasörü kopyala ve klasörün içinde PowerShell aç. Aşağıdaki komut Android araçlarını ve sistem imajlarını Google'dan, F-Droid istemcisini kendi resmî deposundan indirir. Tam kurulum yaklaşık 9 GB indirir.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Kurulum.ps1
```

Kurulumdan sonra **APK Emulator.exe** dosyasını aç. Android dosyaları ve emülatör günlüğü `%LOCALAPPDATA%\BasitApkEmulator` klasöründedir.

Kurulum, seçili Android sürümünün x86_64 sistem imajıyla uyumlu tek dosyalı APK’ları destekler. [Google Android Emulator belgeleri](https://developer.android.com/studio/run/emulator-commandline)
