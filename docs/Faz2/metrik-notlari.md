# Metrik Notları

Envanter tablolarının arkasındaki gerekçe: hangi kurala göre satır açılıyor, ölçümün sınırı
nerede bitiyor, hangi soru hâlâ cevapsız.

## Kurallar

1. **Tüketicisi olmayan metrik envantere girmez.** Her satırın bir panel, alarm kuralı veya SLI
   karşılığı olmalı; "ileride lazım olur" gerekçe sayılmaz. Tek istisna bilinçli kabul edilmiş
   boşluktur: tüketici sütunu boş kalır ve bunun bilerek böyle olduğu yazılır.
2. **Araç kimliği asla etiket olmaz.** Etiket, değer sayısı sınırlı şeyler içindir: topic,
   servis, sonuç durumu. Araç bazlı soru veritabanının işidir; 20.000 aracın etiket olarak
   yazılması metrik deposunu bitirir.
3. **İsimlendirme OpenTelemetry semantic convention'a uyar.** Karşılığı olan bir convention
   varsa kendi ad uydurulmaz.
4. **Birim ada yazılır.** Süre ölçen metrik saniye cinsindendir ve adının sonu bunu söyler:
   convention'da karşılığı varsa `.duration`, yoksa `.delay`.
5. **Kod adı ile sorgu adı ayrıdır.** Kodda nokta ile yazılan ad Prometheus tarafında alt
   çizgiye döner, sayaçlara `_total` eki gelir. Envanter kod adını yazar, sorgu adı bundan
   türetilir.

## Envanterin tek dosya olması

Envanterden sorulan soruların çoğu bileşen üstüdür: "bu SLI'ın metriği var mı", "aynı şeyi iki
bileşen farklı adla mı sayıyor", "tüketicisi olmayan metrik hangisi". Bileşen başına ayrı dosya
bu soruların her birini altı dosya açmaya çevirir. Bir bileşenin listesi tek ekrana sığmaz hale
gelirse bölme o zaman konuşulur.

## Canlı yolun sınırları

NFR-3'ün ölçüldüğü yol **veritabanından geçmez**: canlı veri servisi Kafka'yı doğrudan dinler,
depolama ayrı bir koldur.

```
istek → gateway → ingest → Kafka → canlı veri servisi → WebSocket → tarayıcı
                             └→ depolama kolu (bu yolun dışında)
```

- **Başlangıç:** `ingestionTime` — ingest servisinin isteği aldığı an, sunucu saatinden okunur.
  Kafka kaydının kendi zaman damgası bu anı zaten taşır, mesaj biçimi değişmez.
- **Bitiş:** mesajın istemci soketine yazıldığı an.
- **Kapsam dışı:** soketten sonraki tarayıcı render'ı. Yerel bir adım olduğu ve hedef bütçenin
  yanında milisaniye mertebesinde kaldığı için ölçülmüyor; ölçmek tarayıcı tarafında ayrı bir
  altyapı gerektirir.

**Neden soket, neden Kafka'dan okuma anı değil.** Okuma anında ölçmek daha ucuz olurdu ama
yayım penceresini ve yavaş istemciden doğan bekleyişi kapsam dışı bırakırdı; istemciye giden
kuyruk sınırsız olduğu için yavaş istemcide mesaj kuyrukta bekler ve okuma anındaki ölçüm bunu
hiç görmez. Ölçüm soket noktasına taşındığı için `ingestionTime` kayıttan alınıp abone
katmanına kadar taşınır. Taşınan alan istemciye gönderilen gövdeye girmez, yani arayüzün
gördüğü mesaj biçimi değişmez.

**Konum ile alarm aynı değildir.** Alarm geldiği anda gönderilir, konum ise istemcinin istediği
yayım penceresi kadar biriktirilir; varsayılan pencere 1 saniye, taban 100 milisaniye. Konumun
gecikmesi tasarımı gereği alarmdan yüksektir ve bu farkın kaynağı arıza değil, bilinçli bir
karardır. Tek histogramda birleştirilirse yayım penceresi alarm gecikmesini de yüksek gösterir;
akış türü etiketi bu yüzden zorunludur.

