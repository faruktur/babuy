# Fonksiyonel Olmayan Gereksinimler — İlk Dikey Kesit

Yalnızca ilk kesiti bağlar. Hedefler kesitin kabul ölçütü değil; hangi hedefin gerçekten
ölçüldüğü durum kolonunda açıkça duruyor.

## Gereksinimler

| # | Kalite özelliği | Hedef | Ölçüm yöntemi | Durum |
| --- | --- | --- | --- | --- |
| NFR-1 | Performans (gecikme) | Kabul yanıtı 100 ms altında döner, işleme asenkron sürer. | Ingest endpoint'inin yanıt süresi dağılımı (p99). | Ölçülmedi |
| NFR-2 | Dayanıklılık (veri kaybı) | Kabul yanıtı dönen mesaj kaybolmaz. | Broker onayı beklenerek 202 dönülüyor, satır yazıldıktan sonra offset commit ediliyor. Kesinti senaryosu denenmedi. | Tasarımla karşılanıyor |
| NFR-3 | Performans (uçtan uca) | Mesajın gelişinden arayüzde görünmesine kadar 5 saniyeyi aşmaz. | Gönderim zamanı ile arayüzde görünme zamanı arasındaki fark. | Ölçülmedi |
| NFR-4 | Ölçeklenebilirlik | Hedef yük 20.000 msg/s. | Yük testi. | Kesitte hedef değil |
| NFR-5 | İşletilebilirlik | Sistemin tamamı tek komutla ayağa kalkar. | Boş volume ile `down -v` sonrası tek komutla kalkış; container'lar sağlıklı, şema ve topic'ler oluşmuş, senaryo uçtan uca akıyor. | Ölçüldü |

Ölçülmemiş hedef iddiadır. NFR-1 ve NFR-3 için gerçek sayı, ölçüm ve yük testi fazında çıkacak.

## Kapsam dışı

Erişilebilirlik (availability) hedefi, kurtarma süresi (RTO/RPO), güvenlik gereksinimleri,
çoklu bölge, SLO tanımları ve sürekli ölçüm.
