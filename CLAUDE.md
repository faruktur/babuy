# Proje: Canlı Araç Takip ve Alarm Sistemi

Dünyanın çeşitli yerlerinde hareket halindeki araçların **tek bir request** ile gönderdiği
konum ve metrik verisini alan, kaydeden, üzerinden alarm üreten ve arayüzde canlı gösteren sistem.

[Yüksek Trafikli Yazılım ](https://robotdreams.com.tr/course/46-yueksek-trafikli-yazilim-mimarisi)kursu içerik olarak bu projeye referanstır.

## Ana Akış

```
Cihaz → Ingest API → Kafka → PostgreSQL/TimescaleDB
                       └→ Kafka Streams (alarm üretimi) → Arayüz (konum + metrik + alarm)
```

## İlk Dikey Kesit

Tek bir ince dilim uçtan uca çalışır hale getirilir; genişletme sonra gelir.

- **Veri:** tek araç, tek mesaj → konum (lat/lon) + hız + zaman damgası
- **Alarm kuralı:** hız > 120 km/s → alarm (durumsuz, tek mesaja bakar)
- **Bitti sayılma ölçütü:** cihazdan atılan request, arayüzde haritada konum ve listede alarm
  olarak görünüyor

Kesit ayakta değilse yeni bileşen eklenmez.

## Teknolojiler

.NET (Ingest API) · Java + Kafka Streams (alarm üretimi) · Angular (arayüz) · Kafka ·
PostgreSQL + TimescaleDB · Redis
Docker / Docker Compose · Kubernetes · Prometheus + Grafana · GitHub

## Kapsam Dışı

- Auth / yetkilendirme **yok**
- Multi-tenant **yok**
- Cihaz tarafı simülasyonla temsil edilir, gerçek donanım yok

## Çalışma Kuralları

1. **Doküman ve kod birlikte ilerler.** Davranışı değiştiren her değişiklik, ilgili dokümanı
   aynı adımda günceller. Doküman sonradan yazılmaz.
2. **Basit tut.** "ileride gerekir" diye soyutlama, katman veya config eklenmez.
3. **Her mimari karar bir ADR'dir.** Neden o teknoloji/yaklaşım seçildi, alternatif ne idi,
   bedeli ne — `docs/adr/` altına kısa bir dosya.
4. **Dil:** doküman ve açıklamalar Türkçe; kod, endpoint, tablo/kolon, topic ve commit
   mesajları İngilizce.
5. Doküman, kod veya diğer kaynak koda dahil olan dosyalar içerisindeki değişikliklerde tarih kullanılmayacak. Versiyonlama, karar değişiklikleri  ile alakalı notlar repodan takip edilecek.
6. Dokümanlar arasında çapraz atıflar kullanılmayacak. Gerekirse sorulacak.

## Klasör Düzeni

```
src/
 services/
  ingest-api/   .NET ingest servisi
stream/       Java + Kafka Streams uygulaması (alarm üretimi)
web/          Angular arayüz
db/           şema ve migration'lar
deploy/       docker-compose, k8s manifestleri
docs/         dokümantasyon
  yol-haritasi.md   faz planı (tüm fazlar)
  Faz<n>/          faz boyunca yazılanlar: adr/, gereksinimler.md, kapasite.md
    Final/         faz sonu snapshot: ADR/, FR/, NFR/, C4/, sablonlar/
```

## Ek ayarlar

'./claude/calisma-kararlar.md' dosyasını her oturumda yükle.
bu dosya benim genel takip ve değişken kuralları tanımladığım yer.

TDD ile alakalı kuralların hepsi devredışı.
