# Yol Haritası

Projenin en basit uçtan uca halinden production-ready seviyeye hangi sırayla ilerleyeceğini
gösteren liste. Yapılmayan ve ertelenen işin tek adresidir.

Kurallar: faz başına en fazla 8 madde, faz atanmamış madde girmez, gerekçe tek satır.

---

### Faz 0 — Kesiti kapat

- [X] **Tarayıcı doğrulaması** — Haritada konum, listede alarm gözle doğrulandı.
- [X] **Simülasyon scripti** — Senaryoyu tekrarlanabilir şekilde atan script.
- [X] **ADR-002** — Doğrulama, ayrı invalid topic, awaited produce kararları.
- [X] **Topic'ler as-code** — Partition ve retention otomatik oluşuma bağlı değil.
- [X] **Sıfırdan kalkış testi** — Boş volume ile tek komutta kalkış.
- [X] **Küçük temizlikler** — Ölü config, sızan build çıktısı, consumer group birikmesi.
- [X] **Kesit snapshot'ı** — ADR, FR/NFR ve C4 seti.

### Faz 1 — Mühendislik hattı

- [X] **CI pipeline** — Her PR'da build ve test, kırık kod main'e girmez.
- [X] **Test piramidinin iskeleti** — Unit ve entegrasyon CI'da; mimari testler Faz 4'te.
- [X] **Kalite kapısı** — Coverage gerileme tabanı; statik analiz yok.
- [X] **Image registry** — GHCR, commit sha tag.
- [X] **Branch ve commit disiplini** — Dal adı, PR şablonu, conventional commit, korumalı main.

### Faz 2 — Ölçüm ve gözlemlenebilirlik

- [X] **Servise özel metrik ve alarm** — Altı bileşen metrik gönderiyor, tek dashboard, beş eşiksiz alarm.
- [X] **Distributed tracing** — Gateway'den canlı veri servisine tek trace; istemci tarafı yok.
- [ ] **Yük testi baseline** — Kesit basit, sonucu kestirilebilir; mimari istediğim olgunlukta değil.
- [ ] **SLO tanımları** — Yük testine bağlı.
- [ ] **Eşikli alarm kuralları** — Yük testine bağlı.
- [ ] **Canary service** — Yük testine bağlı.
- [ ] **Simülasyon podları** — Yük testine bağlı.

### Faz 3 — Deployment olgunluğu

- [ ] **Migration aracı** — Şema değişikliğinin boş volume'a bağlı olmaktan çıkması.
- [ ] **Config ve secret yönetimi** — Ortam başına ayrışan, repoya girmeyen yapılandırma.
- [ ] **Kubernetes geçişi** — Helm veya Kustomize; readiness probe, kaynak limitleri, HPA.
- [ ] **Ortamların sırayla açılması** — Önce dev ve prod benzeri tek hedef, sonra test ve preprod.
- [ ] **CD + release stratejisi** — Otomatik dağıtım, canary veya blue-green.

### Faz 4 — Dayanıklılık

Yeni domain servislerinden önce; yoksa aynı borç beş serviste birden çoğalır.

- [ ] **DLQ ve retry politikası** — Bozuk mesajın sessizce atlanmak yerine yönetilmesi.
- [ ] **Event sözleşmesi** — Versiyonlama ve servisler arası sözleşme testleri.
- [ ] **Event-time ve ingest-time** — Hangi zamanın neyin kaynağı olduğu kararı.
- [ ] **Retention ve compression** — Günde yüzlerce GB biriken verinin saklama kararı.
- [ ] **Redis'in kullanım yeri** — Stack'te var, kullanıldığı yer yok.
- [ ] **Hata senaryosu testleri** — Broker veya DB düşünce sistemin ne yaptığı.
- [ ] **Test açıklarının kapatılması** — Beş bileşen, mimari testler, Kafka bağlam taşıma; coverage payı 0,28.

### Faz 5 — Domain genişlemesi

- [ ] **identity service** — Kimlik yönetimi; rol ve tenant yok ama eklenebilir yapı.
- [ ] **fleet management service** — Araç envanteri, domain işlemleri, veri izolasyonu.
- [ ] **alert-activity service** — Alarm ve aktivite tanımları, araç durum geçişleri.
- [ ] **notification service** — Tüm bildirim entegrasyonlarının tek yeri.
- [ ] **Gateway'in gerçek işi** — Auth doğrulama ve rate limiting.
- [ ] **Arayüzün auth'a uyarlanması** — Oturum, yetkisiz erişim, kullanıcı bağlamı.

### Faz 6 — AI agent

Tracing ve metrik olmadan agent'ın aksiyonu doğrulanamaz; bu yüzden domain'den sonra.

- [ ] **Tek dar kullanım** — Stream'den süzülen veriyle ölçülebilir tek senaryo.
- [ ] **Aksiyon bağlantısı** — Agent çıktısının notification üzerinden gerçek etkiye dönmesi.
- [ ] **Doğrulanabilirlik** — Agent kararının izlenebilmesi ve geri alınabilmesi.

### Faz 7 — Cila

- [ ] **UI/UX derinleşmesi** — Reconnect, bağlantı durumu, boş durum, kullanılabilirlik.
- [ ] **UI e2e testleri** — Playwright ile ana senaryolar.
- [ ] **Performans ve index optimizasyonu** — Ölçümle gösterilmiş darboğazlar.
- [ ] **Pattern refactor turu** — Design pattern kırılmalarının toplu düzeltilmesi.
- [ ] **Log yapısının olgunlaşması** — Alan düzeni ve bileşene göre ayrışma.
- [ ] **Oturum skill'leri** — Çalışma disiplinini taşıyan basit skill'ler.
- [ ] **Dokümantasyonun final yazımı** — Setin bütün olarak gözden geçirilmesi, runbook.
