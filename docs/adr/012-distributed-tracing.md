# ADR-012: Distributed Tracing

- **Durum:** Kabul edildi
- **Sonraki not:** Örnekleme oranı 1.0 olarak kalıyor. Karar tablosundaki oran, yük testinden önce düşürülmek
  üzere konmuştu; yük testi ertelendiği için oran bilinçli olarak yerinde bırakıldı. Düşürme
  kararı, ölçümün kendisinin yük ürettiği tespit edildiğinde verilecek.

## Bağlam

Metrik "ne kadar yavaş" sorusunu cevaplıyor, "nerede yavaş" sorusunu cevaplamıyor. Yük testi
bu haliyle koşulsaydı çıktısı tek kelime olurdu: yavaş. Darboğazın hangi adımda olduğunu
göstermek için zincirin izlenebilmesi gerekiyor.

Sistemde hiç trace üretimi yoktu: .NET servislerinde yalnızca metrik ve log kurulumu vardı,
Java agent'ın trace çıkışı kapalıydı.

Zincirin kritik noktası broker. Trace bağlamı HTTP üzerinde kendiliğinden taşınıyor, Kafka
üzerinde taşınmıyor: `Confluent.Kafka` mesaja hiçbir bağlam yazmıyor. Taşınmazsa her servis
kendi trace'ini açar ve elde uçtan uca tek bir zincir yerine birbirine bağlanmayan parçalar
kalır — yani tracing'in tek vaadi gerçekleşmez.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Trace deposu | Tempo | Jaeger: ikinci bir izleme arayüzü açardı. Grafana ve Loki zaten ayakta; trace'in aynı yerden okunması tek platformdan izleme hedefiyle örtüşüyor |
| Taşıma | OTLP, http/protobuf | gRPC: sistemde ikinci bir telemetri protokolü. Metrik ve log zaten bu yoldan gidiyor |
| Kafka'dan bağlam | **Elle** enjeksiyon ve çıkarma; W3C `traceparent` mesaj başlığında | Hazır Kafka enstrümantasyonu: .NET tarafında olgun değil. Mesaj gövdesine alan eklemek: event sözleşmesini değiştirir, tüketiciler kırılır |
| Propagator | Sabit `TraceContextPropagator` | `Propagators.DefaultTextMapPropagator`: SDK kurulmadan **noop** olduğu için başlık sessizce boş kalıyordu. Test bunu yakaladı |
| İstemci tarafı | Kapsam dışı; trace gateway'de başlar | Tarayıcıya OTel eklemek: ayrı bir ölçüm altyapısı, bu fazın işi değil |
| Trace'in bitişi | Canlı veri servisinin Kafka tüketim span'i | Sokete yazma span'i: bağlantı isteğin kendisinden önce açık olduğu için çocuk olamaz, ayrıca toplu gönderimde tek span N ayrı trace'e bağlanırdı. O son adım zaten gecikme histogramıyla ölçülüyor |
| Canlı veri servisinde HTTP span'i | Üretilmiyor | AspNetCore enstrümantasyonu: tek rota WebSocket olduğu için bağlantı boyunca süren tek bir dev span üretirdi |
| Örnekleme | `parentbased_traceidratio`, oran 1.0, yalnızca gateway ve ingest'te | Her serviste ayrı ayar: aşağısı kararı zaten ebeveynden miras alıyor, altı yerde tutulan tek sayı altı yerde unutulur |

## Bedel

- Aynı yardımcı sınıfın dört serviste kopyası var. Ortak proje yok ve her servisin kendi
  Docker build context'i var; ortak kütüphane beş Dockerfile ile compose'u değiştirirdi.
  Mevcut OTel kurulum bloğu da aynı şekilde her serviste tekrarlanıyor, desen bu.
- Elle propagation'ın bedeli unutulabilir olması: yeni bir üretim veya tüketim noktası
  eklendiğinde bu iki çağrı yazılmazsa zincir sessizce kopar, derleyici uyarmaz.
- Tempo bir container ve bir volume daha.
- Trace sokete yazma anına kadar gitmiyor; canlı yolun son adımı trace'te değil, gecikme
  histogramında görünüyor.
- Örnekleme oranı 1.0. Yük testinden önce düşürülmezse ölçüm aracının kendisi darboğaz olur.
- Sağlık yoklamaları da trace üretiyor; üç serviste onar saniyede bir. Gürültü filtrelenmedi.

## Bu fazda yok

Tarayıcı tarafı izleme, trace tabanlı SLO, exemplar ile metrik–trace bağı, log–trace
korelasyonu, trace saklama ve örnekleme politikasının ortama göre ayrışması.
