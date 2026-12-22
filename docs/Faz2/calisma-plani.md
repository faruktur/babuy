# Faz 2 — Çalışma Planı

Faz hedefi: mimari kararların **ölçülerek** doğrulanabilir hale gelmesi. Faz sonunda
"sistem çalışıyor" cümlesi bir izlenim değil, bir sorgunun cevabı olmalı.

---

## Faza girerken mevcut durum

Faz 2'nin altyapısı kısmen Faz 0 ve Faz 1 sırasında kurulmuştu; faz sıfırdan başlamıyor.

| Hazır olan | Eksik olan |
| --- | --- |
| Prometheus, Loki, Grafana compose'da ayakta | Prometheus'ta hiçbir scrape hedefi yok; tüm metrikler OTLP ile push ediliyor |
| Dört .NET servisinde OTel metrik ve log kurulumu | `api-gateway` ve `alarm-stream` hiçbir metrik üretmiyor |
| Üç özel sayaç: yayınlanan, yazılan ölçüm ve yazılan alarm | Consumer lag, uçtan uca tazelik, bağlantı sayısı, DB yazma süresi yok |
| `ingest-api` için beş panelli dashboard | Diğer beş bileşen için panel yok |
| HTTP servislerinde `health/live` ve `health/ready` | İki consumer ve stream uygulamasında HTTP portu ve dolayısıyla health yok |
| Tekrarlanabilir cihaz simülasyon scripti | Yük testi aracı ve baseline sayısı yok |
| — | Hiçbir bileşende trace üretimi yok |
| — | Alarm kuralı yok |

NFR tablosunda performans hedefleri "Ölçülmedi" durumunda. Bu fazın asıl borcu budur.

---

## Adımlar

### Adım 1 — Metrik envanteri ve metrik boşluklarının kapatılması

**Neden:** Dashboard ve alarm, var olmayan metriğin üstüne kurulamaz. İki bileşen hiç veri
üretmiyor; akışın sağlığını gösteren göstergeler ise hiçbir bileşende yok.

**Kapsam:**
- Metrik envanterinin açılması: hangi metrik var, kim üretiyor, hangi sinyali taşıyor,
  tüketicisi ne. Envanter faz boyunca yaşayan doküman olarak güncellenir.
- Envanterin iki yarısı vardır: **taşıma** (her bileşen metrik gönderebiliyor mu) ve
  **içerik** (gönderilen metrik doğru soruyu cevaplıyor mu).
- Boşlukların kapatılması; kapsam envanterden çıkar, peşin tanımlamadan.

**Bitti sayılma ölçütü:** Altı bileşenin tamamından Grafana'da veri görünüyor ve envanterde
`eksik` durumunda satır kalmamış.

**Durum:** Tamam. Envanterde `eksik` satır kalmadı ve altı bileşenin tamamından Grafana'da
veri göründüğü çalışan sistemde doğrulandı. Java agent'ın Kafka Streams'e özgü metrikleri ne
kadar kapsadığı hâlâ açık; stream satırı bu yüzden JVM belleği ve broker'dan okunan lag ile
kuruldu.

**ADR:** Yaşam sinyalinin runtime instrumentation ile üretilmesi (push modelinde `up` metriği
yoktur), metrik toplamada push ve scrape'in birlikte yürütülmesi, etiket kardinalite kuralı,
canlı yol gecikmesinin ölçüm noktası.

**Not:** NFR-3'ün ölçtüğü yol veritabanından geçmiyor; canlı veri servisi Kafka'yı doğrudan
dinliyor, depolama ayrı bir kol. Bu fazda iki gecikme ayrı ayrı ölçülür ve birbirinin yerine
kullanılmaz.

### Adım 2 — Dashboard'lar

**Neden:** Metrik, bakılmadığı sürece disk maliyetidir.

**Kapsam:** Bileşen başına ayrı dosya yerine tek dashboard, bileşen başına bir satır (row).
Hedef her şeyi tek ekrana sığdırmak değil, **tek platformdan izleyebilmek**; tek dosyayla
başlamak bugün en ucuzu, ihtiyaç çıkarsa bölünür. Dashboard maliyeti düşük olduğu için bu
karar geri alınabilir.

**Panel listesinin kaynağı envanterdir.** Panel uydurulmaz: envanterin tüketici sütunu ne
diyorsa panel odur, ve yalnızca `var` durumundaki metrikler panel alır. Tüketicisi bilerek
boş bırakılmış metrik panel almaz.

**Bitti sayılma ölçütü:** Akışın tamamı tek satırdan okunabiliyor — giren istek, Kafka'ya
yazılan, işlenen, veritabanına yazılan, arayüze gönderilen — ve altı bileşenin tamamında veri
görünüyor.

