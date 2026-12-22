# Yol Haritası

Projenin en basit uçtan uca halinden production-ready seviyeye hangi kategorilerde ve hangi
sırayla ilerleyeceğini gösteren kaba liste. Mimari doküman seti değildir; planlama kaydıdır.

`(+)` işareti, ilk taslakta olmayan, inceleme sırasında eklenen maddeleri gösterir.

---

## Kategoriler

**A. Mühendislik hattı (CI/CD + kalite)**

- GitHub Actions pipeline: build, test, image push
- Docker Hub / GHCR bağlantısı, image tag + versiyonlama stratejisi `(+)`
- Kod kalitesi: SonarQube veya Qodana, coverage eşiği, PR kalite kapısı
- Dependency bot, image/SBOM güvenlik taraması `(+)`
- Branch stratejisi + PR şablonu + conventional commit `(+)`

**B. Test**

- Unit, mimari testler (ArchUnit / NetArchTest), entegrasyon (Testcontainers)
- Sözleşme testleri: servisler arası event ve HTTP `(+)`
- UI/UX e2e (Playwright), manuel senaryolar, test planı dokümanı
- Yük testi (k6/Gatling) + baseline ölçümü, hata/dayanıklılık testleri `(+)`

**C. Ortam ve deployment**

- 4 ortam: dev / test / preprod / prod
- Config + secret yönetimi, compose → Kubernetes geçişi, Helm veya Kustomize
- DB migration aracı `(+)`
- Kafka topic'leri as-code `(+)`
- Gerçek readiness probe'ları, HPA, kaynak limitleri `(+)`
- Release stratejisi: canary / blue-green `(+)`

**D. Gözlemlenebilirlik ve ölçüm**

- Servise özel metrikler + dashboard'lar, alarm kuralları (consumer lag, hata oranı, p99)
- Log yapısının olgunlaşması, distributed tracing
- NFR'lerin SLO'ya çevrilmesi ve sürekli ölçümü `(+)`
- Canary service (akış sağlığı), simülasyon podları

**E. Servisler (domain genişlemesi)**

- identity, fleet management, alert-activity, notification
- AI agent servisi
- Mevcut servislerin olgunlaşması `(+)`: DLQ + retry, event sözleşmesi versiyonlama,
  Redis'in kullanım yerine karar, retention/compression politikası, event-time vs ingest-time
- Gateway'in gerçek işi: auth doğrulama, rate limiting

**F. Kod, arayüz, doküman, çalışma disiplini**

- Pattern kırılmalarında hedefli refactor
- Arayüz cilası + reconnect / bağlantı durumu / boş durum
- Hibrit doküman: kod ile paralel yalnızca task + ADR; kesit veya faz sonunda snapshot
- ADR index, C4 diyagramları, çalıştırma/runbook dokümanı `(+)`
- Oturum disiplini için basit skill'ler
- Performans: sorgu + index optimizasyonu

---

## Fazlar

### Faz 0 — Kesiti gerçekten kapat

- [X] **Tarayıcı doğrulaması** — Haritada konum ve listede alarm gerçekten görünüyor mu, gözle doğrula.
- [X] **Simülasyon scripti** — Elle curl yerine, senaryoyu tekrarlanabilir şekilde atan küçük bir script.
- [X] **ADR-002 (ingest kararları)** — Doğrulama, ayrı invalid topic ve awaited produce kararları repoda yok.
- [X] **Topic'ler as-code** — Partition ve retention şu an Kafka'nın otomatik oluşumuna bağlı.
- [X] **Sıfırdan kalkış testi** — Boş volume ile tek komutta ayağa kalkıyor mu, sınanmadı.
- [X] **Küçük temizlikler** — Ölü config, git'e sızmış build çıktısı, consumer group birikmesi.
- [X] **Kesit-1 snapshot dokümanı** — ADR, FR/NFR ve C4 setinin kesit sonunda finale alınması.

### Faz 1 — Mühendislik hattı

Her şeyin üstüne kurulacağı taban; servis eklemeden önce.

- [X] **CI pipeline** — Her PR'da build ve test çalışsın, kırık kod main'e girmesin.
- [X] **Test piramidinin iskeleti** — Unit ve entegrasyon testleri CI'da koşuyor. Mimari
  testler yapılmadı; yeni test kodu gerektirdiği için Faz 4'e kaldı.
- [X] **Kalite kapısı** — Coverage için eşik değil **gerileme tabanı**: ölçülen bugünkü
  değerin altına düşen PR kırılır, tabanı yükseltmek bilinçli bir commit işidir. Testi
  olmayan bileşenlerde kapı sessizdir. Statik analiz yapılmadı.
- [X] **Image registry** — Image'ların tag'lenip yayınlandığı yer, deployment'ın ön koşulu.
- [X] **Branch ve commit disiplini** — Branch stratejisi, PR şablonu, conventional commit.

### Faz 2 — Ölçüm ve gözlemlenebilirlik

"Mimari kararların doğrulanabilmesi" hedefinin tam karşılığı bu faz.

- [X] **Servise özel metrik ve alarm** — Her servisin kendi sağlık göstergesi ve eşiği.
      Altı bileşen de metrik gönderiyor, envanter açıldı, tek sistem dashboard'u ve beş alarm
      kuralı kuruldu. Eşik gerektiren alarmlar yazılmadı: dayanacakları baseline ertelendi.
