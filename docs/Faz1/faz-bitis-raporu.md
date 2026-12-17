# Faz 1 — Bitiş Raporu

Faz 1'in hedefi, üstüne servis eklenebilecek bir mühendislik hattı kurmaktı: her değişikliğin
derlendiği, test edildiği, ölçüldüğü ve kırıksa main'e giremediği bir zemin.

Bu rapor, fazda ne yapıldığını, hangi kararların neden alındığını, iş sırasında neyin ortaya
çıktığını ve neyin bilinçli olarak yapılmadığını tek yerde tutar. Fazda ayrı ADR yazılmadığı
için, alınan kararların repoda kalan kaydı budur.

## 1. Sonuç

Faz boyunca bir kısıt sabit tutuldu: **çalışan servislerin kodu açılmadı ve yeni test
yazılmadı.** Dokunulan her şey build ve CI yüzeyidir. Test eksiklerinin kapatılması bilinçli
olarak sonraki bir faza bırakıldı.

| # | Planlanan madde | Durum |
| --- | --- | --- |
| 1 | CI pipeline | Tam |
| 2 | Test piramidinin iskeleti | **Kısmi** — mimari testler yapılmadı |
| 3 | Kalite kapısı | **Kısmi** — coverage kapısı var, statik analiz yok; kapının niteliği değişti |
| 4 | Image registry | Tam |
| 5 | Branch ve commit disiplini | Tam |

Üçü tam, ikisi kısmi. Kısmi olan ikisi kazara değil, aşağıda gerekçesiyle yazılı daraltmalardır.

## 2. Yapılanlar

**Pipeline.** Tek workflow, beş iş: üç build/test işi (.NET, Java, web), yedi image'lık bir
matris işi, ve diğer dördünün sonucunu toplayan tek bir kontrol işi. Her PR'da ve main'e
push'ta koşar. Toplam on bir kontrol, süre yaklaşık iki dakika.

**Solution dosyası.** Altı .NET projesi tek hedefte toplandı. Öncesinde `dotnet build`
derleyecek bir şey bulamıyordu; CI'ın alternatifi altı ayrı build adımıydı.

**Mevcut testler CI'da.** Yirmi sekiz test (yirmi dört birim, dört entegrasyon) her koşuda
çalışıyor. Entegrasyon testleri gerçek bir Kafka broker'ı kaldırıyor.

**Coverage ölçümü ve kapısı.** Hem .NET hem Java tarafında kapsama ölçülüyor ve bir gerileme
tabanı uygulanıyor. Ölçüm ayrı bir CI adımı değil; mevcut test komutlarının içinde çalışıyor,
bu sayede kapı yerelde de aynı komutla kapanıyor.

**Bağımlılık güvenliği kapısı.** Bilinen güvenlik açığı olan bir paket (NU1903) build'i
kırıyor.

**Image registry.** Yedi image GHCR'a yayınlanıyor, tag olarak commit sha kullanılıyor.
PR'da image derleniyor ama yayınlanmıyor.

**Dal ve commit disiplini.** Dal adı biçimi, conventional commit tipleri, PR şablonu ve
main'in korumaya alınması.

## 3. Alınan kararlar

### Pipeline

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Workflow sayısı | Tek workflow, çok iş | Servis başına workflow: zorunlu kontrol listesi dağılır |
| Path filtresi | **Yok** | Filtre: atlanan iş hiç status bildirmez ve branch korumasındaki zorunlu kontrolü süresiz bloke eder |
| Web test adımı | **Yok** | `ng test`: projede tek test dosyası yok, koşacak bir şey yok; adımı koymamak headless tarayıcı kurulumunu tamamen sildi |
| Java komutu | `verify` | `test`: image'ın çalışması için gereken paketleme adımını doğrulamaz |
| Eşzamanlılık | Önceki koşu iptal edilir | Hepsini koşturmak: aynı dala arka arkaya push'ta boşa runner |
| İzinler | Varsayılan salt okunur, yalnızca image işinde yazma | Geniş varsayılan: gereksiz yetki |
| Image aracı | Düz `docker` komutları | Hazır action: iki yeni bağımlılık ve sürüm tahmini; runner'da docker zaten var |

### Kalite kapısı

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Kapının niteliği | **Gerileme tabanı** | Hedef eşiği: bugünkü oranlarda ya her PR'ı kırar ya da anlamsız düşük kalır |
| Tabanın yeri | Proje dosyalarında (csproj / pom) | Workflow'da bayrak: yerelde sessiz bir kapı bırakır, "bende çalışıyordu" sınıfı sorun doğar |
| Tabanın kaynağı | **CI ölçümü** | Yerel ölçüm: iki ortam aynı sayıyı vermiyor, yerele göre konan taban CI'ı kırıyor |
| Tabanın payı | Ölçülen değerin bir iki puan altı | Birebir ölçülen değer: test edilmeyen tek satırda bile kırar, bu gerileme değil araç zinciri gürültüsü yakalar |
| Ölçülen metrik | Kapı yalnızca satırda | Satır + dal ayrı tabanlar: tek eşik değeri üzerinden yürüdüğü için karşılığı olmayan karmaşıklık |
| Ölçüm aracı (.NET) | Build'e takılan sürüm | Test çalıştırıcısına takılan sürüm: eşik uygulamıyor, build'i kıramıyor |

