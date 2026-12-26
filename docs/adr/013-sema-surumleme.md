# ADR-013: Şema Sürümleme

- **Durum:** Kabul edildi

## Bağlam

Şema, veritabanı imajının ilk kalkışta çalıştırdığı SQL dosyalarıyla kuruluyordu. Bu mekanizma
yalnızca boş volume'da çalışır: dolu bir veritabanına yeni tablo veya kolon eklemenin yolu veriyi
silmekti ve hangi dosyanın uygulandığı hiçbir yerde yazmıyordu.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Araç | Flyway, hazır container imajı | EF Core Migrations: projede EF modeli yok, yalnızca migration için kurulur; hypertable komutları yine ham SQL kalır. DbUp: ayrı .NET projesi ve bir imaj daha. Liquibase: tek veritabanında karşılığı olmayan changelog katmanı |
| Nerede koşuyor | Compose içinde tek seferlik `db-migrate` servisi | Servislerin açılışta uygulaması: şemanın sahibi belirsizleşir, her servis migration yetkisi taşır |
| Bekleme | Veritabanını kullanan her servis `db-migrate`'in başarıyla bitmesini bekler | Yalnızca veritabanının sağlıklı olmasını beklemek: servis eksik şemayla açılır |
| Dosya düzeni | `db/V00N__name.sql`; uygulanmış dosya değiştirilmez, değişiklik yeni dosyadır | Dosyayı yerinde düzeltmek: checksum tutmaz, kalkış durur |
| Geri alma | Yalnızca ileri; hata yeni migration ile düzeltilir | Geri alma script'leri: silinen veriyi geri getirmez |
| Yanlış dosya yolu | Hata sayılır (`FLYWAY_FAIL_ON_MISSING_LOCATIONS`) | Varsayılan davranış: hiçbir şey uygulamadan başarıyla biter |

## Bedel

- Flyway'den önce kurulmuş bir volume kabul edilmez; bir kez silinmesi gerekir.
- `db-migrate` her `up` komutunda çalışır, kalkış birkaç saniye uzar.
- Hatalı bir migration bütün veritabanı kullanan servislerin kalkışını durdurur.
- Migration'lar CI'da koşmaz; bozuk SQL ilk kalkışta görülür.
