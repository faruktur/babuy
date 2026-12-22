# Metrik Envanteri

## Kurallar

1. **Tüketicisi olmayan metrik envantere girmez.** Her satırın bir panel, alarm kuralı veya
   SLI karşılığı olmalı; "ileride lazım olur" gerekçe sayılmaz. Tek istisna bilinçli kabul
   edilmiş boşluktur: tüketici sütunu boş kalır.
2. **Araç kimliği asla etiket olmaz.** Etiket, değer sayısı sınırlı şeyler içindir: topic,
   servis, sonuç durumu. Araç bazlı soru veritabanının işidir.
3. **İsimlendirme OpenTelemetry semantic convention'a uyar.** Karşılığı olan bir convention
   varsa kendi ad uydurulmaz.
4. **Birim ada yazılır.** Süre ölçen metrik saniye cinsindendir: convention'da karşılığı
   varsa `.duration`, yoksa `.delay`.
5. **Kod adı ile sorgu adı ayrıdır.** Kodda nokta ile yazılan ad Prometheus tarafında alt
   çizgiye döner, sayaçlara `_total` eki gelir. Envanter kod adını yazar.

## Canlı yolun sınırları

NFR-3'ün ölçüldüğü yol **veritabanından geçmez**: canlı veri servisi Kafka'yı doğrudan
dinler, depolama ayrı bir koldur.

```
istek → gateway → ingest → Kafka → canlı veri servisi → WebSocket → tarayıcı
                             └→ depolama kolu (bu yolun dışında)
```

- **Başlangıç:** `ingestionTime` — ingest servisinin isteği aldığı an, sunucu saatinden.
- **Bitiş:** mesajın istemci soketine yazıldığı an. Okuma anında değil soket anında ölçülür;
  aksi halde yayım penceresi ve yavaş istemciden doğan bekleyiş kapsam dışı kalırdı.
- **Kapsam dışı:** soketten sonraki tarayıcı render'ı.

**Konum ile alarm aynı değildir.** Alarm geldiği anda gönderilir, konum ise istemcinin
istediği yayım penceresi kadar biriktirilir (varsayılan 1 sn, taban 100 ms). Konumun
gecikmesi tasarımı gereği alarmdan yüksektir; akış türü etiketi bu yüzden zorunludur.

**Biriktirme sırasında eskiyen konum düşürülür** ve histograma hiç girmez. Düşen konum
sayacı olmadan gecikme metriği yanıltıcıdır: yük arttıkça daha çok mesaj düşer, kalanlar
tazeleşir ve metrik **sistem bozulurken iyileşir**. İki panel bu yüzden yan yana durur.

## Sinyal sözlüğü

| Sinyal     | Cevapladığı soru                                              |
| ---------- | ---------------------------------------------------------------- |
| `durum`  | Bileşen ayakta ve iş yapıyor mu?                              |
| `akış` | Veri uçtan uca ilerliyor mu, geride kalan veya düşen var mı? |
| `kaynak` | Bileşen kaynak sınırına yaklaşıyor mu?                     |
| `SLI`    | Kullanıcıya verilen sözün ölçülen karşılığı.         |

## Süre sözlüğü

| Süre                          | Nereden nereye                              | Ne anlatır                                                                                                                                                                                               |
| ------------------------------ | ------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **cihaz gecikmesi**      | `measurementTime` → `ingestionTime`    | Cihazın ölçüm anı ile isteğin sunucuya varışı arası. Cihaz saatine ve şebekeye bağlıdır; saat kayması doğrudan buraya yansır. Performans değil, **veri kalitesi** göstergesidir. |
| **canlı yol gecikmesi** | `ingestionTime` → arayüze ulaşma       | NFR-3'ün ölçtüğü süre. Hedefi gereksinim dokümanı tanımlar.                                                                                                                                     |
| **saklama gecikmesi**    | `ingestionTime` → veritabanına yazılma | Depolama kolunun gecikmesi. Arayüzün gördüğü süreyle ilgisi yoktur; NFR-3'ün parçası değildir.                                                                                                 |
| **yayım penceresi**     | biriktirme başlangıcı → gönderim       | Konum güncellemelerinin istemci isteğiyle toplu gönderilmesinden doğan, bilinçli bekleme. Canlı yol gecikmesinin içindedir.                                                                        |

### Ölçümün iki kaynağı

| Kaynak                             | Ne ölçer                                            | Rolü                                                                                                                                                                                                                |
| ---------------------------------- | ----------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Canlı veri servisindeki histogram | `ingestionTime` → mesajın sokete yazıldığı an | **Sürekli ölçüm.** Yayım penceresi, kanal bekleyişi ve soket yazımı dahil. İki ayrı sürecin saatini çıkardığı için tek makinede güvenilir, dağıtık kurulumda saat senkronuna bağlıdır. |
| Canary bileşeni                   | isteği atma → WebSocket'ten alma                    | **Doğrulama.** Tek saat kullanır, servis içi ölçümün doğru söyleyip söylemediğini bağımsız olarak gösterir.                                                                                     |

## Durum sözlüğü

| Durum      | Anlamı                                                  |
| ---------- | -------------------------------------------------------- |
| `var`    | Üretiliyor ve Grafana'da görülebiliyor.               |
| `eksik`  | Olması gerektiğine karar verildi, henüz üretilmiyor. |
| `öneri` | Önerildi, kararı verilmedi.                            |

---

## api-gateway

