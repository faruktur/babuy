# Metrik Envanteri

Sistemde hangi metriğin var olduğunu, kimin ürettiğini, hangi soruyu cevapladığını ve kimin
kullandığını tutan tek kayıt. Yaşayan dokümandır: metrik eklendiğinde, kaldırıldığında veya
etiketi değiştiğinde aynı adımda güncellenir.

Tek dosyada tutulmasının sebebi, envanterden sorulan soruların çoğunun **bileşen üstü**
olması: "bu SLI'ın metriği var mı", "aynı şeyi iki bileşen farklı adla mı sayıyor",
"tüketicisi olmayan metrik hangisi". Bileşen başına ayrı dosya bu soruların her birini altı
dosya açmaya çevirir. Bileşen bölümleri burada başlık düzeyinde ayrılmıştır; bir bileşenin
listesi tek ekrana sığmaz hale gelirse bölme o zaman konuşulur.

---

## Kurallar

1. **Tüketicisi olmayan metrik envantere girmez.** Her satırın bir dashboard paneli, bir
   alarm kuralı veya bir SLI karşılığı olmalı. "İleride lazım olur" gerekçesi geçerli değil.
   Tek istisna: bilinçli olarak kabul edilmiş bir boşluk, tüketicisi olmadan da satır olarak
   durur; tüketici sütunu boş kalır ve bunun bilerek böyle olduğu satırın altında yazar.
2. **Araç kimliği asla etiket olmaz.** Etiket, değer sayısı sınırlı olan şeyler içindir:
   topic, servis, sonuç durumu. Araç bazlı soru veritabanının işidir; 20.000 aracın etiket
   olarak yazılması metrik deposunu bitirir.
3. **İsimlendirme OpenTelemetry semantic convention'a uyar.** Kendi ad uydurulmaz; karşılığı
   olan bir convention varsa o kullanılır.
4. **Birim ada yazılır.** Süre ölçen metrik saniye cinsindendir ve adının sonu süre ölçtüğünü
   söyler: convention'da karşılığı varsa `.duration`, yoksa `.delay`.
5. **Kod adı ile sorgu adı ayrıdır.** Kodda nokta ile yazılan ad, Prometheus tarafında alt
   çizgiye döner ve sayaçlara `_total` eki gelir. Envanter kod adını yazar; sorgu adı bu
   kuraldan türetilir.

## Sinyal sözlüğü

Metrikler üç farklı soruya hizmet eder; bunlar ayrı metrik kümeleri değil, aynı kümeye
bakılan üç açıdır. Bir metrik birden fazla sinyal taşıyabilir.

| Sinyal | Cevapladığı soru |
| --- | --- |
| `durum` | Bileşen ayakta ve iş yapıyor mu? |
| `akış` | Veri uçtan uca ilerliyor mu, geride kalan veya düşen var mı? |
| `kaynak` | Bileşen kaynak sınırına yaklaşıyor mu? |
| `SLI` | Kullanıcıya verilen sözün ölçülen karşılığı. |

## Süre sözlüğü

Sistemde birbirine karışan dört ayrı süre var. Metrik adları ve hedefler bu ayrıma göre
okunur.

| Süre | Nereden nereye | Ne anlatır |
| --- | --- | --- |
| **cihaz gecikmesi** | `measurementTime` → `ingestionTime` | Cihazın ölçüm anı ile isteğin sunucuya varışı arası. Cihaz saatine ve şebekeye bağlıdır; saat kayması doğrudan buraya yansır. Performans değil, **veri kalitesi** göstergesidir. |
| **canlı yol gecikmesi** | `ingestionTime` → arayüze ulaşma | NFR-3'ün ölçtüğü süre. Hedefi gereksinim dokümanı tanımlar. |
| **saklama gecikmesi** | `ingestionTime` → veritabanına yazılma | Depolama kolunun gecikmesi. Arayüzün gördüğü süreyle ilgisi yoktur; NFR-3'ün parçası değildir. |
| **yayım penceresi** | biriktirme başlangıcı → gönderim | Konum güncellemelerinin istemci isteğiyle toplu gönderilmesinden doğan, bilinçli bekleme. Canlı yol gecikmesinin içindedir. |

`ingestionTime`, ingest servisinin isteği aldığı andır ve sunucu saatinden okunur.

### Canlı yolun sınırları

NFR-3'ün ölçüldüğü yol **veritabanından geçmez**: canlı veri servisi Kafka'yı doğrudan
dinler, depolama ayrı bir koldur.

```
istek → gateway → ingest → Kafka → canlı veri servisi → WebSocket → tarayıcı
                             └→ depolama kolu (bu yolun dışında)
```

- **Başlangıç:** `ingestionTime`. Kafka kaydının kendi zaman damgası bu anı zaten taşıyor;
  mesaj biçimini değiştirmeye gerek yok.