### Registry

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Registry | GHCR | Docker Hub: ayrı hesap ve kota; GHCR repoyla aynı yerde, ek kimlik bilgisi gerekmiyor |
| Tag | **Commit sha** | Semver: elle sürüm kararı gerektirir, bugün karşılığı yok. `latest`: hangi commit olduğu kaybolur |
| PR davranışı | Build var, **push yok** | Her PR'da push: registry kullanılmayan image'larla dolar |
| Sıra | Testler geçmeden image işi başlamaz | Paralel: testleri kırık bir commit'ten image yayınlanır |
| Hata davranışı | Bir image kırılsa diğerleri koşmaya devam eder | Varsayılan: bozuk tek bir Dockerfile diğer altısının durumunu gizler |

### Dal ve commit disiplini

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Zorunlu kontrol | **Tek, sabit isimli toplayıcı kontrol** | Matris işlerini tek tek zorunlu kılmak: isimleri matris tanımına gömülü; matris değişince o isim hiç bildirilmez ve her PR süresiz bloke olur |
| Toplayıcının çalışma koşulu | Bağımlılıklar kırıksa da çalışır ve sonucu denetler | Yalnızca bağımlılıklara bağlamak: kırıkta iş *atlanmış* sayılır, GitHub atlanmış zorunlu kontrolü *geçmiş* kabul eder — kapı tam gerektiği anda açılır |
| Onay sayısı | **0** | Onay zorunluluğu: tek kişilik depoda kendi PR'ını onaylayamaz, her şey kilitlenir. Zorunlu olan insan onayı değil, yeşil CI |
| Yöneticiye uygulama | **Evet** | Hariç tutmak: kural var ama sahibi bağlamıyor |
| Dalın güncelliği | Zorunlu | Serbest: bayat dal main'e körlemesine girer |

## 4. Yol boyunca çıkan bulgular

Bunlar planlanmış işler değildi; ölçüm kurulurken ortaya çıktı.

| Bulgu | Ne yapıldı |
| --- | --- |
| İki serviste yüksek önemli iki güvenlik açığı bulunan bir paket, transitif bağımlılık olarak geliyordu | Açığı getiren paket bir yama sürümü yükseltildi. Açık pin yerine yükseltme seçildi: pin, projenin kullanmadığı bir paketi doğrudan bağımlılık listesine sokar ve ileride sessizce kısıtlayıcı olur |
| .NET'te kullanılan coverage aracının test çalıştırıcısına takılan sürümü **eşik uygulamıyor** — imkansız bir eşikle bile build geçiyor | Build'e takılan sürüme geçildi. Bu ölçülmeseydi, çalışmayan bir kapıyla yola devam edilecekti |
| Coverage raporu, proje köküne yazıldığı için depoya sızıyordu | Sürüm takibi dışına alındı |
| Yerel ölçüm ile CI ölçümü **aynı sayıyı vermiyor** (Java tarafında yaklaşık iki puan fark) | Taban artık CI ölçümünden alınıyor. En olası sebep, çalıştırma ortamındaki JDK yamasının farklı bytecode üretmesi |
| Dört entegrasyon testi coverage'a **tek satır eklemiyor** — testler çıkarıldığında oran değişmiyor | Kayda geçirildi. Oranın testin değerini ölçmediğinin somut kanıtı: bu testler gerçek broker'a karşı tel formatını doğruluyor, coverage bunu göremiyor |
| İki coverage tabanı da bıçak sırtındaydı; test edilmeyen tek bir satır kapıyı kıracaktı | Tabana pay verildi |
| Yedi image CI süresine yalnızca yirmi altı saniye ekledi | Beklenti birkaç dakikaydı; layer cache'e gerek görülmedi |

Bu bulguların ilk üçü, "solution dosyası oluştur" ve "coverage ölç" gibi sıradan adımların yan
ürünüdür. Fazın beklenmedik getirisi budur: sistemi ölçülebilir hale getirmek, ölçmeden
görülemeyecek şeyleri gösterdi.

## 5. Planlamada kaçırılan maddeler

Bu başlık, Faz 1 planlanırken gözden kaçan ve faz bittikten sonra fark edilen maddeler içindir.
Yapılmadılar; ne zaman yapılacakları da henüz kararlaştırılmadı.

Mühendislik hattı kategorisinde yazılı oldukları hâlde Faz 1'in madde listesine hiç girmemiş
üç iş:

| Madde | Durum |
| --- | --- |
| **Statik analiz** (SonarQube veya Qodana) | Yapılmadı |
| **Dependency bot** | Yapılmadı |
| **Image / SBOM güvenlik taraması** | Yapılmadı |

