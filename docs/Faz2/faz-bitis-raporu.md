# Faz 2 — Bitiş Raporu

Faz 2'nin hedefi, mimari kararların **ölçülerek** doğrulanabilir hale gelmesiydi: "sistem
çalışıyor" cümlesinin bir izlenim değil, bir sorgunun cevabı olması.

Bu rapor fazda ne yapıldığını, neyin ertelendiğini, iş sırasında neyin ortaya çıktığını ve
neyin bilinçli olarak yapılmadığını tek yerde tutar. Kararların gerekçeleri bu fazda ayrı
ADR'lara yazıldı; bu rapor onları tekrarlamaz, sonuçlarını ve aralarındaki boşlukları anlatır.

## 1. Sonuç

Faz, hedefinin **yeteneğini** kurdu ama **sayılarını** üretmedi. Bu ayrım fazın tamamını
açıklıyor: ölçme altyapısı kuruldu ve çalıştığı doğrulandı; ölçülmüş performans değerleri
üretilmedi, çünkü ölçümü yapacak adım ertelendi.

| # | Planlanan adım | Durum |
| --- | --- | --- |
| 1 | Metrik envanteri ve metrik boşluklarının kapatılması | Tam |
| 2 | Dashboard'lar | Tam |
| 3 | Alarm kuralları | **Kısmi** — eşik gerektirmeyen kurallar yazıldı, eşikliler ertelendi |
| 4 | Distributed tracing | Tam |
| 5 | Yük testi ve baseline | **Ertelendi** |
| 6 | SLO tanımları | **Ertelendi** |
| 7 | Canary ve simülasyon | **Ertelendi** |
| 8 | Faz kapanışı | Tam |

Dördü tam, biri kısmi, üçü ertelendi. Ertelemeler kazara değil; gerekçeleri beşinci başlıkta.

Fazın girişinde "asıl borç" diye yazılan madde kapanmadı: NFR tablosundaki performans
hedefleri hâlâ ölçülmemiş durumda. Faz bu borçla kapanıyor ve bunu kapatacak adım ileri bir
tarihe taşındı.

## 2. Yapılanlar

**Metrik envanteri.** Hangi metriğin var olduğunu, kimin ürettiğini, hangi soruyu
cevapladığını ve kimin kullandığını tutan tek kayıt açıldı. Envanterin tek kuralı belirleyici
oldu: tüketicisi olmayan metrik envantere girmez. Bu kural, faz boyunca panel ve alarm
listesinin kaynağı olarak çalıştı — panel uydurulmadı, envanterden çıkarıldı.

**Metrik boşluklarının kapatılması.** Faza girerken iki bileşen hiç metrik üretmiyordu ve
akışın sağlığını gösteren göstergeler hiçbir bileşende yoktu. Faz sonunda altı bileşenin
tamamı metrik gönderiyor; buna üç yeni gösterge eklendi: canlı yol gecikmesi, düşen konum
sayacı ve cihaz gecikmesi. Consumer lag için broker tarafına bir exporter eklendi.

**Yaşam sinyali.** Push modelinde `up` metriği olmadığı ve iki tüketici ile stream
uygulamasının HTTP portu bulunmadığı için, bileşenin ayakta olduğunu söyleyen bir sinyal yoktu.
Runtime metrikleri bu işi üstlendi: süreç yaşadığı sürece akıyorlar, kesilmeleri sessizliğin
kendisi oluyor.

**Tek sistem dashboard'u.** Dokuz satır, yirmi yedi panel. Akış ve yaşam sinyali satırı açık,
altı bileşen satırı ile altyapı ve log satırları kapalı. Akış satırı zincirin tamamını tek
bakışta veriyor: giren istek, Kafka'ya yazılan, veritabanına yazılan, consumer lag, canlı yol
gecikmesi ve düşen konum. Eski tek servislik dashboard kaldırıldı, panelleri buraya taşındı.

**Alarm kuralları.** Beş kural, repoda tek dosya, Grafana'nın kendi alarm motorunda. Hepsi
eşik gerektirmeyen kurallar: bileşenin susması, akışın durması, lag'in eğimi, sunucu hatasının
varlığı ve gereksinimin verdiği gecikme sınırı. Bildirim hedefi kurulmadı.

