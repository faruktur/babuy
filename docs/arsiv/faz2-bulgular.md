# Faz 2 — Bulgu Defteri

Planlanmamış, çalışırken çıkan şeyler. Ölçüm kurulurken ve çalışan sistemde sınanırken
görüldüler.

## Bulgular

| Bulgu | Ne yapıldı |
| --- | --- |
| Trace bağlamını taşıyan varsayılan propagator, SDK kurulmadan **noop** davranıyor; başlık sessizce boş kalıyordu | W3C propagator'ı sabitlendi. **Bu kusuru test yakaladı**, kod okunarak görülmesi mümkün değildi: ne derleyici uyarıyor ne de çalışma anında hata çıkıyor |
| Gecikme histogramının varsayılan kovaları 5 saniyelik bütçe için kullanılamaz: 0–5 aralığı tek kova olduğu için p95, gerçek gecikme 0,25 sn iken ~4,75 sn gösteriyordu | Kova sınırları elle verildi, 5 sn sınırın kendisi yapıldı. Düzeltme sonrası p95 0,862 sn. **Alarm da bu yüzden tetiklenemiyordu**; panel boş kalsa fark edilirdi, sayı ürettiği için fark edilmedi |
| Trace deposu asgari yapılandırmayla kurulunca Grafana'nın aramaları hata veriyordu: arayüz gRPC akışı açıyor, depo HTTP cevabı veriyordu | Akışın aynı port üzerinden sunulması açıldı |
| Grafana'nın trace sayfaları depodan oran ve hata sayısı hesaplaması istiyor, karşılığı olmayınca hata dönüyordu | Yalnızca yerel blok işlemcisi açıldı. Span metriklerini metrik deposuna basan işlemciler bilerek kapalı: oran ve hatanın zaten gerçek bir kaynağı var, ikincisi birinciyle çelişirdi |
| Beş entegrasyon testi coverage'a **tek satır eklemiyor**: CI'ın ölçtüğü oran, yalnızca birim testleriyle yerelde ölçülen oranla birebir aynı | Kayda geçirildi. Faz 1'de dört test için bulunan aynı olgu, test sayısı artınca da değişmedi |
| Konum birleştirme gecikme metriğinde **hayatta kalan yanlılığı** üretiyor: pencere içinde yerine yenisi gelen konum hiç gönderilmediği için histograma da girmiyor, yük arttıkça kalanlar tazeleşiyor | Düşen konum sayacı zorunlu eşlikçi yapıldı, iki panel yan yana kondu. Çalışan sistemde doğrulandı: 32 gönderilen, 13 teslim, 19 düşen |
| Runtime enstrümantasyon paketi, güncel .NET sürümlerinde kendi metriklerini üretmiyor; yalnızca platformun yerleşik ölçerini kaydediyor | Panel sorguları paketin değil platformun metrik adlarıyla yazıldı |
| Canlı veri servisinin tek HTTP rotası WebSocket olduğu için istek süresi histogramı istek süresini değil **bağlantının açık kalma süresini** ölçüyor | Giren istek panelinden çıkarıldı, trace tarafında HTTP enstrümantasyonu hiç açılmadı |
| Üç servise sağlık yoklaması düzenli aralıkla istek atıyor; istek grafiğinde servis başına sabit bir taban üretiyor | Kayda geçirildi, filtrelenmedi. Cihaz trafiği olmayan bu taban okunurken akılda tutulmalı |
| Canlı yol gecikmesi yalnızca bir istemci bağlıyken kaydediliyor; durağan sistemde panel boş kalıyor | Arıza değil. Sürekli veri basacak bileşen olmadığı için her bakışta "bozuk mu, sessiz mi" sorusu yeniden soruluyor |
| Simülasyon scriptinde döngü iki kere duruyordu; script kendi çıktısında yanlış mesaj sayısı bildiriyordu | Gözden geçirmede bulundu ve düzeltildi |

İlk iki bulgu fazın en önemli çıktısı: ikisi de **sayı üreten ama yanlış sayı üreten**
ölçümlerdi. Boş panel fark edilir; dolu ama yanlış panel fark edilmez. Ölçüm kurmanın asıl
riski budur ve bu faz onu iki kez gösterdi.

## Bileşen notları

**ingest-api.** Geçersiz ölçümün oranı için ayrı metrik gerekmiyor: `measurements.published`
geçerli ve geçersiz topic'i `topic` etiketiyle zaten ayırıyor. Cihaz gecikmesinin yeri burası,
çünkü `measurementTime` ile `ingestionTime` yalnızca bu serviste aynı anda biliniyor.

**measurement-consumer.** Mevcut sayaç yalnızca gerçekten yazılan satırı sayıyor; anahtarın
geri çevirdiği yinelenen kayıt hiçbir yerde görünmüyor.

**alarm-stream.** Metrikler OTel Java agent ile, uygulama koduna dokunulmadan dışarı çıkıyor.
Agent'ın Kafka Streams'e özgü metrikleri ne kadar kapsadığı çalışan sistemde doğrulanmadı;
stream satırı bu yüzden JVM belleği ve broker'dan okunan lag ile kuruldu.

**Altyapı.** Consumer lag, akış sağlığının tek en önemli göstergesi: pipeline'ın geride kalıp
kalmadığı başka hiçbir metrikten anlaşılmıyor. Prometheus'un scrape ettiği tek kaynak; geri
kalan her şey push eder.
