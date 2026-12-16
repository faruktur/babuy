# Gereksinimler — İlk Dikey Kesit

Yalnızca ilk kesiti bağlar. Sistemin tamamının gereksinim listesi değil; kesit genişledikçe
bu dosya da genişler.

## Fonksiyonel (FR)

| # | Gereksinim |
|---|---|
| FR-1 | Araç; `vehicle_id`, zaman damgası, konum (lat/lon) ve hızı **tek bir request** ile gönderir. |
| FR-2 | Kabul edilen her mesaj kalıcı olarak saklanır. |
| FR-3 | Hızı 120 km/s üzerinde olan mesaj için alarm üretilir. |
| FR-4 | Arayüz, aracın son konumunu haritada gösterir. |
| FR-5 | Arayüz, üretilen alarmları listeler. |
| FR-6 | Konum ve alarm arayüze, sayfa yenilenmeden canlı düşer. |

## Fonksiyonel Olmayan (NFR)

| # | Gereksinim |
|---|---|
| NFR-1 | Ingest cihazı bekletmez: kabul yanıtı 100 ms altında döner, işleme asenkron sürer. |
| NFR-2 | Kabul yanıtı dönen mesaj kaybolmaz. |
| NFR-3 | Mesajın gelişinden arayüzde görünmesine kadar geçen süre 5 saniyeyi aşmaz. |
| NFR-4 | Hedef yük 20.000 msg/s'dir; ilk kesitin bu yükü karşılama zorunluluğu yoktur. |
| NFR-5 | Sistemin tamamı tek komutla ayağa kalkar. |

## Bu kesitte yok

Hata/yeniden deneme senaryoları, veri doğrulama kuralları, alarm yönetimi (onaylama/kapatma),
geçmiş veri sorgulama, çoklu alarm tipi.