**Distributed tracing.** Faza girerken hiç trace üretimi yoktu. Faz sonunda zincir gateway'den
canlı veri servisine kadar tek trace olarak akıyor; trace deposu compose'a eklendi ve aynı
arayüzden okunuyor. Kafka üzerinden bağlam taşıma elle yazıldı — bir üretim, dört tüketim
noktası. İstemci tarafı kapsam dışı bırakıldı: ölçüm yalnızca backend uçları arasında.

## 3. Alınan kararlar

Bu fazda her mimari karar ayrı bir ADR olarak yazıldı; Faz 1'den farkı budur. Karar başlıkları:

| Konu | Neyi çözdü |
| --- | --- |
| Yaşam sinyali | Push modelinde `up` metriğinin olmaması |
| Metrik toplama ve etiket disiplini | Lag'in kaynağı ve araç kimliğinin asla etiket olmaması |
| Canlı yol gecikmesinin ölçümü | Gecikmenin nerede başlayıp nerede bittiği |
| Alarm kurallarının yeri ve eşik disiplini | Kuralın nerede duracağı ve eşiğin nereden geleceği |
| Distributed tracing | Trace deposu, Kafka'dan bağlam taşıma, örnekleme |

Üç karar, erteleme sonrası dayanağını kısmen yitirdi ve her birine bunu söyleyen bir not
düşüldü: canlı yol gecikmesinin bağımsız doğrulaması yapılmayacak, eşikli alarmlar
yazılmayacak, örnekleme oranı düşürülmeyecek.

## 4. Yol boyunca çıkan bulgular

Bunlar planlanmış işler değildi; ölçüm kurulurken ve çalışan sistemde sınanırken ortaya çıktı.

| Bulgu | Ne yapıldı |
| --- | --- |
| Trace bağlamını taşıyan varsayılan propagator, SDK kurulmadan **noop** davranıyor; başlık sessizce boş kalıyordu | W3C propagator'ı sabitlendi. **Bu kusuru test yakaladı**, kod okunarak görülmesi mümkün değildi: ne derleyici uyarıyor ne de çalışma anında hata çıkıyor |
| Gecikme histogramının varsayılan kovaları 5 saniyelik bütçe için kullanılamaz: 0–5 aralığı tek kova olduğu için p95, gerçek gecikme 0,25 saniyeyken ~4,75 saniye gösteriyordu | Kova sınırları elle verildi, 5 saniye sınırın kendisi yapıldı. Düzeltme sonrası p95 0,862 saniye. **Alarm da bu yüzden tetiklenemiyordu**; panel boş kalsa fark edilirdi, sayı ürettiği için fark edilmedi |
| Trace deposu asgari yapılandırmayla kurulunca Grafana'nın aramaları hata veriyordu: arayüz gRPC akışı açıyor, depo HTTP cevabı veriyordu | Akışın aynı port üzerinden sunulması açıldı |
| Grafana'nın trace sayfaları depodan oran ve hata sayısı hesaplaması istiyor, karşılığı olmayınca hata dönüyordu | Yalnızca yerel blok işlemcisi açıldı. Span metriklerini metrik deposuna basan işlemciler bilerek kapalı bırakıldı: oran ve hatanın zaten gerçek bir kaynağı var, ikincisi birinciyle çelişirdi |
| Beş entegrasyon testi kapsama oranına **tek satır eklemiyor**: CI'ın ölçtüğü oran, yalnızca birim testleriyle yerelde ölçülen oranla **birebir aynı** | Kayda geçirildi. Faz 1'de dört test için bulunan aynı olgu, test sayısı artınca da değişmedi |
| Konum birleştirme, gecikme metriğinde hayatta kalan yanlılığı üretiyor: pencere içinde yerine yenisi gelen konum hiç gönderilmediği için histograma da girmiyor, yük arttıkça kalanlar tazeleşiyor | Düşen konum sayacı zorunlu eşlikçi yapıldı ve iki panel yan yana kondu. Çalışan sistemde doğrulandı: 32 gönderilen, 13 teslim, 19 düşen |
| Runtime enstrümantasyon paketi, güncel .NET sürümlerinde kendi metriklerini üretmiyor; yalnızca platformun yerleşik ölçerini kaydediyor | Panel sorguları paketin değil platformun metrik adlarıyla yazıldı |
| Canlı veri servisinin tek HTTP rotası WebSocket olduğu için istek süresi histogramı istek süresini değil bağlantının açık kalma süresini ölçüyor | Giren istek panelinden çıkarıldı, trace tarafında HTTP enstrümantasyonu hiç açılmadı |
| Üç servise sağlık yoklaması düzenli aralıkla istek atıyor; istek grafiğinde servis başına sabit bir taban üretiyor | Kayda geçirildi, filtrelenmedi. Cihaz trafiği olmayan bu taban, okunurken akılda tutulmalı |
| Canlı yol gecikmesi yalnızca bir istemci bağlıyken kaydediliyor; durağan sistemde panel boş kalıyor | Arıza olmadığı kayda geçirildi. Sürekli veri basacak bileşen ertelendiği için bu durum fazın sonrasına kalıyor |
| Simülasyon scriptinde döngü iki kere duruyordu; script kendi çıktısında yanlış mesaj sayısı bildiriyordu | Gözden geçirmede bulundu ve düzeltildi |

