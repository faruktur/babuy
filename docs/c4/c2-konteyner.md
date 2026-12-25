# C4 — C2: Konteynerler

- **Seviye:** C2 Konteyner
- **Kapsam:** Sistem sınırının içindeki çalıştırılabilir birimler ve aralarındaki veri yolu.
- **Okur:** Sistemde geliştirme veya işletme yapan kişi.

## Diyagram

```mermaid
flowchart TB
  cihaz["Araç cihazı<br/>(simülasyon)"]
  tarayici["Tarayıcı"]

  subgraph sistem["Canlı Araç Takip ve Alarm Sistemi"]
    gateway["api-gateway<br/>[.NET / YARP]"]
    ingest["ingest-api<br/>[.NET]"]
    kafka["kafka<br/>[Apache Kafka]"]
    stream["alarm-stream<br/>[Java / Kafka Streams]"]
    mconsumer["measurement-consumer<br/>[.NET]"]
    aconsumer["alarm-consumer<br/>[.NET]"]
    live["live-data<br/>[.NET / WebSocket]"]
    db[("timescaledb<br/>[PostgreSQL + TimescaleDB]")]
    web["web<br/>[Angular / nginx]"]
  end

  cihaz -->|"POST /api/ingest"| gateway
  gateway --> ingest
  ingest -->|"vehicle-measurements"| kafka
  kafka --> stream
  stream -->|"vehicle-alarms"| kafka
  kafka --> mconsumer
  kafka --> aconsumer
  kafka --> live
  mconsumer -->|"ölçüm + son konum yazar"| db
  aconsumer -->|"alarm yazar"| db
  live -->|"snapshot okur"| db
  tarayici -->|"sayfa"| web
  tarayici -->|"WebSocket: snapshot + delta"| live
```

## Elemanlar

| Eleman | Teknoloji | Sorumluluk |
| --- | --- | --- |
| api-gateway | .NET, YARP | Tek giriş noktası; yalnızca ters vekil, ingest rotasını taşır. |
| ingest-api | .NET minimal API | Ölçümü doğrular, geçerliyi ve geçersizi ayrı topic'lere yazar, 202 döner. |
| kafka | Apache Kafka | Ölçüm ve alarm akışının yeniden okunabilir kaydı. |
| alarm-stream | Java, Kafka Streams | Ölçümlere kuralları uygular, alarm üretir. |
| measurement-consumer | .NET Worker | Ölçümü `measurements` tablosuna yazar, `vehicle_last_position` kaydını günceller. |
| alarm-consumer | .NET Worker | Alarmı `alarms` tablosuna yazar. |
| live-data | .NET, WebSocket | Abonelik alır, okuma modellerinden snapshot verir, akıştan delta yayınlar. |
| timescaledb | PostgreSQL + TimescaleDB | Ölçüm hypertable'ı ile alarm ve son konum okuma modelleri. |
| web | Angular, nginx | Statik arayüz paketi; haritayı ve alarm listesini çizer. |

## Notlar

- Tarayıcı WebSocket'e doğrudan bağlanır, gateway'den geçmez: gateway şekillendirir, taşımaz.
- Gözlemlenebilirlik konteynerleri (prometheus, loki, grafana) ve yerel araçlar (kafka-ui,
  pgadmin) akışın parçası değildir, diyagrama dahil edilmedi.
- Topic'ler tek seferlik bir `kafka-init` konteyneri tarafından açılır; akışta rol almaz.
- Şema tek seferlik bir `db-migrate` konteyneri tarafından kurulur ve güncellenir; akışta rol almaz.
- Bileşen seviyesi (C3) çizilmedi: her konteyner tek bir dikey kesitten ibaret, kutu içinde
  anlatacak ayrı bileşen yapısı yok.
