# ADR-008: Yaşam Sinyali

- **Durum:** Kabul edildi

## Bağlam

Servisler metriklerini OTLP ile **push** ediyor; Prometheus hiçbirini scrape etmiyor. Bunun
doğrudan bir sonucu var: Prometheus'un scrape ettiği her hedef için ürettiği `up` metriği
bizde **yok**. Sonuç olarak bir bileşenin ayakta olup olmadığı hiçbir yerden okunamıyor.

Pratikte ortaya çıkardığı durum şu: ingest servisi çökerse dashboard "0 istek/s" gösterir ve
bu, "şu an trafik yok" durumundan ayırt edilemez. İki hal aynı grafikte aynı görünür.

Durum consumer'larda daha ağır. Ölçüm consumer'ı, alarm consumer'ı ve stream uygulaması birer
arka plan işçisi: HTTP portları yok, dolayısıyla health endpoint'leri de yok. Bu üç bileşen
için container durumundan başka hiçbir sinyal mevcut değil.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Sinyalin kaynağı | Her bileşende runtime instrumentation: .NET servislerinde `OpenTelemetry.Instrumentation.Runtime`, stream uygulamasında OTel Java agent. Süreç yaşadığı sürece kesintisiz metrik akar | Özel bir heartbeat sayacı yazmak: aynı sonucu verir ama altı bileşende altı kez yazılacak kendi kodumuz olur |
| Alarmın biçimi | "Bu servisten şu süredir metrik gelmiyor" — tek kural deseni, tüm bileşenleri kapsar | Metrik başına ayrı kural: bileşen sayısıyla değil metrik sayısıyla büyür |
| Worker'lara HTTP eklemek | Eklenmedi | Her worker'a Kestrel ve `/metrics` endpoint'i koyup scrape etmek: `up` metriğini bedavaya getirirdi, ama iki worker'a sırf ölçüm için HTTP sunucusu eklemek demek |
| Ek kazanç | Aynı paket bellek, GC ve thread metriklerini de getiriyor; kaynak sinyali ayrıca kurulmadı | Yalnızca canlılık için minimal bir metrik: kaynak doygunluğu için ikinci bir kurulum gerekirdi |

## Bedel

- **Susmuş exporter ile ölü servis hâlâ aynı görünüyor.** Metrik akışının kesilmesi her iki
  durumda da aynı alarmı üretir. Bu bilinçli olarak kabul edildi: ikisi de aynı incelemeyi
  gerektiriyor, ayrım teşhiste önemli, alarmda değil.
- Alarm, export aralığı kadar geç kalır. Aralık 15 saniye olduğu için kural eşiği bunun
  katları cinsinden seçilmek zorunda; saniye mertebesinde tespit mümkün değil.
- Runtime metrikleri her bileşende metrik sayısını artırıyor; depolama maliyeti küçük ama
  sıfır değil.
- Java agent uygulamanın içine giriyor: agent sürümü yükselince metrik adları değişebilir ve
  dashboard'lar sessizce boşalabilir. Bu yüzden sürüm Dockerfile'da sabitlendi.

## Bu fazda yok

Health endpoint'lerinin gerçek bağımlılık kontrolüne (Kafka, veritabanı) dönüşmesi, probe'ların
Kubernetes'e bağlanması, bildirim kanalları, worker'lar için readiness kavramı.