İlk iki bulgu fazın en önemli çıktısı sayılabilir: ikisi de **sayı üreten ama yanlış sayı
üreten** ölçümlerdi. Boş panel fark edilir; dolu ama yanlış panel fark edilmez. Ölçüm kurmanın
asıl riski budur ve bu faz onu iki kez gösterdi.

## 5. Ertelenenler ve gerekçeleri

| Ertelenen | Gerekçe |
| --- | --- |
| **Yük testi ve baseline** | Tek makinede compose ile ölçülen sayı mimari hakkında değil o makine hakkında bilgi verir: broker, iki veritabanı, altı servis ve yük aracı aynı işlemciyi paylaşıyor. Ürün veri ve mimari olarak olgunlaşıp ayrı bir ortam tahsis edildikten sonra ele alınacak |
| **SLO tanımları** | Adımın kendi gerekçesi erteleme sebebi oldu: ölçülmeden yazılan SLO, ölçülmemiş NFR'nin ad değiştirmiş halidir. Gereksinimden türetmek mümkündü ama o, adımın reddettiği şeyin kendisi olurdu |
| **Canary ve simülasyon** | Yük testiyle birlikte ele alınacak; sürekli veri basmanın karşılığı, ölçülecek bir yük senaryosu olduğunda doğuyor |
| **Eşik gerektiren alarmlar** | Dayanacakları baseline üretilmedi. Makul değer atamak gündeme geldi ve bilinçli olarak vazgeçildi: tahmin edilmiş eşik, kaynağı unutulduğunda ölçülmüş eşik gibi okunur |

Hedef faz hiçbiri için kararlaştırılmadı. Bu bilinçli: erteleme koşula bağlandı, takvime değil.

## 6. Bilinçli olarak yapılmayanlar

| Yapılmayan | Gerekçe |
| --- | --- |
| **Alarm bildirim hedefi** | Kuralların doğru çalıştığı görülmeden gürültü dağıtmak olurdu |
| **Bir alarmın gerçekten tetiklendiğinin görülmesi** | Bileşen durdurmak veya akışı kesmek gerekiyordu; kuralların yüklendiği görüldü, tetiklendiği görülmedi |
| **İstemci tarafı izleme** | Tarayıcıya ayrı bir ölçüm altyapısı kurmak demekti; ölçüm backend uçları arasında tutuldu |
| **Trace'in sokete yazma anına kadar uzatılması** | Bağlantı isteğin kendisinden önce açık olduğu için o span isteğin çocuğu olamıyor; toplu gönderimde tek span birçok trace'e bağlanırdı. O son adımı gecikme histogramı ölçüyor |
| **Span metriklerinin metrik deposuna basılması** | Oran ve hatanın zaten gerçek bir kaynağı var; ikinci kaynak birinciyle çelişirdi |
| **Cihaz gecikmesinin kova sınırları** | Tüketicisi olmayan, bilinçli kabul edilmiş bir boşluk; aynı kova sorunu orada da duruyor ama kimse okumuyor |
| **Log panelinin bileşene göre bölünmesi** | Nasıl bölüneceği kullanıldıktan sonra belli olacak; şimdilik tek panelde |
| **Sağlık yoklaması gürültüsünün filtrelenmesi** | Tabanın varlığı biliniyor; filtre, ölçümü okumayı kolaylaştırmaktan çok gizler |
| **Ortak bir telemetri kütüphanesi** | Her servisin kendi Docker build bağlamı var; ortak kütüphane beş Dockerfile ile compose'u değiştirirdi. Mevcut kurulum bloğu da aynı şekilde her serviste tekrarlanıyor |