**Neden şimdi yapılmıyor:** üçü de bugün kazancından fazla sürtünme üretiyor. Statik analiz üç
ayrı dil için ayrı kurulum ve ayrı eşik kararı demek. Dependency bot, her bağımlılık için PR
açar; PR akışı bu fazda yeni kurulduğu için önce akışın kendisinin oturması gerekiyor. SBOM
taraması ise yayınlanan image'ların bir politikaya bağlanmasını gerektiriyor, o politika
henüz yok.

**Kısmen karşılanan tek parça:** bilinen güvenlik açığı olan bir bağımlılığın build'i kırması
bu fazda devreye girdi. Bu, dependency bot'un yerini tutmaz — bot bağımlılıkları *günceller*,
bu kapı yalnızca açıklı olanı *durdurur*, ve yeni bir açık yayınlandığında hiçbir şeye
dokunulmamışken bile build'i kırabilir.

**Karar:** ne zaman ekleneceği sonraya bırakıldı. Bu maddelerin bir faza yazılmamış olması,
borcun kaybolma biçimidir; bu başlık onları görünür tutmak için duruyor.

## 6. Bilinçli olarak yapılmayanlar

| Yapılmayan | Gerekçe |
| --- | --- |
| **Mimari testler** | Yeni test kodu yazmak demekti; fazın kısıtı bunu dışarıda bırakıyordu |
| **Beş bileşenin testleri** | Test borcu bilinçli olarak sonraki bir faza taşındı; bu fazın işi eksiği kapatmak değil, ölçülebilir ve görünür kılmaktı |
| **ADR yazımı** | Kural gereği her mimari karar bir ADR'dir; bu faz için bilinçli olarak uygulanmadı, kararların kaydı bu rapordur |
| **Dal kapsaması kapısı** | Ölçülüyor ve raporlanıyor, kapıya bağlanmadı |
| **Coverage özetinin PR gövdesine basılması** | Sayılar CI kayıtlarında zaten görünüyor; rapor üreten bir betiğin karşılığı yoktu |
| **Image layer cache** | Yedi build paralel koşuyor ve toplam maliyet düşük çıktı |
| **Commit mesajlarının otomatik denetimi** | Kural yazıldı; araç gerekirse sonra |
| **Geçmiş commit mesajlarının düzeltilmesi** | Kural bundan sonrası için geçerli |
| **Merge biçiminin kısıtlanması** | Bugün sorun üretmiyor |

## 7. Kapanış sayıları

| | |
| --- | --- |
| Commit | 5 |
| Değişen dosya | 10 |
| CI kontrolü | 11, süre yaklaşık 2 dakika |
| Test | 28 (24 birim + 4 entegrasyon) |
| **Testi olan bileşen** | **2 / 7** |
| Coverage — ingest-api | %74.19 satır, %84.21 dal (taban 73) |
| Coverage — stream | %56 satır (taban 0.54) |
| Yayınlanan image | 7, commit sha tag'li, erişimi kapalı |
| Bilinen güvenlik açığı | 0 |

## 8. Sonraki faza taşınan borç

1. **Beş bileşende hiç test yok.** Coverage kapısı oralarda sessizdir: o bileşenlere ne
   yazılırsa yazılsın hiçbir kural kırılmaz. Onları unutulmaktan koruyan tek şey, test
   durumunun yazılı tutulmasıdır.
2. **Mimari test yok.** Katman ihlalleri otomatik olarak yakalanmıyor.
3. **Statik analiz, dependency bot ve SBOM taraması yok** ve hiçbir faza yazılı değil.
4. **Yayınlanan image'ların erişimi kapalı.** Dağıtım aşamasında bu image'ları çeken tarafın
   kimlik doğrulaması gerekecek; bugün görünmeyen bir iş.
5. **Dockerfile'lar işi ikinci kez yapıyor.** Image derlenirken testler yeniden koşuyor ve
   kaynak yeniden derleniyor. Bugün maliyeti düşük, ama iş büyüdükçe artar.
6. **Entegrasyon testleri Docker erişilemediğinde atlanmıyor, hata veriyor.** Çalıştırma
   ortamında Docker takılırsa CI, kod yüzünden değil ortam yüzünden kırmızı olur.
7. **Doğrudan push'un gerçekten reddedildiği sınanmadı.** Koruma ayarı geri okunarak
   doğrulandı; davranışın kendisi ilk gerçek değişiklikte görülecek.

## 9. Çalışma kurallarından sapmalar

Fazda iki kural bilinçli olarak uygulanmadı:

- **Her mimari karar bir ADR'dir.** Faz 1 için ADR yazılmadı. Sonucu: kararların gerekçeleri
  yalnızca bu raporda durur. Günlük çalışma notları sürüm takibi dışında tutulduğu için,
  bu rapor yazılmasaydı fazın hiçbir gerekçesi depoda kalmayacaktı.
- **Faz içinde teknik borç bırakmama.** Test borcu bilinçli olarak faz sınırında taşındı.
  Kuralın kendisi bunu "yalnızca faz sınırında, bilinçli olarak" kaydıyla zaten izin veriyor;
  bilinçli sayılması için yazılı olması gerekiyordu, bu rapor o kaydı oluşturuyor.
