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

**Durum:** Kod tarafı yazıldı, envanterde `eksik` satır kalmadı. Çalışan sistemde doğrulama
yapılmadı: altı bileşenin de Grafana'da göründüğü ve Java agent'ın Kafka Streams metriklerini
kapsadığı henüz gözle sınanmadı. Adım bu doğrulama yapılmadan kapanmış sayılmaz.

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

**Doğrulanmamış:** Hiçbir panel çalışan sistemde görülmedi. İki varsayıma bağlılar: Prometheus'un
OTLP ile gelen metriklerde servis adını `job` etiketine çevirdiği, ve .NET ile JVM runtime
metriklerinin beklenen adlarla indiği. Varsayım tutmazsa düzeltme tek dosyada ad değişikliği.
Aynı kalkış Adım 1'in devredilmiş doğrulamasını da kapatır.

### Adım 3 — Alarm kuralları

**Neden:** Dashboard'a bakılmadığı an sistem gözetimsizdir.

**Kapsam:** Consumer lag eşiği, hata oranı, gecikme, akışın durması, bileşenin susması.
Bildirim hedefi bu fazın kapsamı dışında; kural Grafana üzerinde görünür durumda kalır.

**ADR:** Kuralların yeri — Grafana alerting mi, Prometheus rule dosyası mı.

### Adım 4 — Distributed tracing

**Neden:** Metrik "ne kadar yavaş" sorusunu, trace "nerede yavaş" sorusunu cevaplar.
Yük testinden önce gelmesinin sebebi budur: testin sonucu, darboğazın yerini de göstersin.

**Kapsam:** Zincirin tamamı — tarayıcıdan gateway'e, oradan ingest'e, Kafka üzerinden stream
ve consumer'lara, oradan arayüze. Kritik nokta Kafka üzerinden **context propagation**:
trace bağlamı mesaj başlığıyla taşınmazsa zincir broker'da kopar ve elde birbirine
bağlanmayan iki yarım trace kalır.

**ADR:** Trace backend seçimi ve Kafka üzerinden bağlam taşıma yöntemi.

### Adım 5 — Yük testi ve baseline

**Neden:** NFR-1 ve NFR-3 ölçülmeden hedef değil iddiadır.

**Kapsam:** Mevcut simülasyon senaryosunun yük aracına taşınması ve compose içinden
koşturulması. Çıktı iki sayıdır: bugünkü gecikme dağılımı ve sistemin kırıldığı nokta.

**Bitti sayılma ölçütü:** Kapasite dokümanında, ölçüm koşullarıyla birlikte kaydedilmiş
gerçek sayılar.

**ADR:** Yük aracı seçimi.

### Adım 6 — SLO tanımları

**Neden:** Ölçülmeden yazılan SLO, ölçülmemiş NFR'nin ad değiştirmiş halidir. Bu yüzden
yük testinden sonraya alındı.

**Kapsam:** NFR tablosundaki performans hedeflerinin, ölçülen değerlerden türetilmiş hedef,
hata bütçesi ve ölçen sorgu üçlüsüne dönüşmesi. Her SLI'ın envanterde bir karşılığı olmalı.

### Adım 7 — Canary ve simülasyon (tek bileşen)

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

---

## Sıraya dair notlar

1. **Ölçüm, hedeften önce gelir.** Yol haritası SLO'yu yük testinden önce sıralamıştı; plan
   bu ikisinin yerini değiştiriyor.
2. **Trace, yük testinden önce gelir.** Sıralama tersine olsaydı yük testi yalnızca "yavaş"
   derdi, "nerede" demezdi; ölçüm ikinci kez tekrarlanırdı.
3. **Canary ve simülasyon tek bileşendir.** İkiye bölme kararı, bölmeyi gerektiren somut bir
   ihtiyaç çıkınca verilir.

---

## Kapsam dışı

Bildirim entegrasyonları, log yapısının yeniden tasarımı, Kubernetes üzerinde izleme,
performans optimizasyonu. Bu faz ölçer; düzeltmek sonraki fazların işidir.