## 7. Kapanış sayıları

| | |
| --- | --- |
| İş commit'i | 4 (artı 3 merge) |
| Değişen dosya | 44 |
| Eklenen satır | 2885 |
| ADR | 5 |
| CI | Yeşil, süre yaklaşık 2 dakika |
| Test — .NET | 31 (26 birim + 5 entegrasyon) |
| Test — Java | 3 |
| Coverage — ingest-api | %73.28 satır, %82.69 dal (taban 73) |
| Metrik gönderen bileşen | **6 / 6** |
| Trace gönderen bileşen | **6 / 6** |
| Dashboard | 9 satır, 27 panel |
| Alarm kuralı | 5 (hepsi eşiksiz) |
| Envanter | 17 `var`, 12 `öneri`, 0 `eksik` |
| Compose servisi | 17 (fazda 2 yeni: lag exporter ve trace deposu) |
| Uçtan uca trace | 9 span, kopuk bağ yok |

## 8. Sonraki faza taşınan borç

1. **Performans hedefleri hâlâ ölçülmemiş.** Fazın girişinde asıl borç diye yazılan madde
   kapanmadı; ölçecek adım ileri bir tarihe taşındı.
2. **Canlı yol gecikmesinin bağımsız doğrulaması yok.** Ölçüm iki ayrı sürecin saatini
   çıkarıyor. Tek makinede sorun değil; servisler ayrı düğümlere dağıldığında saat kayması
   doğrudan ölçülen süreye karışır ve bunu yakalayacak bir şey yok. Dağıtım olgunluğu
   gündeme geldiğinde bu açık da gelir.
3. **Coverage payı 0,28 puan.** Taban 73, ölçülen 73,28. Bu kadar dar bir payda, ingest
   servisine eklenecek birkaç satır testsiz kod CI'ı kırar — iş yanlış olduğu için değil, pay
   bittiği için. Üç seçenek açık: payı kabul etmek, kurulum dosyalarını ölçümün dışına almak,
   tabanı bilinçli bir commit ile düşürmek. Hiçbiri seçilmedi.
4. **Elle yazılan bağlam taşıma unutulabilir.** Yeni bir Kafka üretim veya tüketim noktası
   eklendiğinde iki çağrı yazılmazsa zincir sessizce kopar; derleyici uyarmaz, test yoktur.
5. **Tüketici tarafındaki bağlam çıkarma kodunun testi yok.** O üç bileşende hiç test projesi
   bulunmuyor; bu, Faz 1'den devralınan test borcunun aynısı.
6. **Java agent'ın Kafka Streams kapsaması belirsiz.** Stream satırı bu yüzden JVM belleği ve
   broker'dan okunan lag ile kuruldu; agent'ın kendi istemci metriklerine panel bağlanmadı.
7. **Durağan sistemde dashboard boş görünüyor.** Sürekli veri basacak bileşen ertelendi; her
   bakışta "bozuk mu, sessiz mi" sorusu yeniden sorulacak.

## 9. Çalışma kurallarından sapmalar

- **Faz içinde teknik borç bırakmama.** Üç adım ve bir alarm grubu faz sınırında taşındı.
  Kural bunu "yalnızca faz sınırında, bilinçli olarak" kaydıyla zaten izin veriyor; bilinçli
  sayılması için yazılı olması gerekiyordu, bu rapor o kaydı oluşturuyor.
- **Adım 3 yarısıyla kapandı.** Alarm kuralları adımı Grup A ve Grup B olarak tanımlanmıştı;
  yalnızca Grup A yazıldı. "Alarm kuralları bitti" cümlesi beş kuralın hepsini ima ettiği için
  bu ayrımın yazılı kalması gerekiyor.
