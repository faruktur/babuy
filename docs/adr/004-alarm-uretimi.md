# ADR-004: Alarm Üretimi ve Saklanması

- **Durum:** Kabul edildi

## Bağlam

`vehicle-measurements` topic'ine düşen ölçümlerden alarm üretilmesi gerekiyor (FR-3). İlk kesitte
tek kural var: hız 120 km/s üzerinde. Ancak kesit büyüyecek; kural sayısı artacak ve üretilen alarm
hem saklanacak hem de arayüze canlı basılacak. Kararlar bu yüzden "tek kural" varsayımına göre
değil, kural ve tüketici eklenebilecek şekilde alındı.

Hedef yük (20.000 msg/s) bu kesitin zorunluluğu değil (NFR-4).

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Nerede koşuyor | Java + Kafka Streams uygulaması (`alarm-stream`) | Ölçüm tüketicisinin içine bir `if`: daha az kod, ama yazma ile kural aynı servise bağlanır ve durumlu kurallara (pencere, ardışık ihlal) geçiş yolu kapanır |
| Kural ekleme noktası | Her kural `Measurement → Optional<Alarm>` imzalı ayrı bir sınıf; topology bir kural listesi üzerinden geçer | Topology içinde doğrudan `filter`: tek kural için kısa, ikinci kuralda topology yeniden yazılır |
| Alarm topic'i | Tüm tipler tek topic: `vehicle-alarms`. Tip, mesajın içinde `type` alanı | Tip başına topic: yeni tip her seferinde yeni topic ve yeni tüketici aboneliği demek |
| Alarm şeması | `vehicleId`, `measurementTime`, `type`, `value`, `threshold`, `lat`, `lon` | Ölçümün aynen iletilmesi: en az kod, ama "neden alarm" sorusunu tüketici cevaplayamaz ve ikinci kural geldiğinde şema kırılır |
| Key | Girdideki `vehicleId` korunur | Yeni key: repartition topic'i oluşur, araç bazında sıra bozulur |
| Serde | Jackson sarmalayan tek bir `JsonSerde<T>` | Hazır JSON serde yok; `Serdes.String()` ile kalıp operatör içinde parse etmek veri string akıttığı için her yeni adımda tekrar parse gerektirir |
| Zaman damgası | `measurementTime` string olarak taşınır | `Instant`'a çevirmek: kural zaman aritmetiği yapmıyor, çevirmek cihazın gönderdiği değeri değiştirir |
| Bozuk mesaj | `LogAndContinueExceptionHandler` | Varsayılan `LogAndFail`: tek bozuk mesaj tüm akışı durdurur |
| Teslim garantisi | Varsayılan `at_least_once` | `exactly_once_v2`: durumsuz filtrede yalnızca maliyet |
| Alarmların saklanması | Ayrı .NET Worker (`alarm-consumer`), `alarm-store` consumer group'u, yalnızca yazar | Stream uygulamasının doğrudan veritabanına yazması: akışı veritabanı hızına bağlar, Kafka Streams'in yeniden işleme davranışıyla çakışır |
| Canlı tüketim | Aynı topic'i ikinci bir consumer group'u okuyacak | Yazma servisinin arayüze de basması: arayüz bağlı değilken yazma, yazma yavaşken arayüz etkilenir |
| Alarm tablosu | `alarms` düz tablosu; `vehicle_id` + `measurement_time` + `type` birincil anahtar | Hypertable: alarm hacmi ölçüm hacminin çok altında, bölümlemenin karşılığı yok |
| Yazma biçimi | Mesaj başına tek `insert`, `on conflict do nothing` | Ölçüm tarafıyla aynı gerekçe: tekrar gelen mesajı anahtar yutar |
| Sözleşme | Üç serviste de kendi `Measurement`/`Alarm` kopyası | Ortak kütüphane: üç servisi derleme zamanında birbirine bağlar; paylaşılan şey topic, assembly değil |

Eşik, topic adları ve broker adresi ortam değişkeninden okunur; okuma yalnızca giriş noktasında
yapılır ve `StreamSettings` olarak topology'ye verilir. Topology ve kurallar ortam değişkenini
görmez — testte eşik doğrudan verilebiliyor.

## Bedel

- Repo'da dördüncü bir derleme hedefi ve ikinci bir dil (Java) oluştu.
- Tek kural için kural arayüzü + topology ayrımı fazladan iki dosya demek; karşılığı ikinci kuralda alınır.
- `alarms` tablosu sınırsız büyür; retention politikası yok.
- Aynı araç + aynı zaman damgası + aynı tip ikinci kez geldiğinde satır sessizce düşer.

## Bu kesitte yok

Durumlu kurallar (zaman penceresi, ardışık ihlal), alarm yönetimi (onaylama/kapatma/susturma),
dead-letter, retention, Java tarafında metrik ve log toplama, alarm sorgulama API'si.
