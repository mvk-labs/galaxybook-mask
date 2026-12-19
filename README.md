# Galaxy Book Mask

Samsung marka olmayan Windows 10/11 bilgisayarları **Samsung Galaxy Book** (`NP960XFG-KC4UK`) olarak tanıtarak **Samsung Notes, Quick Share, Samsung Galeri, Galaxy Buds, Samsung Find, Samsung Flow** ve diğer Samsung uygulamalarındaki cihaz kısıtlamasını aşan modern kontrol paneli ve Windows kurulum sihirbazı.

Eski `.bat` / `.vbs` betiklerinin aksine siyah CMD penceresi açmaz, yüksek çözünürlüklü (Per-Monitor v2 DPI) koyu temalı yerel bir Windows arayüzü sunar ve açılışta `SYSTEM` yetkisiyle sessizce uygulanır.

---

## Ekran Görüntüleri

### 1. Ana Kontrol Paneli (`GalaxyBookMask.exe`)

<p align="center">
  <img src="docs/main-window.png" alt="Galaxy Book Mask Ana Ekran" width="480" />
</p>

- **Sistem Durumu Kartı:** Aktif BIOS kimliğini (`Samsung · NP960XFG-KC4UK`), gerçek donanım bilginizi ve bilgisayarınızda kurulu Samsung Store uygulamalarını anlık olarak gösterir.
- **Maskeyi Aç / Kapat:** Tek tıkla Galaxy Book kimliğini uygular veya bilgisayarı yeniden başlatmaya gerek kalmadan gerçek donanım kimliğinize geri döndürür.
- **Samsung Uygulamaları Hızlı Başlatıcı:** Kurulu uygulamaları (*Samsung Notes, Quick Share, Samsung Galeri, Samsung Account, Galaxy Buds, Samsung Find, Samsung Flow, Screen Recorder, Smart Switch, Galaxy Connect, Galaxy Book Experience*) otomatik listeler. Maske kapalıyken bile seçili uygulamayı geçici maske ile sessizce başlatabilir veya masaüstüne tek tık kısayolu oluşturabilirsiniz.
- **Windows Açılışında Sessiz Çalıştır:** Görev Zamanlayıcı (`GalaxyBookMaskSilent`) üzerinden **`SYSTEM` (`S-1-5-18`)** yetkisiyle önyükleme (`BootTrigger`) ve oturum açılışında (`LogonTrigger`) çalışır; her yeniden başlatmada siyah CMD ekranı veya UAC ("Evet") uyarısı çıkarmadan maskeyi otomatik uygular.

### 2. Tek Dosyalık Kurulum Sihirbazı (`GalaxyBookMaskSetup.exe`)

<p align="center">
  <img src="docs/setup-wizard.png" alt="Galaxy Book Mask Kurulum Sihirbazı" width="440" />
</p>

- Uygulamayı `C:\Program Files\GalaxyBookMask\` altına kurar.
- **Başlat Menüsü** ve isteğe bağlı **Masaüstü** kısayolu oluşturur.
- Sessiz başlangıç görevini otomatik olarak yeni kurulum yoluna göre ayarlar.
- Windows **Ayarlar > Yüklü Uygulamalar** üzerinden tek tıkla temiz kaldırma (`Uninstall.exe`) desteği sunar (kaldırırken tüm kısayolları, zamanlanmış görevi siler ve gerçek donanım kimliğini geri yükler).

---

## İndir & Kur (Kullanım)

1. Sağdaki **[Releases](https://github.com/mvk-labs/galaxybook-mask/releases/latest)** sayfasından **`GalaxyBookMaskSetup.exe`** dosyasını indirin.
2. Dosyayı çalıştırıp **Kur** butonuna tıklayın ve Windows yönetici (UAC) onayını verin.
3. Kurulumdan sonra **Başlat Menüsü → Galaxy Book Mask** üzerinden veya masaüstü kısayolundan dilediğiniz zaman durumu kontrol edebilirsiniz.

> **Taşınabilir Sürüm:** Kurulum yapmadan kullanmak isterseniz aynı Releases sayfasından **`GalaxyBookMask.exe`** dosyasını indirip doğrudan çalıştırabilirsiniz.

---

## Kaynak Koddan Derleme

Windows 10/11 üzerinde dahili bulunan .NET Framework 4.x (`csc.exe`) ile ek bir geliştirme aracı kurmadan derleyebilirsiniz:

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build_setup.ps1
```

Bu komut hem `GalaxyBookMask.exe` dosyasını hem de içine gömülü tek dosyalık `GalaxyBookMaskSetup.exe` kurulum sihirbazını üretir.

---

## Klasör Yapısı

- `src/` — Açık kaynak C# kodları (`Program.cs`, `Setup.cs`), Per-Monitor v2 DPI manifestleri, ikon üreticisi (`make_icon.ps1`) ve derleme betikleri (`build.ps1`, `build_setup.ps1`)
- `docs/` — README için uygulama ekran görüntüleri
- `legacy/` — Orijinal `.bat` betikleri ve orijinal `README.original.md`
- `LICENSE` — MIT Lisansı (`kellwinr` & `mvk-labs`)

---

## Komut Satırı Modları (İsteğe Bağlı)

- `GalaxyBookMask.exe --apply-silent` — Maskeyi pencere açmadan uygular
- `GalaxyBookMask.exe --restore-silent` — Gerçek donanım kimliğini geri yükler
- `GalaxyBookMask.exe --direct-launch [anahtar]` — Seçili uygulamayı sessizce başlatır (`notes`, `quickshare`, `gallery`, `buds`, `find`, `flow`, `account` vb.)
- `GalaxyBookMask.exe --enable-startup` / `--disable-startup` — Sessiz başlangıç görevini yönetir

---

## Orijinal Proje & Önemli Notlar

- Orijinal proje: [kellwinr/galaxybook_mask](https://github.com/kellwinr/galaxybook_mask) (tabanı: [obrobrio2000/Samsung-Quick-Share-4-All](https://github.com/obrobrio2000/Samsung-Quick-Share-4-All) ve [iknothing](https://github.com/iknothing)).
- **"Connecting to a service"** senkronizasyon hatası alırsanız Microsoft Store veya terminal üzerinden **Samsung Account** kurup oturum açmanız gerekir:
  ```powershell
  winget install 9P98T77876KZ
  ```
- **Antivirüs Notu:** Derlenen `.exe` dosyaları dijital kod imzası taşımadığı ve sistem BIOS kayıt defteri (`HKLM\HARDWARE\DESCRIPTION\System\BIOS`) ile Görev Zamanlayıcı'yı güncellediği için bazı antivirüsler hatalı pozitif (*false positive*) uyarısı verebilir; tüm kaynak kod açıktır ve kendi bilgisayarınızda doğrudan derleyebilirsiniz.
- Bu araç kişisel cihaz uyumluluk amaçlıdır; kullanım sorumluluğu kullanıcıya aittir.
