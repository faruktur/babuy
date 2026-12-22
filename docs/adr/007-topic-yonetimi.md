# ADR-007: Topic Yönetimi

- **Durum:** Kabul edildi

## Bağlam

Topic'ler Kafka'nın otomatik oluşturma davranışıyla doğuyordu. Sonucu üç tane:

- Partition sayısı, replication ve retention kimsenin kararı değil, broker varsayılanıydı.
- Yanlış yazılmış bir topic adı hata vermiyor, sessizce yeni bir topic açıyordu.
- Boş volume ile ilk kalkışta tüketiciler, topic'ler var olmadan bağlanmaya çalışıyordu.

Sistemin tek komutla ayağa kalkması gerekiyor (NFR-5); bu kalkışın tekrarlanabilir olması da
buna dahil.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Tanım yeri | Compose içinde tek seferlik `kafka-init` servisi; topic'leri `kafka-topics.sh --create --if-not-exists` ile açar | Terraform / Strimzi topic kaynakları: ortam başına ayrı araç ve öğrenme maliyeti, yerel compose için ağır |
| Otomatik oluşturma | Broker'da `auto.create.topics.enable = false` | Açık bırakmak: yanlış topic adı hata vermez, üretimde fark edilmeyen bir sınıf hata açık kalır |
| Bekleme | Kafka'ya bağlanan her servis `kafka-init`'in başarıyla bitmesini bekler; `kafka-init` de broker healthcheck'ini | Servislerin kendi topic'lerini açması: her servis aynı kararı tekrar eder, sıra garantisi yine yok |
| `vehicle-measurements` partition | 3 | 1: bugünkü gerçek değer, ama tüketici çoğaltmak partition artırmayı gerektirir; mesajlar `vehicle_id` ile key'lendiği için 3 partition araç başına sırayı bozmaz |
| Diğer iki topic partition | 1 (`vehicle-measurements-invalid`, `vehicle-alarms`) | 3: alarm ve geçersiz mesaj hacmi ölçüm hacminin çok altında, bölümlemenin karşılığı yok |
| Replication | 1 | 3: tek broker'lı yerel kurulumda imkansız; çoklu broker kararı ayrı |
| Retention | Üç topic'te de açıkça 7 gün | Varsayılana güvenmek: aynı değer, ama karar olarak görünmez; saklama süresi kaçınılmaz bir karar |

## Bedel

- `kafka-init` her `up` komutunda çalışır ve bir container daha açıp kapanır; kalkış birkaç
  saniye uzar.
- Partition sayısı sonradan **azaltılamaz**; 3 kararı geri alınamaz, yalnızca artırılabilir.
- Üç partition, stream uygulamasının üç görev (task) açması demek; tek araçlı kesitte iki
  partition boş kalır.
- Retention değeri compose dosyasında duruyor; ortam başına farklılaşması gerektiğinde burası
  yetmeyecek.

## Bu kesitte yok

Compression ve segment politikası, ortam başına farklı topic ayarları, topic şeması ve
sözleşme versiyonlama, dead-letter topic'leri, partition sayısının yük testiyle doğrulanması.