**Zorunlu komşuluk:** Canlı yol gecikmesi ile düşen konum sayacı aynı satırda, yan yana durur.
Gecikme tek başına okunursa sistem veri düşürürken grafik iyileşmiş görünür.

**Yapılanlar:** Tek dashboard kuruldu: akış ve yaşam sinyali satırı açık, altı bileşen satırı
ile altyapı ve log satırları kapalı. Eski `ingest-api` dashboard'u kaldırıldı, panelleri yeni
dashboard'a taşındı; provisioning sağlayıcısının adı tek dashboard'u temsil etmeyecek şekilde
nötrleştirildi. Log paneli şimdilik tüm servisleri tek panelde gösteriyor — nasıl bölüneceği
kullanıldıktan sonra belli olacak, o yüzden bir kural olarak yazılmadı.

**Doğrulandı:** Paneller çalışan sistemde görüldü. Dayandıkları iki varsayım da doğru çıktı:
Prometheus OTLP ile gelen servis adını `job` etiketine çeviriyor ve runtime metrikleri beklenen
adlarla iniyor. Akış panellerinin veri göstermesi sisteme trafik basılmasına bağlı; durağan
sistemde boş görünmeleri arıza değil.

### Adım 3 — Alarm kuralları

**Neden:** Dashboard'a bakılmadığı an sistem gözetimsizdir.

**Kapsam:** Consumer lag, hata oranı, gecikme, akışın durması, bileşenin susması. Bildirim
hedefi bu fazın kapsamı dışında; kural Grafana üzerinde görünür durumda kalır.

**Kuralların yeri.** İki seçenek var ve ikisi de kuralı repoda kod olarak tutar. Prometheus
rule dosyası, kuralın durumunu Prometheus arayüzünde gösterir ve bildirim için Alertmanager'ı
yeni bir servis olarak getirir. Grafana'nın provisioned alert'leri ise kendi Alertmanager'ını
zaten içinde taşır ve alarm durumu panellerin yanında durur. Bu fazda bildirim hedefi
olmadığı için yeni servis getirmeyen ve tek platformdan izlemeyi bozmayan seçenek Grafana'dır.

**Alarmlar iki gruba ayrılır, çünkü baseline henüz yok.** Eşik sayısı uyduran alarm alarm
değildir; yük testi yapılmadan "hata oranı yüzde şunu geçerse" cümlesinin dayanağı olmaz.

*Grup A — eşik gerektirmeyen, bu adımda yazılacak kurallar.* İkili durum okurlar, sayı değil:

1. **Bileşen sustu** — bir servisin runtime metriği belirli süredir gelmiyor.
2. **Akış durdu** — ingest'e istek giriyor ama veritabanına satır yazılmıyor; iki metriğin
   oranı okunur, mutlak sayı değil.
3. **Lag büyüyor** — consumer lag'in mutlak değeri değil eğimi: sürekli artıyorsa pipeline
   geride kalıyordur ve bu baseline'sız da anlamlıdır.
4. **Sunucu hatası var** — 5xx sayısı sıfırdan büyük. Yüzde değil, varlık.
5. **Canlı yol gecikmesi** — tek eşikli kural, çünkü sayı bizden değil: gereksinim
   dokümanının verdiği rakam.

*Grup B — baseline bekleyen kurallar.* Yük testinden sonra sayı konacaklar: hata oranı
yüzdesi, gecikme bütçeleri, lag'in mutlak sınırı ve düşen konum oranı. Düşen konumun B'de
olmasının sebebi, yayım penceresi gereği durağan halde bile konum düşmesinin normal olması:
"sıfırdan büyükse alarm" kuralı sürekli çalar, eşiği ancak normalin ne olduğu ölçülünce konur.

**Bitti sayılma ölçütü:** Grup A kuralları Grafana'da provisioned olarak görünüyor ve bir
servis elle durdurulduğunda bileşen sustu kuralı tetikleniyor.

**ADR:** Kuralların yeri — Grafana alerting mi, Prometheus rule dosyası mı.

**Yapılanlar:** Grup A'nın beş kuralı Grafana provisioned alert olarak tek dosyada yazıldı.
Provisioning klasörünün tamamı zaten mount edildiği için compose değişmedi, yeni servis
eklenmedi. Yaşam sinyali kuralında beklenen bileşen listesi açıkça yazılı; her bileşen kendi
etiketini koruduğu için tek kural, sönen bileşen başına bir alarm üretiyor. Grup B'nin
kuralları yazılmadı ve faz kapanışında süresiz ertelendi: eşiklerin dayanacağı baseline, yük
testiyle birlikte ileri bir tarihe kaldı.