**Biriktirme sırasında eskiyen konum düşürülür.** Aynı araç için pencere içinde ikinci bir
ölçüm gelirse birincinin yerine geçer ve birinci hiç gönderilmez. Gecikme histogramı yalnızca
gerçekten gönderilen mesajları görür. Düşen konum sayacı olmadan gecikme metriği tek başına
yanıltıcıdır: yük arttıkça daha çok mesaj düşer, geriye kalanlar daha taze olur ve metrik
**sistem bozulurken iyileşir**. Veritabanından okunan ilk durum mesajlarının `ingestionTime`'ı
yoktur, gecikme ölçümünün dışında kalırlar.

## Bileşen notları

**ingest-api.** Geçersiz ölçümün oranı için ayrı metrik gerekmiyor: `measurements.published`
geçerli ve geçersiz topic'i `topic` etiketiyle zaten ayırıyor, oran bu etiketten türüyor. Cihaz
gecikmesinin yeri de burası, çünkü `measurementTime` ile `ingestionTime` yalnızca bu serviste
aynı anda biliniyor. Performans değil veri kalitesi göstergesi olduğu için sinyali ayrı,
tüketicisi bilerek boş.

**measurement-consumer.** Mevcut sayaç yalnızca gerçekten yazılan satırı sayıyor; anahtarın geri
çevirdiği yinelenen kayıt hiçbir yerde görünmüyor. Buradaki gecikme **saklama gecikmesidir**:
depolama kolunun sağlığını gösterir, NFR-3'ün ölçtüğü süre değildir.

**alarm-stream.** Metrikler OTel Java agent ile, uygulama koduna dokunulmadan dışarı çıkıyor;
agent hem JVM'in kendi sayaçlarını hem Kafka istemcisinin metrik kaydını okuyor. Agent'ın Kafka
Streams'e özgü metrikleri ne kadar kapsadığı çalışan sistemde doğrulanmadı: JVM tarafı kesin,
Streams tarafı agent'ın istemci köprüsüne bağlı. İstemci metriklerinin tüketicisi bu yüzden
henüz boş, stream satırı şimdilik JVM belleği ve broker'dan okunan lag ile kuruldu.

**live-data.** WebSocket bağlantısı HTTP istek histogramında tek bir uzun istek olarak görünür;
arayüze akan veri bu metrikten okunamaz.

**Altyapı.** Consumer lag, akış sağlığının tek en önemli göstergesi: pipeline'ın geride kalıp
kalmadığı başka hiçbir metrikten anlaşılmıyor. Sistemde Prometheus'un scrape ettiği tek kaynak
budur, geri kalan her şey push eder.

**Canary.** Faz planının yedinci adımında gelen bileşen. Tek saat kullandığı için NFR-3'ün asıl
ölçüm kaynağıdır; servis içindeki ölçümün doğru söyleyip söylemediğini bağımsız olarak gösterir.

## Karara bağlananlar

- Yaşam sinyali runtime instrumentation ile üretiliyor.
- Metrik toplama push ve scrape birlikte yürüyor; scrape edilen tek kaynak broker.
- Canlı yol gecikmesi soket yazımında ölçülüyor.
- Cihaz gecikmesi kabul edilmiş boşluk olarak, tüketicisiz duruyor.

## Açık sorular

- Düşen konum sayacı araç bazında ayrıştırılmadan yeterli mi? Hangi aracın konumunun düştüğü
  etiketle sorulamaz; kardinalite kuralı buna izin vermiyor.
- Saklama gecikmesi ve DB işlem süresi bu fazda mı ölçülecek, yoksa dashboard kurulduktan
  sonraki tura mı kalacak?
- Java agent'ın Kafka Streams metriklerini ne kadar kapsadığı çalışan sistemde görülmeden stream
  paneli tasarlanamaz.
