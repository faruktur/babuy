# ADR-005: Canlı Veri Yolu

- **Durum:** Kabul edildi

## Bağlam

Alarm ve konumun arayüzde canlı görünmesi gerekiyor (FR-4). Kesitte tek araç ve tek kural var,
ama bu katman en hızlı büyüyecek yer: dashboard tipleri çoğalacak (tek araç takibi, filo listesi,
harita viewport'u, bölge özeti), kullanıcı sayısı ve eşzamanlı bağlantı sayısı artacak.

İki yük birbirinden bağımsız ölçekleniyor:

```
hesap katmanı     → veri hacmiyle büyür    (msg/s)
dağıtım katmanı   → bağlantı sayısıyla büyür (client × abonelik × mesaj/sn)
```

Hedef yük 20.000 msg/s (NFR-4) hesap katmanı için küçük; dağıtım katmanında asıl baskı
**dışa doğru çoğaltma** (fan-out). Bu ADR dağıtım katmanının kararlarını kapsıyor.

Kararlar "tek dashboard tipi" varsayımına göre değil, dashboard tipi eklenebilecek şekilde alındı.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Okuma modeli sayısı | Bir değişmez olay günlüğünden beslenen **çok sayıda okuma modeli** (CQRS). Sözleşme topic; servis değil | Tek genel amaçlı sorgu modeli: her yeni dashboard tipi mevcut modeli esnetir, sonunda hiçbirine iyi hizmet etmez |
| Kesitteki okuma modelleri | ① alarm akışı (topic), ② araç → son konum (tablo), ③ alarm geçmişi (tablo) | Hepsini aynı anda kurmak: ④ bbox ve ⑤ hücre özeti coğrafi indeks ve pencereli toplulaştırma gerektiriyor, kesit için gereksiz |
| Taşıma | WebSocket | SSE: tek yönlü; abonelik tarifi için ayrı bir POST kanalı gerekir, bağlantı ile abonelik ömrü ayrışır. İlk değerlendirmede SSE önerilmişti, abonelik protokolü netleşince değiştirildi |
| Protokol biçimi | **Tek fiil, büyüyen filtre sözlüğü**: `subscribe` + `what`/`where`/`how` | Endpoint/mesaj tipi başına abonelik: yeni dashboard tipi = yeni mesaj tipi = client ve servis birlikte değişir. Filtre şeklinde protokolde yeni tip, filtreye yeni alan demek |
| İlk durum | **Snapshot + delta**: abonelik anında okuma modelinden o anki durum, ardından değişimler | Yalnızca delta: client boş ekranla başlar, hareketsiz araç hiç görünmez. Yalnızca periyodik sorgu: gecikme ve gereksiz yük |
| Sıra | subscribe → tamponla → snapshot → tamponu boşalt | Önce snapshot sonra abonelik: arada geçen olaylar kaybolur |
| İki akışın ayrımı | `position` son-değer-kazanır (seq yok, conflation var); `alarm` append-only (seq var, tekilleştirme anahtarı var, beklemeden gönderilir) | İkisine aynı muamele: konuma seq koymak gereksiz maliyet, alarmı conflate etmek veri kaybı |
| Hız uyumlama | **Conflation**: pencere içinde araç başına son değer tutulur (`how.everyMs`, varsayılan 1000) | Batching (tüm mesajları biriktirip topluca gönderme): gecikmeyi azaltmaz, hacmi azaltmaz. Conflation hacmi araç sayısıyla sınırlar |
| Kafka tüketimi | **Instance başına kendi consumer group'u**; her instance tüm partition'ları okur. `auto.offset.reset = latest`, offset commit edilmez | Partition'lara bölüşüp Redis üzerinden yönlendirme: bir instance'a bağlı client'ın verisi başka instance'a düşer, araya ikinci bir veri yolu ve yeni bir bağımlılık girer |
| Abonelik durumu | Bellekte, ömrü bağlantının ömrü kadar | Kalıcı abonelik defteri: bağlantı koptuğunda silinmesi gereken kayıt, çöp toplama ve tutarsızlık kaynağı. Bağlantı zaten koptuğunda abonelik de anlamsız |
| BFF | BFF client'a **bağlantı tarifi** verir (adres + çözülmüş filtreler); client `live-data`'ya doğrudan bağlanır | BFF'in WebSocket'i proxy'lemesi: her mesaj fazladan bir hop ve BFF bağlantı sayısıyla ölçeklenmek zorunda kalır. BFF şekillendirir, taşımaz |
| Yazma noktası | `vehicle_last_position` upsert'ünü `measurement-consumer` yapar | Ayrı bir consumer: aynı topic'i ikinci kez okumak, iki servisin aynı veriyi yazması |
| Gecikmiş mesaj | Upsert koşullu: `where excluded.measurement_time > vehicle_last_position.measurement_time` | Koşulsuz upsert: at-least-once teslimatta eski bir mesaj güncel konumu geri alır, araç haritada geriye zıplar |

## Neden Redis şimdi değil

Önceki değerlendirmede abonelik yönlendirmesi için Redis vardı. Kesitte gerekmiyor çünkü her
instance tüm akışı okuduğunda yönlendirmeye ihtiyaç kalmıyor — eşleştirme bellekte, aboneliğin
yanında yapılıyor. Kafka Streams'teki `GlobalKTable` ile aynı mantık: durumu bölmek yerine
her yerde bulundurmak.

Tetikleyici: **instance başına tüm akışı okumanın maliyeti, bağlantı başına fan-out maliyetini
geçtiğinde.** Yani instance sayısı arttıkça aynı 20.000 msg/s'i N kere tüketmek anlamsızlaşır.
O noktada partition'lara bölüşme + yönlendirme veri yolu geri gelir. Önce değil.

## Düzeltilen bir varsayım

"Hot partition servis başına ölçekleme ile çözülür" doğru değil: bir partition, bir consumer
group içinde tam olarak bir consumer tarafından okunur. Instance eklemek o partition'ın yükünü
bölmez. Bu sezgi **dağıtım katmanı** için doğru (bağlantıları load balancer dağıtır, eşitsiz
dağılım sorun değil), **tüketim katmanı** için yanlış. Seçilen tasarımda tüketim tarafında
partition sahipliği zaten yok — her instance hepsini okuyor — dolayısıyla sorun bu kesitte
ortaya çıkmıyor.

## Bedel

- Her `live-data` instance'ı tüm akışı tüketiyor: instance sayısıyla çarpan bir tüketim maliyeti.
- Yeniden başlayan instance'ta client'ların yeniden abone olması gerekiyor; kurtarılan durum yok.
- `position` akışında kaçan güncelleme tespit edilemiyor; bir sonraki ölçümün düzeltmesine güveniliyor.
- Conflation penceresi kadar gecikme ekleniyor (varsayılan 1 sn).
- Okuma modeli sayısı arttıkça aynı veri birden fazla yerde tutuluyor; tutarlılık sonunda sağlanıyor,
  anında değil.
- `alarm` aboneliğinde boş `where` tüm filo demek; araç sayısı büyüdüğünde bu esneklik sınırlanmak
  zorunda kalacak.

## Bu kesitte yok

Yavaş client'a karşı bağlantı başına kuyruk ve taşma davranışı, abonelik tekilleştirme (aynı
filtreye birden fazla client), yeniden bağlanma fırtınası önlemleri, bbox aboneliği ve coğrafi
indeks, hücre bazlı toplulaştırma ve ızgara seviyesi (H3/S2/geohash) kararı, Redis, instance'lar
arası yönlendirme veri yolu, yetki ve kişiselleştirme, partition sayısı ve yük testi.