- [X] **Distributed tracing** — Ingest'ten arayüze kadar tek bir isteğin izlenebilmesi.
      Zincir gateway'den canlı veri servisine kadar tek trace olarak çalışıyor. İstemci tarafı
      kapsam dışı bırakıldı; ölçüm yalnızca backend uçları arasında.
- [ ] **SLO tanımları** — NFR'lerin iddia olmaktan çıkıp ölçülen hedeflere dönüşmesi.
      **Ertelendi:** ölçülmüş değer olmadan yazılacak SLO, ölçülmemiş NFR'nin ad değiştirmiş
      hali olurdu.
- [ ] **Yük testi baseline** — Mevcut sistemin gerçekte nereye kadar dayandığının sayısı.
      **Ertelendi:** tek makinede compose ile ölçülen sayı, mimari hakkında değil o makine
      hakkında bilgi verir. Ürün veri ve mimari olarak olgunlaşıp ayrı bir ortam tahsis
      edildikten sonra ele alınacak; hedef faz kararlaştırılmadı.
- [ ] **Canary service** — Akışın uçtan uca çalıştığını sürekli kontrol eden küçük servis.
      **Ertelendi**, yük testiyle birlikte.
- [ ] **Simülasyon podları** — Tanımlı senaryoları sürekli besleyen veri kaynakları.
      **Ertelendi**, yük testiyle birlikte.

### Faz 3 — Deployment olgunluğu

- [ ] **Migration aracı** — Şema değişikliğinin boş volume'a bağlı olmaktan çıkması.
- [ ] **Config ve secret yönetimi** — Ortam başına ayrışan, repoya girmeyen yapılandırma.
- [ ] **Kubernetes geçişi** — Compose'un yerine gerçek orkestrasyon, probe ve kaynak limitleri.
- [ ] **Ortamların sırayla açılması** — Önce dev ve prod benzeri tek hedef, sonra test ve preprod.
- [ ] **CD + release stratejisi** — Otomatik dağıtım ve geri alınabilir yayın yöntemi.

### Faz 4 — Dayanıklılık `(+)`

Yeni domain servisleri gelmeden önce; yoksa aynı borç beş serviste birden çoğalır.

- [ ] **DLQ ve retry politikası** — Bozuk mesajın sessizce atlanmak yerine yönetilmesi.
- [ ] **Event sözleşmesi versiyonlama** — Mesaj formatı değişince tüketicilerin kırılmaması.
- [ ] **Retention ve compression** — Günde yüzlerce GB biriken verinin saklama kararı.
- [ ] **Hata senaryosu testleri** — Broker veya DB düşünce sistemin ne yaptığının ölçülmesi.
- [ ] **Test açıklarının kapatılması** `(+)` — Faz 1'de testi olmayan beş bileşen ve atlanan
  mimari testler. Coverage kapısı o bileşenlerde sessiz olduğu için borç kendiliğinden
  görünmez.

### Faz 5 — Domain genişlemesi

- [ ] **identity service** — Kimlik yönetimi; rol ve tenant yok ama eklenebilir yapı.
- [ ] **fleet management service** — Araç envanteri, domain işlemleri, veri izolasyonu.
- [ ] **alert-activity service** — Alarm ve aktivite tanımları, araç durum geçişleri.
- [ ] **notification service** — Tüm bildirim entegrasyonlarının tek yeri.
- [ ] **Gateway'in gerçek işi** — Auth doğrulama ve rate limiting devreye girer.
- [ ] **Arayüzün auth'a uyarlanması** — Oturum, yetkisiz erişim ve kullanıcı bağlamı.

### Faz 6 — AI agent

- [ ] **Tek dar kullanım** — Stream'den süzülen veriyle ölçülebilir tek bir senaryo.
- [ ] **Aksiyon bağlantısı** — Agent çıktısının notification üzerinden gerçek bir etkiye dönmesi.
- [ ] **Doğrulanabilirlik** — Agent'ın kararının izlenebilmesi ve geri alınabilmesi.

### Faz 7 — Cila

- [ ] **UI/UX derinleşmesi** — Reconnect, bağlantı durumu, boş durum, kullanılabilirlik.
- [ ] **Performans ve index optimizasyonu** — Ölçümle gösterilmiş darboğazların giderilmesi.
- [ ] **Pattern refactor turu** — Design pattern'ların kırıldığı noktaların toplu düzeltilmesi.
- [ ] **Dokümantasyonun final yazımı** — Doküman setinin bütün olarak gözden geçirilmesi.

### Süreklı — her fazda

- [ ] **Faz içinde teknik borç bırakmama** — Borç yalnızca faz sınırında, bilinçli olarak taşınır.
- [ ] **Task + ADR** — Kod ile paralel yazılan tek doküman tipi bunlar.
- [ ] **Faz sonu snapshot** — ADR, FR/NFR ve C4 setinin gözden geçirilip finale alınması.

---

## Sıralamaya dair üç not

1. **4 ortamı bir anda kurma.** Faz 3'te dev + prod benzeri tek hedefle başla; test ve preprod,
   CD gerçekten çalışınca gelsin. Boş ortam bakım maliyeti üretir.
2. **AI agent'ı öne çekme.** Tracing ve metrik yokken agent'ın aldığı aksiyon doğrulanamaz.
3. **Dayanıklılık servislerden önce gelmeli.** Beş yeni servis eklemeden retry, DLQ ve sözleşme
   kararını vermek, sonradan beş yerde düzeltmekten ucuz.