| Metrik                           | Tip          | Etiketler          | Sinyal             | Durum | Tüketici                                                                |
| -------------------------------- | ------------ | ------------------ | ------------------ | ----- | ------------------------------------------------------------------------ |
| `http.server.request.duration` | histogram    | route, status code | durum, akış, SLI | var   | giren istek paneli; api-gateway satırı: istek oranı, hata oranı, p95; sunucu hatası alarmı |
| .NET runtime metrikleri          | gauge/sayaç | —                 | durum, kaynak      | var   | yaşam sinyali paneli, çalışma belleği paneli, bileşen sustu alarmı |

## ingest-api

| Metrik                           | Tip          | Etiketler          | Sinyal             | Durum | Tüketici                                                               |
| -------------------------------- | ------------ | ------------------ | ------------------ | ----- | ----------------------------------------------------------------------- |
| `http.server.request.duration` | histogram    | route, status code | durum, akış, SLI | var   | giren istek paneli; ingest-api satırı: istek oranı, hata oranı, p95; sunucu hatası alarmı |
| `measurements.published`       | sayaç       | topic              | akış             | var   | Kafka'ya yazılan ölçüm paneli, akış durdu alarmı |
| `measurements.device.delay`    | histogram    | —                 | veri kalitesi      | var   | —                                                                      |
| .NET runtime metrikleri          | gauge/sayaç | —                 | durum, kaynak      | var   | yaşam sinyali paneli, çalışma belleği paneli, bileşen sustu alarmı |

## measurement-consumer

| Metrik                           | Tip          | Etiketler      | Sinyal         | Durum  | Tüketici                     |
| -------------------------------- | ------------ | -------------- | -------------- | ------ | ----------------------------- |
| `measurements.stored`          | sayaç       | —             | akış         | var    | veritabanına yazılan paneli, akış durdu alarmı |
| Saklama gecikmesi                | histogram    | —             | akış         | öneri | depolama kolu gecikme paneli  |
| Yinelenen kayıt                 | sayaç       | —             | akış         | öneri | yinelenen kayıt paneli       |
| `db.client.operation.duration` | histogram    | işlem, sonuç | akış, kaynak | öneri | DB yazma süresi paneli       |
| .NET runtime metrikleri          | gauge/sayaç | —             | durum, kaynak  | var    | bileşen sustu alarmı |

## alarm-stream

| Metrik                   | Tip          | Etiketler     | Sinyal        | Durum  | Tüketici                                |
| ------------------------ | ------------ | ------------- | ------------- | ------ | ---------------------------------------- |
| JVM runtime metrikleri   | gauge/sayaç | —            | durum, kaynak | var    | yaşam sinyali paneli, JVM bellek paneli, bileşen sustu alarmı |
| Kafka istemci metrikleri | gauge/sayaç | topic, client | akış        | var    | —                                       |
| Üretilen alarm sayısı | sayaç       | kural         | akış        | öneri | alarm üretim paneli                     |
| Rebalance sayısı       | sayaç       | —            | durum         | öneri | stream kararsızlık alarmı             |

## alarm-consumer

| Metrik                           | Tip          | Etiketler      | Sinyal         | Durum  | Tüketici                                            |
| -------------------------------- | ------------ | -------------- | -------------- | ------ | ---------------------------------------------------- |
| `alarms.stored`                | sayaç       | —             | akış         | var    | veritabanına yazılan paneli; yazılan alarm paneli |
| `db.client.operation.duration` | histogram    | işlem, sonuç | akış, kaynak | öneri | DB yazma süresi paneli                              |
| .NET runtime metrikleri          | gauge/sayaç | —             | durum, kaynak  | var    | bileşen sustu alarmı |

## live-data

| Metrik                           | Tip          | Etiketler          | Sinyal        | Durum  | Tüketici                      |
| -------------------------------- | ------------ | ------------------ | ------------- | ------ | ------------------------------ |
| `http.server.request.duration` | histogram    | route, status code | durum         | var    | sunucu hatası alarmı |
| `live.path.delay`              | histogram    | feed               | akış, SLI   | var    | canlı yol gecikmesi panelleri, canlı yol gecikmesi alarmı |
| `live.positions.dropped`       | sayaç       | —                 | akış        | var    | düşen konum panelleri        |
| Açık bağlantı sayısı       | gauge        | —                 | durum, akış | öneri | canlı bağlantı paneli       |
| Arayüze gönderilen mesaj       | sayaç       | tür               | akış, SLI   | öneri | uçtan uca akış paneli       |
| .NET runtime metrikleri          | gauge/sayaç | —                 | durum, kaynak | var    | bileşen sustu alarmı |

## Altyapı

| Metrik                                | Tip    | Etiketler              | Sinyal | Durum  | Tüketici                                                             |
| ------------------------------------- | ------ | ---------------------- | ------ | ------ | --------------------------------------------------------------------- |
| Consumer lag                          | gauge  | grup, topic, partition | akış | var    | consumer lag paneli, partition kırılımı paneli, stream lag paneli, lag büyüyor alarmı |
| Topic'e yazma/okuma oranı            | sayaç | topic                  | akış | öneri | akış paneli                                                         |
| Veritabanı bağlantı ve disk durumu | gauge  | —                     | kaynak | öneri | kaynak paneli                                                         |

## Canary

| Metrik             | Tip       | Etiketler     | Sinyal        | Durum  | Tüketici            |
| ------------------ | --------- | ------------- | ------------- | ------ | -------------------- |
| Uçtan uca gecikme | histogram | akış türü | akış, SLI   | öneri | NFR-3 SLI'ı         |
| Doğrulama sonucu  | sayaç    | sonuç        | durum, akış | öneri | akış koptu alarmı |
