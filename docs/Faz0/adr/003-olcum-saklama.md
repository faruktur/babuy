# ADR-003: Ölçümlerin Saklanması

- **Durum:** Kabul edildi

## Bağlam

`vehicle-measurements` topic'ine düşen ölçümlerin kalıcı olarak saklanması gerekiyor (FR-2).
Bu adıma kadar mesaj yalnızca Kafka'da duruyordu; retention süresi dolduğunda kaybolacaktı.

Kararlar ilk kesiti bağlar. Hedef yük (20.000 msg/s) bu kesitin zorunluluğu değil (NFR-4).

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Nerede koşuyor | Ayrı .NET Worker servisi (`measurement-consumer`) | Ingest API içinde `BackgroundService`: daha az kod, ama ingest düştüğünde yazma da durur ve ikisi ayrı ölçeklenemez |
| Tablo | `measurements` hypertable; `vehicle_id` + `measurement_time` birincil anahtar | Anahtarsız tablo: daha hızlı yazar, mükerrer kayda izin verir |
| Offset commit | `EnableAutoCommit = false`; satır yazıldıktan sonra elle commit | Auto-commit: daha az kod, ancak yazmadan önce commit edilen mesaj kaybolur — NFR-2 ile çelişir |
| Teslim garantisi | At-least-once; tekrar gelen mesajı birincil anahtar yutar (`on conflict do nothing`) | Exactly-once (Kafka transaction + idempotent yazma): bu kesit için gereksiz karmaşıklık |
| Yazma biçimi | Mesaj başına tek `insert` | Batch / `COPY`: hedef yük için gerekli, bu kesitte ölçüm yapılmadan optimize etmek anlamsız |
| Veri erişimi | Npgsql + elle SQL | EF Core: tek tablo ve tek sorgu için fazla |
| Zaman damgası | UTC'ye çevrilip `timestamptz` olarak yazılıyor | Cihazın gönderdiği offset'i saklamak: ayrı kolon gerektirir, zaman pencereli sorguları zorlaştırır |
| Sözleşme | Consumer kendi `Measurement` kaydını tutuyor | Ortak kütüphane: iki servisi derleme zamanında birbirine bağlar; paylaşılan şey topic, assembly değil |

Ek olarak: `vehicle_id` ve `measurement_time` birincil anahtar kolonu olduğu için ingest tarafında
boş olmaları doğrulanıyor. Boş gelen mesaj `vehicle-measurements-invalid` topic'ine gider ve
veritabanına hiç ulaşmaz.

## Bedel

- Mesaj başına tek insert, hedef yükün çok altında kalır; yük testinde ilk değişecek yer burası.
- Birincil anahtar yazma maliyetini artırır ve aynı araçtan aynı zaman damgasıyla gelen
  *farklı* bir ölçümü sessizce düşürür.
- Repo'da üçüncü bir derleme hedefi oluştu.

## Bu kesitte yok

Hata/yeniden deneme senaryoları, dead-letter, bozuk mesaj yönetimi, retention politikası,
index tuning, sorgu API'si. Bozuk bir mesaj veya veritabanı hatası şu an servisi durdurur.