- **Bitiş:** mesajın istemci soketine yazıldığı an.
- **Kapsam dışı:** soketten sonraki tarayıcı render'ı. Yerel bir adım olduğu ve hedef
  bütçenin yanında milisaniye mertebesinde kaldığı için ölçülmüyor; ölçmek tarayıcı tarafında
  ayrı bir ölçüm altyapısı gerektirir.
- **Konum ile alarm aynı değildir:** alarm geldiği anda gönderilir, konum ise istemcinin
  istediği yayım penceresi kadar biriktirilir. Varsayılan pencere 1 saniye, taban 100
  milisaniye. Konumun gecikmesi tasarımı gereği alarmdan yüksektir ve bu farkın kaynağı
  arıza değil, bilinçli bir tasarım kararıdır.
- **Biriktirme sırasında eskiyen konum düşürülür:** aynı araç için pencere içinde ikinci bir
  ölçüm gelirse birincinin yerine geçer ve birinci hiç gönderilmez. Gecikme histogramı
  yalnızca gerçekten gönderilen mesajları görür; düşenler ölçümün dışında kalır. Bu yüzden
  düşen konum sayacı olmadan gecikme metriği tek başına yanıltıcıdır: yük arttıkça daha çok
  mesaj düşer, geriye kalanlar daha taze olur ve metrik **sistem bozulurken iyileşir**.

### Ölçümün iki kaynağı

| Kaynak | Ne ölçer | Rolü |
| --- | --- | --- |
| Canlı veri servisindeki histogram | `ingestionTime` → mesajın sokete yazıldığı an | **Sürekli ölçüm.** Yayım penceresi, kanal bekleyişi ve soket yazımı dahil. İki ayrı sürecin saatini çıkardığı için tek makinede güvenilir, dağıtık kurulumda saat senkronuna bağlıdır. |
| Canary bileşeni | isteği atma → WebSocket'ten alma | **Doğrulama.** Tek saat kullanır, servis içi ölçümün doğru söyleyip söylemediğini bağımsız olarak gösterir. |

Ölçüm noktası soket yazımıdır, Kafka'dan okuma anı değil. Okuma anında ölçmek daha ucuz olurdu
ama yayım penceresini ve yavaş istemciden doğan bekleyişi kapsam dışı bırakırdı; istemciye
giden kuyruk sınırsız olduğu için yavaş istemcide mesaj kuyrukta bekler ve okuma anındaki
ölçüm bunu hiç görmez.

Ölçüm soket noktasına taşındığı için `ingestionTime`, Kafka'dan okunan kayıttan alınıp abone
katmanına kadar taşınmalı. Taşınan alan istemciye gönderilen gövdeye girmez; serileştirme
dışında tutulur, yani arayüzün gördüğü mesaj biçimi değişmez.

## Durum sözlüğü

| Durum | Anlamı |
| --- | --- |
| `var` | Üretiliyor ve Grafana'da görülebiliyor. |
| `eksik` | Olması gerektiğine karar verildi, henüz üretilmiyor. |
| `öneri` | Önerildi, kararı verilmedi. |

---

## api-gateway

Her isteğin ilk durağı. Kullanıcının gördüğü süre burada başlar.

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| `http.server.request.duration` | histogram | route, status code | durum, akış, SLI | var | istek oranı, hata oranı, p99 paneli |
| .NET runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |

## ingest-api

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| `http.server.request.duration` | histogram | route, status code | durum, akış, SLI | var | istek oranı, hata oranı, p95 paneli |
| `measurements.published` | sayaç | topic | akış | var | Kafka'ya yazılan mesaj paneli |
| `measurements.device.delay` | histogram | — | veri kalitesi | var | — |
| .NET runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |

Geçersiz ölçümün oranı için ayrı metrik gerekmiyor: `measurements.published` zaten geçerli ve
geçersiz topic'i `topic` etiketiyle ayırıyor, oran bu etiketten türetiliyor.

Cihaz gecikmesinin yeri burası: `measurementTime` ile `ingestionTime` yalnızca bu serviste
aynı anda biliniyor. Tüketici sütunu bilerek boş — kabul edilmiş bir boşluk olarak sayılıyor,
panel veya alarm karşılığı henüz yok. Performans değil veri kalitesi göstergesi olduğu için
sinyali de ayrı.

## measurement-consumer

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| `measurements.stored` | sayaç | — | akış | var | DB'ye yazılan ölçüm paneli |
| Saklama gecikmesi | histogram | — | akış | öneri | depolama kolu gecikme paneli |
| Yinelenen kayıt | sayaç | — | akış | öneri | yinelenen kayıt paneli |
| `db.client.operation.duration` | histogram | işlem, sonuç | akış, kaynak | öneri | DB yazma süresi paneli |
| .NET runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |

Mevcut sayaç yalnızca gerçekten yazılan satırı sayıyor; anahtarın geri çevirdiği yinelenen
kayıt hiçbir yerde görünmüyor. Buradaki gecikme **saklama gecikmesidir**: depolama kolunun
sağlığını gösterir, NFR-3'ün ölçtüğü süre değildir.

