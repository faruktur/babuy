# ADR-011: Alarm Kurallarının Yeri ve Eşik Disiplini

- **Durum:** Kabul edildi
- **Sonraki not:** Grup B süresiz ertelendi. Karar tablosundaki "yük testi baseline'ından sonra" kaydının
  dayanağı kalmadı: yük testi de ertelendi. Bugün yürürlükte olan yalnızca Grup A'dır; hata
  oranı yüzdesi, gecikme bütçeleri, mutlak lag sınırı ve düşen konum eşiği için alarm yok.

## Bağlam

Dashboard kuruldu ama dashboard yalnızca bakıldığı sürece çalışır. Gözetimin bakılmadan da
sürmesi için kural gerekiyor.

İki ayrı soru var. Birincisi kuralın nerede duracağı: Prometheus kendi rule dosyasını
değerlendirebiliyor, Grafana da provisioned alert'leri okuyabiliyor; ikisi de kuralı repoda
kod olarak tutuyor.

İkincisi ve daha zoru: **eşik nereden gelecek.** Yük testi henüz yapılmadı, yani sistemin
normalinin ne olduğu bilinmiyor. "Hata oranı yüzde şunu geçerse" cümlesinin bugün hiçbir
dayanağı yok. Uydurulmuş eşik iki şekilde zarar veriyor: ya sürekli çalıp güvenilirliğini
kaybediyor, ya da hiç çalmayıp var olmayan bir güvence hissi veriyor.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Kuralların yeri | Grafana provisioned alert; repoda tek YAML, provisioning klasörü zaten mount edildiği için yeni mount yok | Prometheus rule dosyası: bildirim için Alertmanager'ı yeni bir servis olarak getirir ve alarm durumu panellerden ayrı ikinci bir arayüzde kalır |
| Eşik disiplini | Alarmlar iki gruba ayrıldı. **Grup A** eşik gerektirmeyen kurallar, bu adımda yazıldı. **Grup B** sayı gerektirenler, yük testi baseline'ından sonra | Hepsini şimdi yazmak: altı kuralın dördünde uydurulmuş sayı olurdu |
| Yaşam sinyali | Beklenen bileşen listesi kuralın içinde açıkça yazılı | Dinamik keşif: hiç başlamamış bir bileşen ile hiç beklenmemiş bir bileşen aynı görünür, yani asıl yakalanması gereken durum görünmez |
| Lag kuralı | Mutlak değer değil **eğim** | Mutlak sınır: baseline gerektirir ve büyük ama sabit lag ile küçük ama tırmanan lag'i ayırt edemez — birincisi eritilen birikim, ikincisi olaydır |
| Hata kuralı | Yalnızca 5xx'in **varlığı** | Yüzde: baseline gerektirir. 4xx'i katmak: geçersiz ölçüm zaten 202 alıp kendi topic'ine gidiyor, buradaki 4xx bozuk çağıran demek, bozuk servis değil |
| Gecikme eşiği | Gereksinimin verdiği sayı | Ölçülen değerden türetmek: ölçüm henüz yok. Bu dosyadaki tek sayı, bizim koymadığımız sayı olduğu için duruyor |
| Bildirim hedefi | Yok; alarm durumu yalnızca arayüzde görünür | Bu fazda e-posta veya webhook kurmak: alarmların doğru çalıştığı görülmeden gürültü dağıtmak olur |

## Bedel

- Alarm durumu yalnızca Grafana'da duruyor. Kimse bakmazsa kimse görmez; bu fazda alarm
  "gözetim" değil, "kural yazılı ve değerlendiriliyor" demek.
- Grafana'nın alarm motoruna bağımlılık. Kurallar ileride Prometheus tarafına taşınacaksa
  format dönüşümü gerekir.
- Yaşam sinyalindeki bileşen listesi elle tutuluyor. Yeni bir servis eklendiğinde bu dosyaya
  da satır eklenmezse o servis sessizce kapsam dışında kalır.
- Eğim ölçümü gürültülüdür; 15 dakikalık bekleme süresiyle bastırılıyor. Bunun bedeli, 15
  dakikadan kısa süren gerçek bozulmaların bu kuralda görünmemesi.
- Grup B bugün boş. Hata oranı, gecikme bütçeleri ve mutlak lag sınırı için henüz alarm yok;
  bu boşluk bilinçli ve yük testine bağlı.
- Düşen konum için alarm yazılmadı. Yayım penceresi gereği durağan halde bile konum düştüğü
  için "sıfırdan büyükse" kuralı sürekli çalardı; eşiği normalin ölçülmesini bekliyor.

## Bu fazda yok

Bildirim entegrasyonları, alarm susturma ve bakım pencereleri, nöbet rotasyonu, alarm
yorgunluğunun ölçülmesi, kuralların Kubernetes üzerinde yönetilmesi.