**Kısmen doğrulandı:** Beş kuralın Grafana tarafından yüklendiği çalışan sistemde görüldü ve
PromQL sözdizimleri `promtool` ile doğrulandı. Bir kuralın gerçekten tetiklendiği **görülmedi**:
bunun için bir bileşeni durdurmak veya akışı kesmek gerekiyordu, yapılmadı. Bildirim hedefi
olmadığı için tetiklenen kural zaten yalnızca arayüzde görünür.

### Adım 4 — Distributed tracing

**Neden:** Metrik "ne kadar yavaş" sorusunu, trace "nerede yavaş" sorusunu cevaplar.
Yük testinden önce gelmesinin sebebi budur: testin sonucu, darboğazın yerini de göstersin.

**Kapsam:** Zincirin tamamı — tarayıcıdan gateway'e, oradan ingest'e, Kafka üzerinden stream
ve consumer'lara, oradan arayüze. Bu adım sıfırdan kurulumdur: .NET servislerinde yalnızca
metrik kurulumu var, Java agent'ın trace çıkışı kapalı.

**Trace deposu.** Grafana ve Loki zaten ayakta. Aynı aileden bir depo, trace'lerin aynı
arayüzden okunmasını ve log ile trace'in birbirine bağlanmasını sağlar; ayrı bir trace
arayüzü ikinci bir izleme yüzeyi açar. Seçim ADR'de gerekçelenir.

**Asıl iş: bağlamın Kafka'dan geçmesi.** Zincirin kopacağı yer broker'dır. Java agent Kafka
istemcisini kendisi sarar ve trace başlığını hem yazar hem okur — o tarafta açılacak tek şey
trace çıkışıdır. .NET tarafında Kafka istemcisi başlık enjekte etmez; üretirken başlığın
yazılması, tüketirken okunup span'in ona bağlanması gerekir. Bu yapılmazsa elde uçtan uca tek
trace değil, birbirine bağlanmayan parçalar kalır — yani adım amacına ulaşmaz.

**Trace'in bittiği nokta.** Canlı yolun sonu bir WebSocket ve bağlantı, isteğin kendisinden
önce açılmış durumdadır; sokete yazma işlemi bu yüzden ingest isteğinin çocuğu olamaz. Mesaj
teslimi, ingest trace'ine bağlanan ama onun altında durmayan bir span olarak kurulur.

**Örnekleme.** Bugünkü hacimde her isteğin trace'ini üretmek sorun değil, yük testinde sorunun
kendisi olur: ölçüm aracı ölçtüğü sistemi yavaşlatır ve baseline'ı kirletir. Örnekleme oranı
bu adımda, yük testinden önce ayarlanır.

**Bitti sayılma ölçütü:** Simülatörden atılan tek bir isteğin trace'i tek parça görünüyor —
gateway, ingest, Kafka, stream, consumer ve canlı veri servisi aynı trace içinde.

**ADR:** Trace backend seçimi, Kafka üzerinden bağlam taşıma yöntemi ve örnekleme oranı.

**Yapılanlar:** Tempo compose'a girdi ve Grafana'ya datasource olarak tanımlandı. Beş .NET
servisinde tracing açıldı, Java agent'ın kapalı duran trace çıkışı açıldı. Kafka üzerinden
bağlam taşıma elle yazıldı: bir üretim ve dört tüketim noktası. İstemci tarafı kapsam dışı
bırakıldı, trace gateway'de başlıyor. Örnekleme anahtarı kondu ve oran bugün 1.0; yük
testinden önce düşürülecek tek yer burası.

Canlı veri servisinde HTTP enstrümantasyonu bilerek açılmadı: tek rotası WebSocket olduğu
için bağlantı boyunca süren tek bir span üretirdi. Trace bu serviste Kafka tüketim span'inde
bitiyor; sokete yazma adımı gecikme histogramının işi olarak kalıyor.

Yazarken bir kusur çıktı ve testle yakalandı: varsayılan propagator, SDK kurulmadan noop
olduğu için başlık sessizce boş kalıyordu. W3C propagator'ı sabitlendi, böylece başlığın
yazılması kurulum sırasına bağlı olmaktan çıktı.

**Doğrulandı:** Tek bir isteğin trace'i çalışan sistemde tek parça görüldü — dokuz span,
kopuk parent yok, kök span gateway. En kırılgan görülen nokta da kapandı: gateway trace
bağlamını ingest'e aktarıyor. Tüketici tarafındaki bağlam çıkarma kodunun birim testi yok; o üç
bileşende hiç test projesi bulunmuyor.

### Adım 5 — Yük testi ve baseline

**Ertelendi.** Tek makinede compose ile ölçülen sayı mimari hakkında değil o makine hakkında bilgi verir; broker, iki veritabanı, altı servis ve yük aracı aynı CPU'yu paylaşırken çıkan kırılma noktası laptopun kırılma noktasıdır. Ürün veri ve mimari olarak olgunlaştıktan ve ayrı bir ortam tahsis edildikten sonra ele alınacak. Hedef faz kararlaştırılmadı.

