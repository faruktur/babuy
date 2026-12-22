# ADR-009: Metrik Toplama Yöntemi ve Etiket Disiplini

- **Durum:** Kabul edildi

## Bağlam

Uygulama metrikleri OTLP ile push ediliyor ve Prometheus'un scrape listesi boştu. Bu model
tek başına bir boşluk bırakıyor: **consumer lag**. Lag'i broker biliyor, istemciler kendi
gecikmelerini bildirmiyor. Akış sağlığının en önemli göstergesi, push eden hiçbir bileşenin
bilmediği bir sayı.

İkinci konu etiketler. Sistem araç bazlı veri taşıyor ve ilk refleks "araç başına metrik"
olmak. Hedef yük 20.000 mesaj/s ve araç sayısı buna paralel büyüyor; araç kimliğinin etiket
olması, metrik deposunda araç sayısı kadar zaman serisi demek.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Genel model | Push ve scrape **birlikte** yürür. Uygulama metrikleri OTLP ile push edilir, yalnızca broker tarafı scrape edilir | Tek model seçmek: her şeyi scrape'e çevirmek iki worker'a sırf ölçüm için HTTP sunucusu ekletir; her şeyi push'ta bırakmak lag'i tamamen dışarıda bırakır |
| Lag'in kaynağı | Compose'a `kafka-exporter`, Prometheus'a tek scrape job'ı. Uygulama kodu yazılmadı | Tüketicilerin kendi lag'ini hesaplayıp yayınlaması: aynı mantık üç yerde tekrar eder ve yine broker'a sormak gerekir |
| Exporter sürümü | Sabitlendi | `latest`: metrik adları sürümle değişir, dashboard sessizce boşalır |
| Etiket kardinalitesi | Araç kimliği **asla** etiket olmaz. Etiket yalnızca değer kümesi sınırlı olan şeyler için: topic, akış türü, sonuç durumu | Araç bazlı etiket: araç sayısı kadar zaman serisi, hedef yükte metrik deposunu bitirir |
| Araç bazlı sorular | Veritabanının işi | Metriklerden cevaplamak: yukarıdaki kardinalite bedeli |
| İsimlendirme | OpenTelemetry semantic convention; karşılığı olmayan metrikte birim adın sonunda | Kendi adlandırma düzenimiz: convention'a dönerken her dashboard yeniden yazılır |

## Bedel

- İki toplama modeli bir arada: "bu metrik nereden geliyor" sorusunun cevabı artık metriğe
  göre değişiyor. Karar burada yazılı olmasa her bileşende yeniden tartışılırdı.
- Prometheus artık hem OTLP alıcısı hem scrape eden; iki yolun da ayakta olması gerekiyor.
- `kafka-exporter` bir container daha; broker'a sürekli metadata sorgusu atıyor.
- Kardinalite kuralı bazı soruları metriklerden cevaplanamaz kılıyor. Hangi aracın verisinin
  düştüğü metrikten sorulamaz, yalnızca kaç tanesinin düştüğü sorulabilir.

## Bu fazda yok

Metrik saklama süresi ve downsampling, Prometheus'un kendi yüksek erişilebilirliği, exporter'ın
Kubernetes'e taşınması, metrik başına maliyet ölçümü.