## alarm-stream

Metrikler OTel Java agent ile, uygulama koduna dokunulmadan dışarı çıkıyor. Agent hem JVM'in
kendi sayaçlarını hem de Kafka istemcisinin metrik kaydını okuyor; Kafka Streams'in sayıları
(işlenen kayıt oranı, commit süresi, task durumu) o kayıtta duruyor.

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| JVM runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |
| Kafka istemci metrikleri | gauge/sayaç | topic, client | akış | var | stream işleme paneli |
| Üretilen alarm sayısı | sayaç | kural | akış | öneri | alarm üretim paneli |
| Rebalance sayısı | sayaç | — | durum | öneri | stream kararsızlık alarmı |

Agent'ın Kafka Streams'e özgü metriklerin tamamını kapsayıp kapsamadığı çalışan sistemde
doğrulanmalı; JVM metrikleri kesin, Streams tarafı agent'ın istemci köprüsüne bağlı.

## alarm-consumer

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| `alarms.stored` | sayaç | — | akış | var | DB'ye yazılan alarm paneli |
| `db.client.operation.duration` | histogram | işlem, sonuç | akış, kaynak | öneri | DB yazma süresi paneli |
| .NET runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |

## live-data

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| `http.server.request.duration` | histogram | route, status code | durum | var | — |
| `live.path.delay` | histogram | feed | akış, SLI | var | NFR-3 paneli, gecikme alarmı |
| `live.positions.dropped` | sayaç | — | akış | var | düşen konum paneli |
| Açık bağlantı sayısı | gauge | — | durum, akış | öneri | canlı bağlantı paneli |
| Arayüze gönderilen mesaj | sayaç | tür | akış, SLI | öneri | uçtan uca akış paneli |
| .NET runtime metrikleri | gauge/sayaç | — | durum, kaynak | var | bileşen sustu alarmı |

WebSocket bağlantısı HTTP istek histogramında tek bir uzun istek olarak görünür; arayüze
akan veri bu metrikten okunamaz.

Canlı yol gecikmesi Kafka kaydının zaman damgasından hesaplanır; ingest tarafında ek alan
veya başlık gerekmez, mesaj biçimi değişmez. Konum ve alarm yollarının gecikmesi tasarım
gereği farklı olduğu için akış türü etiketi zorunludur; tek histogramda birleştirilirse
yayım penceresi alarm gecikmesini de yüksek gösterir.

Düşen konum sayacı gecikme histogramının eşlikçisidir, süsü değil: gecikme yalnızca gönderilen
mesajları ölçtüğü için, düşenler sayılmazsa iki metrik birlikte sistemin bozulduğunu değil
iyileştiğini gösterir. Veritabanından okunan ilk durum mesajlarının `ingestionTime`'ı yoktur
ve gecikme ölçümünün dışında kalır.

## Altyapı

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| Consumer lag | gauge | grup, topic, partition | akış | var | lag paneli ve lag alarmı |
| Topic'e yazma/okuma oranı | sayaç | topic | akış | öneri | akış paneli |
| Veritabanı bağlantı ve disk durumu | gauge | — | kaynak | öneri | kaynak paneli |

Consumer lag, akış sağlığının tek en önemli göstergesi: pipeline'ın geride kalıp kalmadığı
başka hiçbir metrikten anlaşılmıyor. Sistemde Prometheus'un scrape ettiği tek kaynak bu;
geri kalan her şey push ediyor.

---

## Canary

Faz planının yedinci adımında gelen bileşen. Tek saat kullandığı için NFR-3'ün asıl ölçüm
kaynağıdır.

| Metrik | Tip | Etiketler | Sinyal | Durum | Tüketici |
| --- | --- | --- | --- | --- | --- |
| Uçtan uca gecikme | histogram | akış türü | akış, SLI | öneri | NFR-3 SLI'ı |
| Doğrulama sonucu | sayaç | sonuç | durum, akış | öneri | akış koptu alarmı |

---

## Açık sorular

- Düşen konum sayacı araç bazında ayrıştırılmadan yeterli mi? Hangi aracın konumunun düştüğü
  etiketle sorulamaz; kardinalite kuralı buna izin vermiyor.
- Saklama gecikmesi ve DB işlem süresi bu fazda mı ölçülecek, yoksa dashboard kurulduktan
  sonraki tura mı kalacak?
- Java agent'ın Kafka Streams metriklerini ne kadar kapsadığı çalışan sistemde görülmeden
  stream paneli tasarlanamaz.

Karara bağlananlar: yaşam sinyali runtime instrumentation ile üretiliyor. Metrik toplama push
ve scrape birlikte yürüyor; scrape edilen tek kaynak broker. Canlı yol gecikmesi soket
yazımında ölçülüyor. Cihaz gecikmesi kabul edilmiş boşluk olarak envanterde, tüketicisiz
duruyor.
