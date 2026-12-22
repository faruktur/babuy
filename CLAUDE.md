# Proje: Canlı Araç Takip ve Alarm Sistemi

Dünyanın çeşitli yerlerinde hareket halindeki araçların **tek bir request** ile gönderdiği
konum ve metrik verisini alan, kaydeden, üzerinden alarm üreten ve arayüzde canlı gösteren
sistem. Amaç öğrenmektir; production hedefi yoktur.

[Yüksek Trafikli Yazılım](https://robotdreams.com.tr/course/46-yueksek-trafikli-yazilim-mimarisi)
kursu içerik olarak bu projeye referanstır.

## Ana Akış

```
Cihaz → Ingest API → Kafka → PostgreSQL/TimescaleDB
                       └→ Kafka Streams (alarm üretimi) → Arayüz (konum + metrik + alarm)
```

Alarm kuralı: hız > 120 km/s → alarm. Durumsuz, tek mesaja bakar.

## Teknolojiler

.NET (ingest, consumer'lar, canlı veri, gateway) · Java + Kafka Streams (alarm üretimi) ·
Angular (arayüz) · Kafka · PostgreSQL + TimescaleDB · Redis
Docker / Docker Compose · Kubernetes · Prometheus + Grafana + Loki + Tempo · GitHub

## Kapsam Dışı

- Auth / yetkilendirme **yok**
- Multi-tenant **yok**
- Cihaz tarafı simülasyonla temsil edilir, gerçek donanım yok
- TDD ile alakalı kuralların hepsi devre dışı

## Okuma Kapsamı

**Yürürlükte olanı oku:** kod, `db/` şeması, `deploy/`, bu dosya,
`docs/yol-haritasi.md`, `docs/gereksinimler.md`, `docs/kapasite.md`,
`docs/metrik-envanteri.md`, `docs/c4/`, ve `docs/adr/` içindeki ADR'lerin **Karar** tablosu.

**`docs/arsiv/` altını kullanıcı açıkça söylemedikçe okuma.** Orada geçmişin muhakemesi
durur: kapanış raporları, bulgu defterleri, eski çalışma planları. Talimat değildir, kayıttır.

ADR'lerin **Bağlam** ve **Bedel** bölümlerini yalnızca kullanıcı isterse oku.

## Doküman Kuralları

1. **Doküman ve kod birlikte ilerler.** Davranışı değiştiren her değişiklik, ilgili dokümanı
   aynı adımda günceller. Doküman sonradan yazılmaz.
2. **Yapılmayan işin gerekçesi dokümana yazılmaz.** Yapmamak bir bedel üretiyorsa ilgili
   ADR'ın *Bedel* bölümünde tek satır; üretmiyorsa yol haritasında işaretsiz madde.
   Üçüncü bir yer yoktur.
3. **Yapılmayan ve ertelenen işin tek adresi yol haritasıdır.** Faz başına en fazla 8 madde;
   faz atanmamış madde girmez; gerekçe tek satırı geçmez. Madde silmek serbesttir.
4. **Mimari karar = geri dönüşü pahalı olan seçim.** Her tercih ADR değildir. ADR dört
   başlıktan oluşur: *Durum* / *Bağlam* / *Karar* (tablo: konu, seçim, alternatif ve bedeli) /
   *Bedel*. Numaralandırma `docs/adr/` içinde globaldir.
5. **Geçmiş zamanla yazılan dokümanın yeri `docs/arsiv/`dir.** "Yapıldı, doğrulandı,
   ertelendi" → arşiv. "Yapılır, geçerlidir, olmaz" → yürürlükte.
6. **Açık soru, kalan soru ve sonraki adım listesi dokümanda durmaz.** Ya yol haritası
   maddesidir ya hiçbir şey.
7. **Dil:** doküman ve açıklamalar Türkçe; kod, endpoint, tablo/kolon, topic ve commit
   mesajları İngilizce.
8. **Tarih yazılmaz.** Versiyon ve karar geçmişi repodan takip edilir.
9. **Dokümanlar arasında çapraz atıf yok.** Gerekirse sorulur.

## Çalışma Kuralları

1. **Basit tut.** "İleride gerekir" diye soyutlama, katman veya config eklenmez.
2. **Önceliği kullanıcı belirler.** Erteleme, kapsam daraltma veya öncelik değişikliği bir
   sapma değildir: gerekçe istenmez, kayıt tutulmaz, kural ihlali olarak işaretlenmez.
   Yapılacak tek şey ilgili maddeyi yol haritasında işaretsiz bırakmaktır.
3. **Doküman değişikliği ayrı commit.** Kod commit'i ile doküman commit'i karışmaz.
4. **Dal ve commit.** Dal adı `<tip>/<kisa-aciklama>`, commit `<tip>(<kapsam>): <ne yaptığı>`.
   Tipler: `feat` `fix` `refactor` `perf` `test` `docs` `ci` `build` `chore`.
   Main korumalı, doğrudan push kapalı, zorunlu kontrol `ci-ok`, onay sayısı 0,
   dal güncel olmalı, kural yöneticiye de uygulanır.

## Klasör Düzeni

```
src/
  services/     .NET servisleri (ingest-api, measurement-consumer, alarm-consumer,
                live-data, api-gateway, ingest-api-tests)
  stream/       Java + Kafka Streams uygulaması (alarm üretimi)
web/            Angular arayüz
db/             şema ve migration'lar
deploy/         docker-compose, grafana, prometheus, tempo, k8s manifestleri
scripts/        simülasyon ve yardımcı scriptler
docs/
  yol-haritasi.md        faz planı ve ertelenen işin tek adresi
  gereksinimler.md       FR + NFR
  kapasite.md            kaba kapasite hesabı
  metrik-envanteri.md    metrik kaydı ve kuralları
  adr/                   mimari kararlar, global numaralandırma
  c4/                    sistem bağlamı ve konteyner diyagramları
  arsiv/                 kapanış raporları ve bulgu defterleri — agent okumaz
```
