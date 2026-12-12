# healthCare · Günlük Takip ve Sağlık

[![Testler](https://github.com/EyuphanSimsek00/HealthCare-Saglik-Aliskanlik-Takip/actions/workflows/ci.yml/badge.svg)](https://github.com/EyuphanSimsek00/HealthCare-Saglik-Aliskanlik-Takip/actions/workflows/ci.yml)
![.NET MAUI](https://img.shields.io/badge/.NET%20MAUI-10-512BD4)
![Platform](https://img.shields.io/badge/platform-Android-3DDC84)
![Lisans](https://img.shields.io/badge/lisans-MIT-blue)

Gün içinde kendinle ilgili kayıt tuttuğun bir Android uygulaması. Bir tarafta ruh hali, enerji, uyku ve alışkanlıklar; diğer tarafta tansiyon, ilaç, kilo gibi sağlık ölçümleri. İkisi aynı veri yapısını paylaşır, böylece hayatını ve sağlığını yan yana görebilirsin.

Uygulama girdiğin değerler hakkında yorum yapmaz. Yüksek/düşük etiketi, kırmızı-yeşil renk ya da uyarı yoktur; ilaç kaydı girilmemişse "almadın" değil "kayıt yok" yazar. Veriler yalnızca telefonda durur: sunucu yok, hesap yok.

> **In English:** healthCare is a personal daily tracker for Android built with .NET MAUI. It keeps two areas side by side, a daily journal (mood, energy, sleep, habits, notes) and a health log (blood pressure, medication, weight and other measurements), on one shared data model. It deliberately never judges the values you enter: no colors, no high/low labels, no warnings. All data stays on the device in a local SQLite database. The business logic lives in a platform-independent core library covered by 241 unit tests that run on every push.

<p align="center">
  <img src="docs/ekranlar/bugun-gunluk.png" width="200" alt="Bugün ekranı, Günlük alanı">
  <img src="docs/ekranlar/bugun-saglik.png" width="200" alt="Bugün ekranı, Sağlık alanı">
  <img src="docs/ekranlar/grafik-tansiyon.png" width="200" alt="Tansiyon grafiği">
  <img src="docs/ekranlar/gun-detayi.png" width="200" alt="Gün detayı">
</p>

## Özellikler

- **İki alan, tek ekran:** Bugün ekranında Günlük ve Sağlık arasında tek dokunuşla geçilir. Her alanda en fazla 7 takip kalemi bulunur.
- **Farklı ölçüm tipleri:** puan (1-5), emoji, süre (tekerlekle), sayı (birimli, ondalıklı), liste, Var/Yok, yazı/not, tansiyon (büyük/küçük) ve ilaç (Alındı/Alınmadı).
- **Saatli kayıt:** Her kayıt saatiyle tutulur. "Günde bir" kalemlerde aynı gün değer değiştirilirse kayıt güncellenir ve bu işaretlenir; "olay" kalemlerine gün içinde istediğin kadar kayıt girilir.
- **Hazır kalemler:** Sağlık için Tansiyon, Kan şekeri, Kilo, İlaç, Nabız, Baş ağrısı, Sigara ve Alkol; Günlük için Su, Egzersiz, Kitap okuma ve Stres. İstersen kendi kalemini tip, birim ve simgesiyle oluşturursun.
- **Geçmiş ve gün detayı:** Geçmiş günlerin listesi, her günün iki alanı birlikte gösteren akışı ve notlar sayfası. Geçmiş kayıtlar düzeltilebilir.
- **Grafik:** Her kalemin son 7 ya da 30 günü. Kayıtsız günlerde çizgi kopar, değer varmış gibi gösterilmez. Grafik ek paket kullanmadan MAUI'nin `GraphicsView` bileşeniyle çizilir.
- **Kalem yönetimi:** Kalemler sürükle-bırak ile sıralanır. Kalemler silinmez, pasife çekilir; eski kayıtlar bozulmaz ve kalem istendiğinde kaldığı yerden yeniden açılır.
- **Gün değişimi:** Uygulama açıkken gece yarısı geçerse girilen değer bir önceki güne yazılmaz; ekran yeni güne geçer ve kullanıcıya bildirilir.

<p align="center">
  <img src="docs/ekranlar/grafik-enerji.png" width="200" alt="Enerji grafiği">
  <img src="docs/ekranlar/kalem-ekle.png" width="200" alt="Kalem ekle ekranı">
  <img src="docs/ekranlar/ayarlar.png" width="200" alt="Ayarlar ekranı">
</p>

## Teknik yapı

| Katman | Kullanılanlar |
|---|---|
| Arayüz | .NET MAUI 10 (Android), XAML, Shell, MVVM ([CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)) |
| İş kuralları | `HealthCare.Core`: platformdan bağımsız .NET 10 sınıf kitaplığı |
| Veri | SQLite ([sqlite-net-pcl](https://github.com/praeclarum/sqlite-net)), cihazda yerel dosya |
| Test | xUnit, 241 test, her gönderimde GitHub Actions'ta çalışır |

```
src/
  HealthCare/            MAUI uygulaması: sayfalar, ViewModel'ler, ortak görünümler
  HealthCare.Core/       Modeller, veri tabanı ve servisler (kalem, kayıt, grafik)
tests/
  HealthCare.Core.Tests/ Core katmanının birim testleri
```

Kurallar (günde bir kayıt, en fazla 7 kalem, aynı adla iki aktif kalem olmaması, geçmiş güne yeni kayıt eklenmemesi gibi) arayüzde değil `HealthCare.Core` servislerinde uygulanır. Bu yüzden testler emülatör gerektirmeden çalışır.

Veri modeli üç tablodan oluşur: takip kalemleri, liste seçenekleri ve kayıtlar. Her kayıt sayı, ikinci sayı (tansiyonun küçük değeri gibi) ve yazı alanlarından tipine uygun olanı kullanır. Böylece her ölçüm tipi için ayrı tablo gerekmez ve grafik sayısal alanlardan doğrudan çizilir.

Bugün ekranı gerçek bir telefonda ölçülerek hızlandırıldı. Her kart yalnızca kendi ölçüm tipinin girişini kurar, gizli parçalar ancak göründüklerinde oluşturulur ve kartlar listeye parça parça eklenir. Günlük/Sağlık geçişi 2-3 saniyeden 0,1-0,2 saniyeye indi.

## Kurulum

### Hazır APK

Son sürümün APK dosyası [Releases](https://github.com/EyuphanSimsek00/HealthCare-Saglik-Aliskanlik-Takip/releases) sayfasındadır. APK 64 bit ARM işlemciler (arm64) için derlenir; Android 5.0 ve üstü telefonlara, bilinmeyen kaynaklardan yüklemeye izin verilerek kurulabilir.

### Kaynaktan derleme

Gerekenler: .NET SDK 10.0.301 (`global.json`), .NET MAUI iş yükü ve Android SDK.

```bash
# Testler (emülatör gerekmez)
dotnet test tests/HealthCare.Core.Tests

# Bağlı cihazda ya da emülatörde çalıştırma
dotnet build src/HealthCare/HealthCare.csproj -t:Run -f net10.0-android
```

Gerçek bir ARM telefona kurarken `-p:RuntimeIdentifier=android-arm64` eklenmelidir.

## Yol haritası

Bu sürüm (`v0.1`) uygulamanın ilk tam prototipidir. İlk sürümde bilerek yer almayanlar: bildirimler, yedek alma, kalemler arası ilişki hesapları, haftalık özet ve iOS. Telefon ana ekranı için bir widget sonraki adımlar arasında.

## Lisans

[MIT](LICENSE) © Eyüphan Şimşek
