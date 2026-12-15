# ROV Motor Test

İki itici motorlu bir ROV için Windows üzerinde çalışan masaüstü motor sağlık ve yön test uygulaması. Uygulama; donanımsız bir **simülasyon** aracıyla veya MAVLink üzerinden gerçek bir otopilot/yardımcı bilgisayarla (**Ethernet UDP/TCP ya da seri port**) haberleşebilir. Motorlara rampalı komut verir, telemetriyi canlı izler, güvenlik limitlerini denetler ve otomatik test sonunda ayrıntılı Türkçe bir **PASS/FAIL** raporu üretir.

> **GÜVENLİK UYARISI:** İlk denemeleri mutlaka **pervaneler sökülmüş** ve motorlar güvenli biçimde sabitlenmişken yapın. Gerçek araçta ani dönüş, yüksek akım, ısınma veya beklenmeyen yönde hareket riski vardır. Acil durumda `Space` tuşuna basın veya **ACİL DURDUR** düğmesini kullanın. Bu uygulama otopilotun kendi güvenlik/failsafe ayarlarının yerine geçmez.

## İçindekiler

- [Özellikler](#özellikler)
- [Gereksinimler ve kurulum](#gereksinimler-ve-kurulum)
- [Hızlı başlangıç](#hızlı-başlangıç)
- [Arayüz ve temel kullanım](#arayüz-ve-temel-kullanım)
- [Simülasyon modu](#simülasyon-modu)
- [Gerçek araç bağlantısı](#gerçek-araç-bağlantısı)
- [Komut yöntemleri](#komut-yöntemleri)
- [Motor eşleme](#motor-eşleme)
- [Güvenlik, limitler ve acil durdurma](#güvenlik-limitler-ve-acil-durdurma)
- [Otomatik test](#otomatik-test)
- [Sağlık değerlendirmesi ve rapor](#sağlık-değerlendirmesi-ve-rapor)
- [Ayarlar](#ayarlar)
- [Log ve rapor dosyaları](#log-ve-rapor-dosyaları)
- [Proje yapısı](#proje-yapısı)
- [Sorun giderme](#sorun-giderme)
- [Bilinen sınırlamalar](#bilinen-sınırlamalar)

## Özellikler

- Simülasyon aracı ve gerçek MAVLink bağlantısı (Ethernet UDP, Ethernet TCP, seri port).
- UDP `0.0.0.0` otomatik dinleme: araçtan gelen ilk paketle hedef uç noktayı öğrenme.
- Manuel komutlar: seçili motoru kademeli ileri/geri sürme, rampalı nötre alma.
- Otomatik test profili: ileri/geri adımları, nötr beklemeleri, hazır şablonlar ve kapsam seçimi (Motor 1 / Motor 2 / iki motor).
- MAVLink telemetrisi: PWM, RPM, motor akımı, batarya/paket akımı, voltaj, heartbeat ve `COMMAND_ACK`/`STATUSTEXT` izleme.
- PWM/RPM/akım/voltaj/uyuşma/stall/ters yön değerlendirmesi ve olası arıza nedenleri.
- Acil durdurma: nötr komut + RC serbest bırakma + disarm, ardından güvenlik kilidi.
- CSV olay/komut/telemetri kaydı, canlı grafik ve olay günlüğü.
- Kopyalanabilir/kaydedilebilir ayrıntılı test raporu.
- Ayarların JSON olarak saklanması ve bozuk ayar dosyasının otomatik yedeklenmesi.

## Gereksinimler ve kurulum

- Windows 10/11 (uygulama WinForms olduğundan Windows gerekir).
- .NET 8 SDK veya `net8.0` hedefleyebilen daha yeni bir .NET SDK.
- Gerçek bağlantı için MAVLink yayınlayan bir otopilot ve/veya MAVLink yönlendirici (companion bilgisayar, Jetson, MAVProxy, mavlink-router vb.).
- Seri bağlantı için uygun COM sürücüsü ve port erişimi.

Depoyu açtıktan sonra kök klasörde:

```powershell
dotnet restore RovMotorTest.slnx
dotnet build RovMotorTest.slnx
dotnet test RovMotorTest.slnx --nologo -v minimal
```

Uygulamayı çalıştırmak için:

```powershell
dotnet run --project src\RovMotorTest.App\RovMotorTest.App.csproj
```

Yayınlanabilir çıktı almak için (makinede .NET 8 Desktop Runtime gerekir):

```powershell
dotnet publish src\RovMotorTest.App\RovMotorTest.App.csproj -c Release -r win-x64 --self-contained false
```

## Hızlı başlangıç

1. Uygulamayı açın. Üstteki **SİMÜLASYON** düğmesi varsayılan olarak seçilidir.
2. **BAĞLAN** düğmesine basın. Durum **BAĞLI** olana kadar bekleyin.
3. İlk hareket komutunda bir kez gösterilen güvenlik onayını okuyup onaylayın.
4. Manuel deneme için `1`/`2` ile motor seçin, `W`/`S` (veya `↑`/`↓`) ile hedefi %10 değiştirin, `N` ile nötre alın.
5. Otomatik test için kapsamı seçip **TESTİ BAŞLAT** düğmesine basın. Test bitince rapor otomatik açılır.
6. Gerçek araçla çalışmadan önce **SİMÜLASYON** seçimini kaldırın, **AYARLAR** bölümünden bağlantı ve motor eşlemesini doğrulayın, ardından **BAĞLAN** deyin.

## Arayüz ve temel kullanım

### Üst çubuk

- **SİMÜLASYON:** Açıkken donanım yerine simülasyon aracı kullanılır. Bağlantı kurulduktan sonra değiştirilemez; önce bağlantıyı kesin.
- **AYARLAR:** Bağlantı, komut yöntemi, motor eşlemesi, güvenlik limitleri, otomatik test profili ve sağlık eşiklerini düzenler.
- **BAĞLAN / BAĞLANTIYI KES:** Seçili modda bağlantıyı açar veya kapatır. Kapatırken motorlar aktifse acil durdurma uygulanır.
- **ACİL DURDUR:** Motorları nötre alır, RC override kullanılıyorsa RC kanallarını serbest bırakır ve aracı disarm eder.

### Motor panelleri ve kısayollar

Her motor panelinde anlık çıkış yüzdesi, hedef yüzde, yön göstergesi, PWM/RPM/akım/voltaj bilgisi ve **geri / nötr / ileri** düğmeleri bulunur. Panel düğmeleri hedefi %25 değiştirir.

| Tuş | İşlev |
|---|---|
| `Space` | Acil durdurma |
| `1` veya `NumPad 1` | Motor 1'i seç |
| `2` veya `NumPad 2` | Motor 2'yi seç |
| `W` veya `↑` | Seçili motoru %10 ileri |
| `S` veya `↓` | Seçili motoru %10 geri |
| `N` | Tüm motorları rampalı olarak nötre al |

Kısayollar bağlantı kurulduktan sonra etkindir. `↑`/`↓` tuşları açılır liste veya günlük listesi odaklıyken motor komutu üretmez.

### Orta ve sağ paneller

- **Grafik:** Son telemetri ve komut eğilimlerini gösterir.
- **Otomatik ROV Testi:** Kapsam seçimi, başlat/durdur, raporu aç, ilerleme çubuğu, adım etiketi ve son test durumu.
- **Olay Günlüğü:** Zaman, seviye ve mesaj sütunlarıyla olayları listeler. **DIŞA AKTAR** geçerli CSV dosyasını seçilen konuma kopyalar.

## Simülasyon modu

Simülasyon, 4S LiPo benzeri bir paket voltajı (yükte düşen), fırçasız motor ölü bandı, geri itişte daha düşük verim ve hidrodinamik atalet modeli kullanır. Telemetri yaklaşık 100 ms aralıkla üretilir. Gerçek araç gibi davranması için `FailsafeKomutMs` süresi boyunca komut gelmezse simülasyon aracı disarm olur ve çıkışları sıfırlar.

**SİMÜLASYON ARIZA TESTİ** kartından seçilen arıza, **ARIZAYI UYGULA** ile her iki motora veya seçili tek motora uygulanabilir:

| Arıza | Simülasyondaki etkisi |
|---|---|
| Yok | Arızayı kaldırır; önceki arıza temizlenir. |
| Stall (tıkanma) | Çıkış yeterliyken RPM sıfırlanır, akım yaklaşık 15 A seviyesine çıkar. |
| Akım aşımı | Çıkış yeterliyken akım, tanımlı maksimum akım limitinin üzerine çıkar. |
| Telemetri yok | Seçili motordan telemetri üretilmez. |
| Düşük voltaj | Çıkış yeterliyken voltaj, minimum voltaj limitinin altına düşürülür. |
| Ters dönüş yönü | Çıkış en az %10 iken hedef RPM işareti ters çevrilir; motor komutun tersi yönde döner. |

Arıza yalnızca simülasyonun fiziksel/telemetri modelini etkiler; komut gönderimini veya gerçek araç davranışını değiştirmez.

## Gerçek araç bağlantısı

Gerçek modda uygulama, `JetsonBaglantisi` sınıfı üzerinden MAVLink konuşur. Adına rağmen bağlantı yalnızca Jetson'a özel değildir: MAVLink2 mesajlarını ileten bir otopilot, companion bilgisayar, MAVLink yönlendirici veya köprü kullanılabilir.

Tipik kurulumlar:

- **Ethernet UDP:** Bilgisayar, araç ağındaki bir companion bilgisayara/MAVLink yönlendiriciye bağlanır. Yönlendirici MAVLink paketlerini bilgisayarın UDP yerel portuna iletir.
- **Ethernet TCP:** MAVLink TCP uç noktası (ör. `5760` portu) dinleyen bir hedefe doğrudan bağlanır.
- **Seri port:** Bilgisayar, otopilotun telemetri portuna USB-seri dönüştürücüyle bağlanır.

Uygulama yaklaşık 1 Hz GCS heartbeat gönderir, araç heartbeat'inden sistem/bileşen kimliğini öğrenir (ayarlarda hedef sistem/bileşen `0` ise otomatik), bağlantı kurulunca telemetri akış hızlarını ister ve bu isteği periyodik olarak yineler. İstenen akışlar: `SERVO_OUTPUT_RAW`, `SYS_STATUS`, `BATTERY_STATUS`, `ESC_STATUS`, `ESC_TELEMETRY_1_TO_4`, `ACTUATOR_OUTPUT_STATUS`.

### Bağlantı ayarları

| Ayar | Varsayılan | Açıklama |
|---|---|---|
| Bağlantı türü | UDP | UDP, TCP veya Seri. |
| IP / Alan adı | `192.168.2.2` | UDP/TCP hedefi. Alan adı (ör. `jetson.local`) kullanılabilir. |
| UDP hedef portu | `14550` | Gönderilecek MAVLink paketlerinin hedef UDP portu. |
| UDP yerel portu | `14550` | Dinlenecek yerel UDP portu. Yönlendirici paketleri bu porta göndermelidir. |
| TCP portu | `5760` | TCP hedef portu. |
| COM portu | `COM3` | Seri bağlantıda kullanılacak port. |
| Baud hızı | `57600` | Seri bağlantı hızı (1200-921600). |
| Hedef sistem / bileşen | `1` / `1` | `0` ise heartbeat'ten otomatik algılanır. |

**UDP otomatik dinleme:** Ayarlardaki **Otomatik dinle** düğmesi bağlantı türünü UDP yapar ve IP alanına `0.0.0.0` yazar. Bu modda uygulama yerel UDP portunu dinler ve araçtan gelen ilk MAVLink paketinin kaynak adresini/portunu hedef olarak öğrenir. Bilgisayarın ve aracın aynı ağda olması, güvenlik duvarının yerel UDP portuna gelen paketlere izin vermesi gerekir. Aynı yerel portu kullanan diğer yer istasyonu yazılımlarını kapatmanız önerilir.

Ayarlardaki **Ağ testi** düğmesi seçili bağlantı türüne göre yerel UDP portunun açılabilmesini, hedefin erişilebilirliğini veya seri portun açılabilmesini dener. Bu test MAVLink heartbeat alındığını garanti etmez; kesin bağlantı durumu üst çubuktaki **BAĞLI** göstergesidir.

### Önemli gerçek araç notları

- Uygulama aracı **otomatik arm etmez**. Otopilotun motor testi/çıkış komutlarını kabul etmesi için gerekli arm koşulları (veya motor testine özel izinler) otopilot tarafından sağlanmalıdır.
- `DO_MOTOR_TEST` ve RC override davranışı otopilot yazılımına ve sürümüne bağlıdır. Bazı otopilotlar `DO_MOTOR_TEST` komutundan sonra aracı disarm edebilir veya negatif yüzdeyi desteklemeyebilir.
- Motor testi ve RC override komutları, otopilotun RC failsafe / GCS failsafe ayarlarından etkilenebilir. İlk denemede düşük limitler ve kısa süreler kullanın.
- Bağlantı koptuğunda, heartbeat zaman aşımına uğradığında veya aktifken taze telemetri gelmediğinde uygulama acil durdurma uygular; ancak gerçek güvenlik son savunma hattı otopilotun kendi failsafe ayarlarıdır.

## Komut yöntemleri

Ayarlardaki **Komut yöntemi**, yüzde hedeflerinin MAVLink'e nasıl çevrileceğini belirler:

| Yöntem | Gönderilen mesaj | Yüzde dönüşümü | Notlar |
|---|---|---|---|
| `DO_MOTOR_TEST` (yüzde) | `COMMAND_LONG` / `MAV_CMD_DO_MOTOR_TEST` | Motor numarası `MavlinkMotorNo`, throttle tipi yüzde (`param2=0`), throttle `param3=yüzde`, timeout `0`, motor sayısı `1` | Yaygın ve varsayılan yöntem. Negatif yüzde desteği otopilite göre değişebilir. |
| `DO_MOTOR_TEST` (PWM) | `COMMAND_LONG` / `MAV_CMD_DO_MOTOR_TEST` | `param2=1`; PWM = `PwmNotrUs + (yüzde/100) * PwmAralikUs`, 800-2200 µs aralığına sıkıştırılır | Otopilotun PWM modunu desteklemesi gerekir. |
| `RC_CHANNELS_OVERRIDE` | `RC_CHANNELS_OVERRIDE` | Motorun `RcKanal` değerine göre ilgili kanala PWM yazılır; kullanılmayan kanallar `65535` bırakılır | Otopilot RC override kabul etmeli ve kanal eşlemesi doğru olmalıdır. Acil durdurmada `RC_CHANNELS_RELEASE` gönderilir. |

`COMMAND_ACK` yanıtları işlenir: `MAV_RESULT_ACCEPTED` ve `IN_PROGRESS` dışındaki sonuçlar hata olarak raporlanır. `DO_MOTOR_TEST` komutunun reddi, hareket/test sırasında acil durdurma nedenidir; diğer komutların reddi bilgi günlüğüne yazılır. ACK açıklamaları Türkçe gösterilir.

## Motor eşleme

Uygulama iki motoru destekler. Her motorun ayarlarda ayrı eşleme alanları vardır; hatalı eşleme yanlış motorun sürülmesine veya telemetri/raporun karışmasına yol açar.

| Motor | Varsayılan ad | MAVLink motor no | RC kanal | ESC indeksi | Aktüatör indeksi |
|---|---|---|---|---|---|
| Motor 1 | Sol | `1` | `1` | `0` | `0` |
| Motor 2 | Sağ | `2` | `2` | `1` | `1` |

- **MAVLink motor no:** `DO_MOTOR_TEST` komutundaki motor numarası. Otopilotun motor test numaralandırmasıyla eşleşmelidir.
- **RC kanal:** `RC_CHANNELS_OVERRIDE` yönteminde kullanılan 1-8 arası kanal.
- **ESC indeksi:** `ESC_STATUS` / `ESC_TELEMETRY_1_TO_4` içindeki RPM, akım ve ESC voltajı alanlarının seçiminde kullanılır.
- **Aktüatör indeksi:** `ACTUATOR_OUTPUT_STATUS` içindeki PWM çıkışının seçiminde kullanılır.

Motor kimlikleri benzersiz olmalıdır (iki farklı motor numarası, iki farklı RC kanalı). Geçersiz ayarlar kaydedilmeden önce doğrulanır.

## Güvenlik, limitler ve acil durdurma

### Komut zinciri

- Bağlantı yoksa, güvenlik kilidi aktifse veya otomatik test sürüyorsa manuel komutlar reddedilir.
- Hedef çıkış, `RampaHiziYuzdeSaniye` değerine göre kademeli değiştirilir. Varsayılan 25 %/s'dir; ani sıçramaları önler.
- Komutlar varsayılan olarak 10 Hz (`KomutGonderimHz`) gönderilir. Motorlar nötre gelince ve son gönderim aktifse bir kez nötr komutu gönderilir.
- İlk hareket veya test başlatma öncesinde kullanıcıdan oturum başına bir kez güvenlik onayı istenir.

### Acil durdurma

Acil durdurma şu yollarla tetiklenir:

- `Space` tuşu, **ACİL DURDUR** düğmesi veya otomatik test sırasında **TESTİ DURDUR**.
- Bağlantının kopması veya heartbeat zaman aşımı.
- Aktif motor için taze motor telemetrisinin `AktifTelemetriZamanAsimiMs` süresinden uzun süre gelmemesi.
- Kontrol döngüsü gecikmesinin `KontrolDongusuZamanAsimiMs` süresini aşması.
- Akımın `MaksAkimA` üzerinde veya voltajın `MinVoltajV`-`MaksVoltajV` dışında `LimitAsimSuresiMs` boyunca sürmesi.
- `DO_MOTOR_TEST` komutunun araç tarafından reddedilmesi veya komut gönderim hatası.

Acil durdurmada motor hedefleri ve çıkışları sıfırlanır, gerekirse RC override serbest bırakılır, `DISARM` komutu gönderilir ve `DurdurmaKilitSaniye` (varsayılan 10 sn) boyunca yeni manuel komut/test başlatma engellenir. Süre dolunca kilit otomatik olarak kalkar. Bağlantıyı kesmek de aktif hareket varsa acil durdurma uygular.

### Varsayılan güvenlik ve iletişim ayarları

| Ayar | Varsayılan | Açıklama |
|---|---|---|
| Rampa hızı | `25 %/sn` | Hedef çıkışın saniyedeki değişim sınırı. |
| Komut gönderim hızı | `10 Hz` | MAVLink komut gönderim sıklığı. |
| PWM nötr | `1500 µs` | Yüzde 0 karşılığı PWM. |
| PWM aralığı | `400 µs` | ±%100 için nötrden sapma; yüzde 100'de 1900 µs, -%100'de 1100 µs. |
| Maksimum akım | `30 A` | Motor akımı için acil durdurma limiti. |
| Minimum / maksimum voltaj | `10 V` / `30 V` | Voltaj limitleri. |
| Limit aşım süresi | `300 ms` | Akım/voltaj ihlalinin acil durdurma sayılması için gereken süre. |
| Failsafe komut süresi | `500 ms` | **Simülasyon** aracında komut kesilince disarm süresi. |
| Heartbeat zaman aşımı | `3000 ms` | Araç heartbeat'i kesilince bağlantı kopuk sayılır. |
| Aktif telemetri zaman aşımı | `1000 ms` | Aktif motordan taze telemetri beklentisi. |
| Yeniden bağlanma aralığı | `2000 ms` | Bağlantı koptuktan sonra yeniden deneme aralığı. |
| Acil durdurma kilidi | `10 sn` | Acil durdurmadan sonra komut kabul etmeme süresi. |
| Kontrol döngüsü zaman aşımı | `1500 ms` | Zamanlayıcı/UI döngüsü gecikme sınırı. |

## Otomatik test

**Otomatik ROV Testi** kartında **Motor 1**, **Motor 2** veya **İki motor** kapsamı seçilir. Test başlatıldığında tüm motorların nötr olduğu doğrulanır, seçilen kapsam için sağlık değerlendiricisi sıfırlanır ve ayarlardaki adım profili sırayla uygulanır. Adımlar arasında hedef yüzde rampalı olarak değişir.

Hazır profiller (Ayarlar > Otomatik ROV Test Profili):

| Şablon | Maksimum çıkış | Kullanım amacı |
|---|---|---|
| Kuru tezgah (%20) | ±%20 | Pervanesiz/kısa süreli yön ve kalkış kontrolü. |
| Standart ROV (%30) | ±%30 | Varsayılan tezgah/sığ tank testi. |
| Havuz yük (%75) | ±%75 | Su içi yük, kavitasyon, voltaj çökmesi ve akım dayanım kontrolü. |

Profil tablosunda hedef yüzde (`-100..100`) ve süre (`200..60000 ms`) düzenlenir; en fazla 50 adım tutulur. Yön değişiminden önce nötr (`%0`) adımı bırakılması önerilir. Sayı hücrelerine hem virgül hem nokta ondalık ayırıcıyla değer girilebilir (ör. `12,5` veya `12.5`).

Test tamamlandığında, acil durdurmayla kesildiğinde veya kullanıcı testi durdurduğunda rapor üretilir; tamamlanan testlerde rapor otomatik açılır. Otomatik test sırasında manuel motor komutları reddedilir ve ayarlar değiştirilemez.

## Sağlık değerlendirmesi ve rapor

Uygulama her örnekte motor telemetrisini ve o anki çıkış komutunu değerlendirir. **Taze olmayan telemetri** (aktif telemetri zaman aşımından eski) sağlık hesabına dahil edilmez; bu nedenle eski verilerin testi yanlışlıkla geçirmesi engellenir.

### Değerlendirme kuralları

- **Aktif komut:** `|komut| >= UyusmaMinKomutYuzde` (varsayılan %10) ve sıfırdan büyük.
- **PWM uyuşması:** Beklenen PWM = `PwmNotrUs + (komut/100) * PwmAralikUs`. Tolerans = `PwmAralikUs * UyusmaToleransiYuzde / 100` (varsayılan %15). Hatalı örnek oranı `UyusmaBasarisizlikOrani` değerini aşarsa uyuşmazlık nedeni eklenir; varsayılan başarısızlık oranı `0.25`, yani en az %75 uyuşma gerekir.
- **Stall:** Aktif komutta `|RPM| < StallRpmEsigi` (varsayılan 100 RPM) ve bu durum ardışık olarak `StallSuresiMs` (varsayılan 1500 ms) sürerse tespit edilir.
- **Ters yön:** Aktif komutta `|RPM| > StallRpmEsigi` ve RPM işareti komutun işaretinden farklıysa tespit edilir.
- **Akım/voltaj:** Maksimum akım `MaksAkimA` değerini veya voltaj izin verilen aralığın dışını aşarsa neden eklenir. Ayrıca voltaj düşüşü (gözlenen maksimum - minimum) raporlanır.
- **Nötr telemetri:** `|komut| < 1` iken alınan PWM/RPM örnekleri de istatistiklere ve PWM/RPM veri bayraklarına dahil edilir; ancak uyuşma ve stall değerlendirmesi aktif komut gerektirir. Nötr akım alanı, nötr bölgede gözlenen en yüksek akımı gösterir.
- **Telemetri yok / kullanılabilir veri yok:** Hiç motor telemetrisi gelmediyse "Telemetri yanıtı yok"; telemetri gelip PWM ve RPM yoksa "Kullanılabilir motor telemetrisi yok (PWM/RPM)" nedeni eklenir.

Varsayılan sağlık ayarları: uyuşma toleransı `%15`, minimum aktif komut `%10`, uyumsuzluk oranı `0.25`, stall RPM eşiği `100`, stall süresi `1500 ms`.

### Rapor içeriği

Her motor için rapor şunları içerir:

- PASS/FAIL durumu ve nedenler.
- Değerlendirme örnek sayısı ve telemetri örnek sayısı.
- PWM minimum / ortalama / maksimum değerleri.
- Aktif komutlarda beklenen ve ölçülen ortalama PWM, uyuşma yüzdesi ve hatalı örnek sayısı.
- Ortalama ve maksimum RPM, ters yön tespiti ve örnek sayısı.
- Stall tespiti, eşik, süre, düşük RPM örneği sayısı ve en uzun ardışık düşük RPM süresi.
- Ortalama/maksimum akım, limit ve nötr akım.
- Minimum/ortalama/maksimum voltaj, voltaj düşüşü ve izin verilen voltaj aralığı.
- Telemetri alınıp alınmadığı.
- **Olası arıza nedenleri:** Ters yön, stall, aşırı akım, voltaj sorunu, uyuşmazlık veya telemetri eksikliği için kontrol önerileri.

Rapor penceresinden metin panoya kopyalanabilir veya dosyaya kaydedilebilir.

### Telemetri kaynakları ve akım paylaşımı

- **PWM:** `SERVO_OUTPUT_RAW` (sıfır olmayan kanallar) ve/veya `ACTUATOR_OUTPUT_STATUS` üzerinden motor eşlemesindeki kanal/aktüatör indeksine göre alınır.
- **RPM, ESC voltajı, ESC akımı:** `ESC_STATUS` veya `ESC_TELEMETRY_1_TO_4` mesajlarından motorun `EscIndex` değerine göre alınır. Otopilot ESC telemetrisi yayınlamıyorsa RPM ve ESC akımı boş kalır.
- **Paket voltajı / akımı:** `SYS_STATUS` ve `BATTERY_STATUS` mesajlarından alınır. Motorun kendi ESC voltajı yoksa paket voltajı kullanılır.
- **Akım dağıtımı:** ESC akımları varsa korunur; eksik motor akımları için paket akımından bilinen ESC akımları toplamı düşülür ve kalan akım, motorların PWM nötrden sapma ağırlıklarına (`|PWM - PwmNotrUs|`) göre paylaştırılır. Tüm ağırlıklar sıfırsa eşit paylaşılır; kalan akım negatife düşmez. ESC akımı olmayan motorlarda bu değerler **tahmindir** ve özellikle PWM verisi yoksa anlamlı değildir.

## Ayarlar

Ayarlar penceresi beş karttan oluşur:

1. **Bağlantı (Ethernet / Seri):** Bağlantı türü, komut yöntemi, IP/alan adı, portlar, COM portu, baud, hedef sistem/bileşen, otomatik dinleme ve ağ testi.
2. **Motor Eşleme:** Motor adları, MAVLink motor numaraları, RC kanalları, ESC ve aktüatör indeksleri.
3. **Güvenlik ve Limitler:** Rampa, komut hızı, PWM değerleri, akım/voltaj limitleri, failsafe/zaman aşımı süreleri, kilit süresi.
4. **Otomatik ROV Test Profili:** Adım tablosu, adım ekle/sil, hazır şablonlar.
5. **Sağlık Değerlendirme:** Uyuşma toleransı, minimum aktif komut, uyumsuzluk oranı, stall RPM eşiği ve süresi.

**KAYDET** tıklanınca değerler doğrulanır; hata varsa kayıt yapılmaz ve hata özeti gösterilir. Geçerli ayarlar şu dosyaya yazılır:

```text
%AppData%\RovMotorTest\ayarlar.json
```

Dosya okunamaz veya bozuksa uygulama varsayılan ayarlarla açılır ve bozuk dosyayı `ayarlar.bozuk_yyyyMMdd_HHmmss.json` adıyla yedekler. Ayarlar kaydedilirken motor listesi, otomatik test adımları ve sağlık ayarları dahil tüm alanlar normalize edilir; `null` öğeler ve geçersiz aralıklar temizlenir.

## Log ve rapor dosyaları

Her uygulama oturumunda CSV günlük dosyası açılır:

```text
%AppData%\RovMotorTest\Logs\rov_yyyyMMdd_HHmmss.csv
```

Dosya noktalı virgülle ayrılmış UTF-8 (BOM'lu) biçimdedir. Sütunlar:

```text
Zaman;Tur;MotorNo;HedefYuzde;CikisYuzde;PwmUs;Rpm;AkimA;VoltajV;Mesaj
```

- `Tur`: `Bilgi`, `Uyari`, `Hata`, `Komut`, `Telemetri` gibi kayıt türü.
- Komut ve telemetri kayıtları ilgili alanlarla yazılır; olay kayıtlarında mesaj sütunu doludur.
- Günlük panelindeki **DIŞA AKTAR** düğmesi geçerli CSV dosyasını seçilen konuma kopyalar.
- Log dosyası açılamazsa uygulama çalışmaya devam eder; panelde "CSV dosyası açılamadı" görünür.

Test raporları otomatik olarak diske yazılmaz; rapor penceresindeki **Kaydet** ile istediğiniz konuma kaydedebilirsiniz.

## Proje yapısı

```text
RovMotorTest.slnx
src/
  RovMotorTest.Core/          # Servis, otomatik test profili, sağlık değerlendirici, ayarlar, modeller
  RovMotorTest.Infrastructure/# MAVLink codec/yükleri, JetsonBaglantisi, simülasyon, CSV log, ayar yöneticisi
  RovMotorTest.App/           # WinForms arayüzü, ayar ve rapor formları, özel kontroller
tests/
  RovMotorTest.Tests/         # xUnit birim testleri
```

- `Core` katmanı WinForms veya ağ/seri port bağımlılığı taşımaz; iş kuralları ve modeller burada test edilir.
- `Infrastructure` katmanı MAVLink çerçeveleme/ayrıştırma, taşıma (UDP/TCP/seri), simülasyon ve dosya G/Ç işlemlerini içerir.
- `App` yalnızca kullanıcı arayüzünü ve servis/araç bağlantısının yaşam döngüsünü yönetir.

## Sorun giderme

### Bağlantı kurulmuyor / "BEKLENİYOR" veya "KOPUK" kalıyor

- Araçtan heartbeat gelip gelmediğini kontrol edin. Uygulama `HeartbeatZamanAsimiMs` (varsayılan 3 sn) içinde heartbeat almazsa bağlantıyı kopuk sayar.
- UDP kullanıyorsanız hedef port ile yerel portu ve MAVLink yönlendiricinin paketleri hangi IP/porta gönderdiğini doğrulayın. `0.0.0.0` otomatik dinleme modunda araç en az bir paket gönderene kadar hedef bilinmez.
- Windows Güvenlik Duvarı'nın uygulamaya yerel UDP/TCP trafiği için izin verdiğinden emin olun. Aynı yerel portu kullanan diğer yer istasyonu yazılımlarını kapatın.
- TCP'de hedefte bir MAVLink TCP sunucusunun dinlediğini, seri bağlantıda doğru COM portu ve baud hızının seçildiğini kontrol edin.
- Ayarlardaki **Ağ testi** sonucunu ve olay günlüğündeki hata mesajlarını okuyun.

### "Telemetri yanıtı yok" veya "Kullanılabilir motor telemetrisi yok (PWM/RPM)"

- Otopilotun `SERVO_OUTPUT_RAW`, `ACTUATOR_OUTPUT_STATUS` veya ESC telemetrisi yayınladığından emin olun. Uygulama bağlantı kurulunca bu akışları istemeye çalışır; ancak otopilot/firmware bazı mesajları desteklemeyebilir.
- Motor eşlemesindeki **ESC indeksi** ve **aktüatör indeksi** değerlerinin gerçek çıkışlarla eşleştiğini kontrol edin.
- Aktif motor için telemetri `AktifTelemetriZamanAsimiMs` süresinden daha eskiyse acil durdurma tetiklenir ve sağlık hesabına alınmaz. Ağ gecikmesi yüksekse bu süreyi dikkatli biçimde artırın.
- RPM bilgisi yalnızca ESC telemetrisi varsa gelir. ESC telemetrisi yoksa rapor RPM için "Veri yok" gösterir ve dönüşü fiziksel olarak doğrulamanızı önerir.

### PWM uyuşmazlığı veya yanlış motor tepkisi

- `PwmNotrUs`, `PwmAralikUs` ve komut yöntemini gerçek otopilot çıkışlarınıza göre ayarlayın.
- Motorun `MAVLink motor no`, `RC kanal`, `ESC indeksi` ve `aktüatör indeksi` alanlarının doğru motoru işaret ettiğini doğrulayın.
- RC override kullanıyorsanız otopilotun RC override'ı kabul ettiğini, aracın uygun mod/arm durumunda olduğunu ve RC failsafe ayarlarının çıkışları kesmediğini kontrol edin.
- Otopilot `DO_MOTOR_TEST` komutunu reddediyorsa olay günlüğündeki `COMMAND_ACK` açıklamasına bakın; gerekirse farklı komut yöntemi deneyin.

### Motor ters yönde dönüyor

- Rapor "Ters dönüş yönü tespit edildi" diyorsa ESC faz bağlantılarından ikisini ters çevirin, pervaneyi uygun yöne monte edin veya RC/aktüatör kanal yönünü düzeltin.
- Simülasyonda bu tanıyı doğrulamak için **Ters dönüş yönü** arızasını uygulayıp otomatik testi çalıştırabilirsiniz; rapor FAIL vermeli ve olası nedenlerde ESC faz sırası/pervane yönü/kanal yönünü listelemelidir.

### Akım değerleri beklenmedik görünüyor

- ESC akım telemetrisi varsa motor akımı doğrudan ESC indeksinden okunur. Yoksa paket akımı PWM sapma ağırlığına göre paylaştırılır; bu bir tahmindir.
- Bilinen ESC akımlarının toplamı paket akımından büyükse kalan akım sıfır kabul edilir. Akım limiti aşımı `LimitAsimSuresiMs` boyunca sürerse acil durdurma uygulanır.

### Ayarlar kaydedilemiyor veya uygulama bozuk ayarla açılıyor

- Kaydetmede gösterilen doğrulama hatalarını düzeltin (geçersiz IP/port, iki motordan farklı eşleme, boş adım listesi vb.).
- Bozuk `ayarlar.json` otomatik olarak yedeklenir ve varsayılanlar kullanılır. Gerekirse `%AppData%\RovMotorTest\ayarlar.json` dosyasını silip uygulamayı yeniden başlatın.

### Log dosyası açılamıyor

- `%AppData%\RovMotorTest\Logs` klasörüne yazma izniniz olduğundan emin olun. Log dosyası açılamazsa uygulama çalışmaya devam eder, ancak CSV kaydı ve dışa aktarma kullanılamaz.

## Bilinen sınırlamalar

- Arayüz ve model yapısı iki motor içindir.
- Uygulama aracı arm etmez; yalnızca disarm/nötr/RC serbest bırakma ve test komutları gönderir.
- Negatif yüzdeyle geri itiş, `DO_MOTOR_TEST` yönteminde otopilot yazılımına bağlı olarak desteklenmeyebilir; simülasyon her iki yönü destekler.
- RPM, ESC akımı ve ESC voltajı ESC telemetrisi yoksa alınamaz. Paket akımından motor akımına geçiş PWM ağırlıklı bir tahmindir.
- `FailsafeKomutMs` yalnızca simülasyon aracında uygulanır; gerçek araçta otopilotun kendi failsafe davranışı geçerlidir.
- Sağlık değerlendirmesi, aktif komut eşiğinin altındaki (özellikle nötr) örneklerde uyuşma/stall hükümü vermez; bu örnekler yalnızca PWM/RPM/akım/voltaj istatistiklerine katkı sağlar.
- Bu depo fiziksel ROV/otopilot ile uçtan uca doğrulanmamıştır; gerçek donanım testleri sorumlu operatör tarafından güvenli koşullarda yapılmalıdır.
