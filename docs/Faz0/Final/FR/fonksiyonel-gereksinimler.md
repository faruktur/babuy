# Fonksiyonel Gereksinimler — İlk Dikey Kesit

Yalnızca ilk kesiti bağlar. Sistemin tamamının gereksinim listesi değil; kesit genişledikçe
yeni fazın kendi listesi yazılır.

## Gereksinimler

| # | Gereksinim | Kabul ölçütü | Durum |
| --- | --- | --- | --- |
| FR-1 | Araç; `vehicle_id`, zaman damgası, konum (lat/lon) ve hızı tek bir request ile gönderir. | Simülasyon scripti tek POST ile mesaj gönderir, yanıt 202. | Karşılandı |
| FR-2 | Kabul edilen her mesaj kalıcı olarak saklanır. | Gönderilen mesaj sayısı kadar satır `measurements` tablosunda görünür. | Karşılandı |
| FR-3 | Hızı 120 km/s üzerinde olan mesaj için alarm üretilir. | 137 km/s mesajı `alarms` tablosunda tek `SPEED_LIMIT` satırı oluşturur. | Karşılandı |
| FR-4 | Arayüz, aracın son konumunu haritada gösterir. | Marker haritada görünür ve yeni ölçümle yer değiştirir. | Karşılandı |
| FR-5 | Arayüz, üretilen alarmları listeler. | Üretilen alarm listede satır olarak görünür. | Karşılandı |
| FR-6 | Konum ve alarm arayüze, sayfa yenilenmeden canlı düşer. | Abonelik sonrası snapshot, ardından delta mesajları sayfa yenilenmeden gelir. | Karşılandı |

## Kapsam dışı

Hata ve yeniden deneme senaryoları, veri doğrulama kurallarının genişletilmesi, alarm yönetimi
(onaylama, kapatma, susturma), geçmiş veri sorgulama, birden fazla alarm tipi, çoklu araç
takibi, kimlik ve yetki.
