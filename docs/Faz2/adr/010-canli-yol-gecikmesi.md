# ADR-010: Canlı Yol Gecikmesinin Ölçümü

- **Durum:** Kabul edildi
- **Sonraki not:** Bu kararın "bağımsız doğrulama" ayağı karşılıksız kaldı: doğrulamayı yapacak canary
  bileşeni faz kapanışında ertelendi. Ölçüm iki ayrı sürecin saatini çıkarmaya devam ediyor
  ve bunu sınayan bir şey yok. Tek makinede sorun değil; servisler ayrı düğümlere dağıldığında
  saat kayması doğrudan ölçülen süreye karışır ve fark edilmez.

## Bağlam

NFR-3, mesajın gelişinden arayüzde görünmesine kadar geçen süreye bir üst sınır koyuyor ve bu
hedef "Ölçülmedi" durumunda duruyordu. Ölçebilmek için üç belirsizliğin giderilmesi gerekti.

**Birincisi, sürenin nerede başladığı.** Cihazın gönderdiği `measurementTime` cihazın kendi
saatinden geliyor; saat kayması ve şebeke gecikmesi bu değerin içinde. Hedefin ölçtüğü süre
bu değil, isteğin sunucuya vardığı andan itibaren geçen süre.

**İkincisi, sürenin hangi yolda geçtiği.** Canlı veri servisi Kafka'yı doğrudan dinliyor;
veritabanına yazan tüketici ayrı bir kol. Yani hedefin ölçtüğü yol veritabanından geçmiyor.

**Üçüncüsü, sürenin nerede bittiği.** Konum güncellemeleri istemcinin istediği pencere kadar
biriktirilip toplu gönderiliyor, alarmlar ise geldiği anda. İstemciye giden kuyruk sınırsız,
yani yavaş bir istemcide mesajlar kuyrukta bekliyor.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Başlangıç anı | `ingestionTime`: isteğin ingest servisine vardığı an, middleware ile pipeline'ın başında damgalanır | Kafka'ya yazılırken damga koymak: model binding, doğrulama ve serileştirme ölçümün dışında kalır, yük altında bu aralık büyür ve gecikme olduğundan düşük görünür |
| Damganın taşınması | Kafka kaydının kendi zaman damgası alanı | Mesaj gövdesine alan eklemek: olay sözleşmesi kırılır, üç tüketici birden etkilenir. Başlık (header) eklemek: gövdeyi kırmaz ama kaydın hazır alanı dururken ikinci bir yol açar |
| Bitiş anı | Mesajın istemci soketine yazıldığı an | Kafka'dan okuma anı: daha ucuz, ama yayım penceresini ve yavaş istemcinin kuyrukta bekleyişini kapsam dışı bırakır — kuyruk sınırsız olduğu için bu bekleyiş görünmeden büyüyebilir |
| Ölçüm birimi | Mesaj başına değil **kayıt başına** gözlem; bir konum paketi birçok aracı taşır | Paket başına tek gözlem: paketin içindeki dağılım kaybolur |
| Akış ayrımı | Konum ve alarm ayrı etiketlenir | Tek histogram: yayım penceresi alarm gecikmesini de yüksek gösterir, iki farklı tasarım tek sayıda erir |
| Düşen kaydın sayılması | Gecikme histogramının yanına düşen konum sayacı | Yalnızca gecikme: pencere içinde yerine yenisi gelen konum hiç gönderilmediği için histograma da girmez; yük arttıkça daha çok mesaj düşer, kalanlar daha taze olur ve **metrik sistem bozulurken iyileşir** |
| Tarayıcı render'ı | Kapsam dışı | Ölçmek tarayıcı tarafında ayrı bir telemetri altyapısı gerektirir; soketten sonrası yerel ve hedef bütçenin yanında milisaniye mertebesinde |
| Kova sınırları | Elle verilir; **5 saniye sınırın kendisidir**, altında yayım penceresine göre kademelenir | Varsayılan kovalar: 0–5 saniye aralığı tek kova olduğu için p95, gerçek gecikme 0,25 saniyeyken ~4,75 saniye gösteriyordu. Bütçe alarmı da bu yüzden pratikte tetiklenemiyordu |
| Bağımsız doğrulama | Canary bileşeni, isteği kendi atıp sonucu kendi alarak tek saatle ölçer | Yalnızca servis içi ölçüme güvenmek: iki sürecin saatini çıkarıyor, dağıtık kurulumda saat kayması doğrudan sayıya giriyor |

## Bedel

- Kova sınırları sabitlendiği için **değiştirmek ucuz değil.** Sınırlar değişince eski ve yeni
  seriler bir süre yan yana durur; iki farklı kova düzeni aynı sorguda toplandığında histogram
  tutarsız olur ve yüzdelik dilim sorgusu sayı yerine `nan` döner. Eski örnekler bayatlayana
  kadar panel ve alarm okunmaz durumda kalır.
- Ölçüm **topic ayarına bağımlı hale geldi.** Kayıt damgası yalnızca `message.timestamp.type`
  `CreateTime` kaldığı sürece producer'ın yazdığı değeri korur; `LogAppendTime`'a çevrilirse
  broker damgayı kendi saatiyle ezer ve başlangıç anı sessizce kayar. Topic'ler as-code
  tarafında bu ayara dokunulursa ölçüm bozulur, hata vermez. Bir entegrasyon testi broker'a
  karşı bu davranışı doğruluyor.
- `ingestionTime` abone katmanına kadar taşınmak zorunda; iki veri tipine birer alan eklendi.
  Alanlar serileştirmenin dışında tutuldu, yani arayüzün gördüğü mesaj biçimi değişmedi, ama
  artık "istemciye gitmeyen alan" diye bir kategori var.
- Servis içi ölçüm iki ayrı sürecin saatini çıkarıyor. Tek makinede sorun değil; servisler
  ayrı düğümlere dağıldığında saat senkronuna bağımlı hale gelir. Negatif çıkan fark
  kaydedilmiyor, yani saat kayması ölçümü sessizce eksiltebilir.
- Veritabanından okunan ilk durum mesajlarının varış anı yok ve ölçümün dışında kalıyor;
  histogram yalnızca canlı akışı temsil ediyor.
- Gecikme ile düşen kayıt iki ayrı metrik: biri diğeri olmadan okunursa tablo tersine döner.
  Bu bağ yalnızca dokümanda duruyor, araçta zorlanmıyor.

## Bu fazda yok

Tarayıcı tarafı ölçüm, hedefin SLO'ya çevrilmesi, yük altında ölçülmüş gerçek dağılım, saat
senkronu gereksiniminin tanımlanması, yayım penceresinin gecikmeye katkısının ayrı ölçülmesi.