**Neden:** NFR-1 ve NFR-3 ölçülmeden hedef değil iddiadır.

**Kapsam:** Mevcut simülasyon senaryosunun yük aracına taşınması ve compose içinden
koşturulması. Çıktı iki sayıdır: bugünkü gecikme dağılımı ve sistemin kırıldığı nokta.

**Bitti sayılma ölçütü:** Kapasite dokümanında, ölçüm koşullarıyla birlikte kaydedilmiş
gerçek sayılar.

**ADR:** Yük aracı seçimi.

### Adım 6 — SLO tanımları

**Ertelendi.** Adımın kendi gerekçesi erteleme sebebi oldu: ölçülmeden yazılan SLO, ölçülmemiş NFR'nin ad değiştirmiş halidir. Yük testi ertelendiği için türetilecek ölçülmüş değer de yok. Gereksinimden türetmek mümkündü ama o, adımın reddettiği şeyin ta kendisi olurdu.

**Neden:** Ölçülmeden yazılan SLO, ölçülmemiş NFR'nin ad değiştirmiş halidir. Bu yüzden
yük testinden sonraya alındı.

**Kapsam:** NFR tablosundaki performans hedeflerinin, ölçülen değerlerden türetilmiş hedef,
hata bütçesi ve ölçen sorgu üçlüsüne dönüşmesi. Her SLI'ın envanterde bir karşılığı olmalı.

### Adım 7 — Canary ve simülasyon (tek bileşen)

**Ertelendi.** Yük testiyle birlikte ele alınacak; sürekli veri basmanın karşılığı, ölçülecek bir yük senaryosu olduğunda doğuyor.

**Neden:** Yol haritası bunları iki madde olarak yazmıştı; ikisi de aynı işi yapıyor —
sisteme tanımlı veri basmak ve çıktının geldiğini doğrulamak. Ayrı iki bileşen, aynı mantığın
iki kopyası demektir.

**Kapsam:** Simülasyon senaryosunu döngüde koşan ve çıktının gerçekten okuma yoluna
ulaştığını doğrulayan tek container. Doğrulama başarısızlığı metriğe yazılır; alarm kuralı
Adım 3'ten gelir.

Bu bileşen aynı zamanda canlı yol gecikmesinin **bağımsız doğrulamasıdır**: isteği kendisi
attığı ve sonucu kendisi WebSocket'ten aldığı için süreyi tek saatle ölçer, iki ayrı sürecin
saatini çıkarmaz. Sürekli ölçüm Adım 1'de servis içine girer; buradaki ölçüm o sayının doğru
söyleyip söylemediğini gösterir.

**ADR:** İki maddenin tek bileşende birleştirilmesi ve bölme gerekçesinin ne olacağı.

### Adım 8 — Faz kapanışı

**Kapsam:** Faz boyunca yazılan ADR'ların gözden geçirilmesi, gereksinim ve kapasite
dokümanlarının güncel hale getirilmesi, faz bitiş raporu.

**Yapılanlar:** Beş ADR gözden geçirildi; erteleme sonrası dayanağını yitiren üçüne durum notu
düşüldü. Faz bitiş raporu yazıldı, yol haritasında fazın maddeleri işaretlendi ve ertelenenlerin
gerekçeleri kayda geçti. Gereksinim ve kapasite dokümanlarında yapılacak bir şey çıkmadı: bu
fazda yeni gereksinim tanımlanmadı ve kapasite sayısı üretilmedi — üreteceği adım ertelendi.

---

## Sıraya dair notlar

1. **Ölçüm, hedeften önce gelir.** Yol haritası SLO'yu yük testinden önce sıralamıştı; plan
   bu ikisinin yerini değiştiriyor.
2. **Trace, yük testinden önce gelir.** Sıralama tersine olsaydı yük testi yalnızca "yavaş"
   derdi, "nerede" demezdi; ölçüm ikinci kez tekrarlanırdı.
3. **Canary ve simülasyon tek bileşendir.** İkiye bölme kararı, bölmeyi gerektiren somut bir
   ihtiyaç çıkınca verilir.
4. **Yukarıdaki üç not karşılıksız kaldı.** Sıraladıkları üç adım da ertelendiği için bu
   gerekçeler uygulanmadı; planın o günkü muhakemesinin kaydı olarak duruyorlar. Erteleme
   kararı sıralamayı değil, sıralanacak işin kendisini ortadan kaldırdı.

---

## Kapsam dışı

Bildirim entegrasyonları, log yapısının yeniden tasarımı, Kubernetes üzerinde izleme,
performans optimizasyonu. Bu faz ölçer; düzeltmek sonraki fazların işidir.
