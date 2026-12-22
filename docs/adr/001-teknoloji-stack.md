# ADR-001: Teknoloji Stack'i

- **Durum:** Kabul edildi

## Bağlam

Proje, yüksek trafikli sistem mimarisi konularını uygulayarak öğrenmek için yapılıyor.
Hedef yük 20.000 msg/s. Stack bu öğrenme hedefine göre
seçildi — her bileşen ilk kesitin teknik zorunluluğu değil.

## Karar

| Katman                 | Seçim                   | Belirgin alternatif     |
| ---------------------- | ------------------------ | ----------------------- |
| Ingest API             | .NET                     | Go, Java                |
| Arayüz                | Angular                  | React, Vue              |
| Mesajlaşma            | Kafka                    | RabbitMQ, Redis Streams |
| Stream işleme         | Kafka Streams (Java)     | Flink, ksqlDB          |
| Veritabanı            | PostgreSQL + TimescaleDB | ClickHouse, InfluxDB    |
| Önbellek / read model | Redis                    | Postgres tablosu        |
| Yerel çalıştırma   | Docker + Docker Compose  | —                      |
| Dağıtım             | Kubernetes               | tek sunucuda Compose    |
| İzleme                | Prometheus + Grafana     | —                      |
| Kod ve CI              | GitHub                   | —                      |

Gerekçeler:

- **.NET ve Angular** verili tercihtir; teknik karşılaştırma yapılmadı.
- **Kafka**, ingest'i işlemeden ayırmak ve aynı akışı birden fazla tüketiciye (DB, Kafka Streams)
  vermek için. Kuyruk değil, yeniden okunabilir log olması gerekiyor.
- **Kafka Streams**, durumlu stream işleme konusunu kodla çalışmak için. Yalnızca JVM
  kütüphanesi olduğu için stream bileşeni Java ile yazılır; .NET karşılığı bulunmuyor.
- **TimescaleDB**, veri yazma ağırlıklı ve zaman serisi biçiminde olduğu için; Postgres'in
  üzerinde durması tek bir veritabanı ile devam etmeyi sağlıyor.
- **Redis**, son konum gibi sık okunan türetilmiş veriyi ham tablodan ayırmak için.
- **Kubernetes**, dağıtım konusunu çalışmak için; ilk kesitte kullanılmayacak.

## Bedel

- Stack ihtiyaçtan büyük. İlk kesit için .NET + Postgres + Angular yeterdi.
- Repo iki dilli olur: .NET ve Java yan yana, iki ayrı build zinciri.

## Reddedilenler

- **Monolit + PostgreSQL:** çok daha hızlı sonuç verirdi, ancak hedeflenen konuların çoğu
  (mesajlaşma, stream işleme, ölçekleme) uygulanamaz hale gelirdi.
- **Yönetilen bulut servisleri** (managed Kafka, Kinesis vb.): iç işleyiş gizli kalır,
  öğrenme hedefiyle çelişir.
