# Gereksinimler

Yalnızca ilk dikey kesiti bağlar; kesit genişledikçe bu dosya da genişler. Hedefler kesitin
kabul ölçütü değil — hangi hedefin gerçekten ölçüldüğü durum kolonunda duruyor.

## Fonksiyonel (FR)

| # | Gereksinim | Kabul ölçütü | Durum |
| --- | --- | --- | --- |
| FR-1 | Araç; `vehicle_id`, zaman damgası, konum (lat/lon) ve hızı tek bir request ile gönderir. | Simülasyon scripti tek POST ile mesaj gönderir, yanıt 202. | Karşılandı |
| FR-2 | Kabul edilen her mesaj kalıcı olarak saklanır. | Gönderilen mesaj sayısı kadar satır `measurements` tablosunda görünür. | Karşılandı |
| FR-3 | Hızı 120 km/s üzerinde olan mesaj için alarm üretilir. | 137 km/s mesajı `alarms` tablosunda tek `SPEED_LIMIT` satırı oluşturur. | Karşılandı |
| FR-4 | Arayüz, aracın son konumunu haritada gösterir. | Marker haritada görünür ve yeni ölçümle yer değiştirir. | Karşılandı |
| FR-5 | Arayüz, üretilen alarmları listeler. | Üretilen alarm listede satır olarak görünür. | Karşılandı |
| FR-6 | Konum ve alarm arayüze, sayfa yenilenmeden canlı düşer. | Abonelik sonrası snapshot, ardından delta mesajları sayfa yenilenmeden gelir. | Karşılandı |

## Fonksiyonel olmayan (NFR)

| # | Kalite özelliği | Hedef | Ölçüm yöntemi | Durum |
| --- | --- | --- | --- | --- |
| NFR-1 | Performans (gecikme) | Kabul yanıtı 100 ms altında döner, işleme asenkron sürer. | Ingest endpoint'inin yanıt süresi dağılımı (p99). | Ölçülmedi |
| NFR-2 | Dayanıklılık (veri kaybı) | Kabul yanıtı dönen mesaj kaybolmaz. | Broker onayı beklenerek 202 dönülüyor, satır yazıldıktan sonra offset commit ediliyor. Kesinti senaryosu denenmedi. | Tasarımla karşılanıyor |
| NFR-3 | Performans (uçtan uca) | Mesajın gelişinden arayüzde görünmesine kadar 5 saniyeyi aşmaz. | Canlı veri servisindeki gecikme histogramı; alarm kuralı bu sayıya bağlı. | Ölçülüyor, baseline yok |
| NFR-4 | Ölçeklenebilirlik | Hedef yük 20.000 msg/s. | Yük testi. | Kesitte hedef değil |
| NFR-5 | İşletilebilirlik | Sistemin tamamı tek komutla ayağa kalkar; makine başına bir kez `deploy/.env` doldurulur. | Boş volume ile `down -v` sonrası tek komutla kalkış; container'lar sağlıklı, şema ve topic'ler oluşmuş, senaryo uçtan uca akıyor. | Ölçüldü |

Ölçülmemiş hedef iddiadır. NFR-1 ve NFR-3 için gerçek sayı yük testi yapıldığında çıkar.

## Kapsam dışı

Hata ve yeniden deneme senaryoları, veri doğrulama kurallarının genişletilmesi, alarm yönetimi
(onaylama, kapatma, susturma), geçmiş veri sorgulama, birden fazla alarm tipi, kimlik ve yetki,
erişilebilirlik (availability) hedefi, RTO/RPO, güvenlik gereksinimleri, çoklu bölge,
SLO tanımları.
