# ADR-002: Ingest Kararları

- **Durum:** Kabul edildi

## Bağlam

Cihazdan gelen tek request'i karşılayan ilk bileşen. İki gereksinim kararları sıkıştırıyor:
kabul yanıtı 100 ms altında dönmeli (NFR-1) ve kabul yanıtı dönen mesaj kaybolmamalı (NFR-2).
Bu ikisi birlikte "önce yaz, sonra cevapla" ile "hızlı cevapla" arasında bir seçim zorluyor.

Cihaz tarafı simülasyonla temsil ediliyor; gelen veri güvenilmez kabul edilir.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Servis biçimi | .NET minimal API, tek endpoint: `POST /api/ingest` | Controller + MVC katmanı: tek endpoint için rota tablosu, base sınıf ve filtre zinciri boşa duran katman |
| Kod yapısı | Vertical slice: `Features/IngestMeasurement/` altında endpoint, model ve publisher yan yana | Katmanlı yapı (Controller / Service / Repository): üç dosya arası gezinme, tek iş akışı için üç soyutlama |
| Doğrulama yeri | `Measurement` kaydının kendi `Validate()` metodu; geçersiz alan adlarının listesini döner | FluentValidation: yeni bağımlılık, beş alanlı tek kayıt için kural sınıfı; model binding attribute'ları: kuralı tipten ayırır ve test etmeyi zorlaştırır |
| Geçersiz mesaj | Ayrı `vehicle-measurements-invalid` topic'ine yazılır, cihaza 400 döner | Sessizce atmak: cihazın yanlış veri gönderdiği hiç görülmez. Aynı topic'e yazmak: tüketiciler her mesajı yeniden doğrulamak zorunda kalır |
| Yanıt kodu | Geçerli mesaja `202 Accepted` | `201 Created`: kaynak oluşmadı, işleme devam ediyor. `200 OK`: işin bittiğini ima eder |
| Yazma garantisi | `ProduceAsync` **beklenir**, broker onayından sonra 202 döner | Fire-and-forget (`Produce`): yanıt birkaç ms daha hızlı, ama broker'a ulaşmamış mesaj için 202 dönülür — NFR-2 ile çelişir |
| Veritabanı | Ingest veritabanına dokunmaz; yalnızca Kafka'ya yazar | Senkron insert: yanıt süresi veritabanı hızına bağlanır, ingest ve yazma birlikte düşer |
| Key | Mesajın key'i `vehicleId` | Key'siz üretim: mesajlar partition'lara dağılır, araç başına sıra garantisi kaybolur |
| Serileştirme | `JsonSerializerOptions.Web` (camelCase), ek sözleşme dosyası yok | Schema registry + Avro: sözleşme güvencesi güçlü, ama kesitte tek üretici ve üç tüketici var; kurulum maliyeti karşılığını vermiyor |
| Doğrulama hatasının taşınması | Geçersiz alan adları Kafka header'ında gider, gövde olduğu gibi korunur | Gövdeyi hata bilgisiyle sarmalamak: orijinal mesaj değişir, tüketici "cihaz ne gönderdi" sorusunu cevaplayamaz |
| Sözleşme paylaşımı | `Measurement` kaydının kopyası her serviste duruyor | Ortak kütüphane: servisleri derleme zamanında birbirine bağlar; paylaşılan şey topic, assembly değil |

## Bedel

- Bozuk JSON gövdesi model binding'de düşer, `vehicle-measurements-invalid` topic'ine hiç
  ulaşmaz; yani "geçersiz veri görünür olsun" amacı yalnızca şema uyumlu ama değeri hatalı
  mesajlar için geçerli.
- `ProduceAsync` beklendiği için yanıt süresi broker'ın onay süresine bağlı; broker yavaşlarsa
  NFR-1 doğrudan etkilenir.
- Doğrulama kuralı üç yerde tekrar edebilir: ingest doğruluyor, tüketiciler kendi kayıtlarını
  tutuyor. Sözleşme değişirse hepsi elle güncellenir.
- NFR-1 ve NFR-2 ölçülmedi; tasarımla karşılandığı varsayılıyor.

## Bu kesitte yok

Kimlik doğrulama, rate limiting, idempotency anahtarı, toplu (batch) gönderim endpoint'i,
schema registry, geçersiz mesaj topic'inin tüketilmesi, bozuk JSON'ın yakalanması.
