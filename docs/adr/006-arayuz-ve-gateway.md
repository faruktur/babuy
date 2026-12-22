# ADR-006: Arayüz ve API Gateway

- **Durum:** Kabul edildi

## Bağlam

Kesitin son parçası: cihazdan atılan request'in arayüzde haritada konum, listede alarm olarak
görünmesi (FR-4, FR-5, FR-6). Elde canlı veri yolu hazır — `live-data` WebSocket üzerinden
snapshot + delta veriyor. Geriye iki şey kalıyor: o soketi tüketen bir arayüz, ve servislerin
önünde tek bir giriş noktası.

Gateway konusunda net bir gerilim var ve bu ADR'nin asıl konusu o. Snapshot da delta da
WebSocket üzerinden geldiği, WebSocket de doğrudan `live-data`'ya bağlandığı için **dashboard
hiçbir HTTP API çağrısı yapmıyor**. Gateway'in bu kesitte yönlendireceği tek rota ingest
trafiği, onu da çağıran tarayıcı değil cihaz/simülasyon. Yani gateway şu an ölçülebilir bir
fayda sağlamıyor.

Yine de kuruluyor: topolojinin yerine oturması, ikinci client veya ikinci dashboard tipi
geldiğinde giriş noktasının tartışılmıyor olması için. Bu, "ileride gerekir diye soyutlama
ekleme" kuralından bilinçli bir sapma; bedeli bir servis dosyası ve bir compose bloğu kadar,
o yüzden kabul edildi. Gateway'e bu kesitte **hiçbir iş eklenmeyecek** — kimlik, rate limiting,
aggregation, response şekillendirme yok. Yönlendirme dışında bir şey yapmaya başladığı anda
BFF olur ve ayrı bir karar gerektirir.

## Karar

| Konu | Seçim | Alternatif ve bedeli |
| --- | --- | --- |
| Gateway kütüphanesi | **YARP** | Ocelot: olgun ve geniş dokümantasyonlu, rate limiting/aggregation kutudan geliyor — ama bu kesitte hiçbiri kullanılmıyor, WebSocket proxy desteği daha sınırlı ve proje Microsoft dışı bir bakım hattına bağlanıyor |
| Gateway'in işi | Yalnızca ters vekil. Rotalar `appsettings.json`'da, `Program.cs` sadece YARP'ı kaydediyor | Kod içinde rota tanımı veya middleware: her rota değişikliği derleme gerektirir, gateway'e iş eklemenin önü açılır |
| Gateway'den geçen | `/api/ingest/*` → `ingest-api` | Tüm servisleri arkasına almak: `measurement-consumer` ve `alarm-consumer`'ın HTTP yüzeyi yok, gateway'in arkasında işleri yok |
| WebSocket yolu | Tarayıcı **doğrudan** `live-data`'ya bağlanır, gateway'den geçmez | Gateway'in soketi proxy'lemesi: her mesaj fazladan bir hop, gateway bağlantı sayısıyla ölçeklenmek zorunda kalır. ADR-005'teki "BFF şekillendirir, taşımaz" kararının devamı |
| Arayüzün sunulması | Ayrı `web` konteyneri, nginx ile statik | Bundle'ı gateway'in imajına koymak: .NET imajına Node build adımı girer, iki derleme hattı tek Dockerfile'da birleşir |
| Arayüz çatısı | Angular, standalone bileşen, **router yok** | Router: tek ekran var, rota tablosu boşa duran bir katman |
| Tema | PrimeNG (Aura preset) | Elle CSS: tablo, panel ve ikonlar sıfırdan yazılır |
| Harita | **Leaflet + OpenStreetMap**, `ngx-leaflet` sarmalayıcısı olmadan doğrudan | PrimeNG GMap: Google Maps API key'i gerektirir, key yoksa harita hiç açılmaz — `docker compose up` ile ayağa kalkan sistemde dışarıdan kurulum adımı demek. MapLibre GL: vektör tile daha akıcı ama ücretsiz tile sağlayıcısı bulmak gerekiyor, kurulum ağır |
| Arayüzün yapısı | Vertical slice: `features/live-dashboard/`. Domain katmanı yok | Store/facade/repository katmanları: arayüz bir **projeksiyon**, kendi kuralı yok; eklenen her katman aynı veriyi bir kez daha kopyalar |
| Durum tutma | Angular signal'leri servis içinde | NgRx: tek ekran, iki liste; event/reducer/effect üçlüsünün karşılığı yok |
| İzlenen araçlar | `where.vehicleIds` arayüz konfigürasyonundan gelir | Boş `where` ile tüm filo: `live-data` `position` aboneliğini filtresiz kabul etmiyor (ADR-005, read model ④ sonraki faz) |
| İki akışın arayüzdeki karşılığı | `position` → `Map<vehicleId, …>`, son değer kazanır. `alarm` → liste, başa eklenir, `vehicleId + measurementTime + type` ile tekilleştirilir | İkisini tek listede tutmak: conflation ile append-only aynı yapıya sığmaz; snapshot'ta görünen alarm delta'da tekrar gelince listede ikilenir |
| Bağlantı adresleri | Arayüz iki adres bilir: gateway (HTTP) ve `live-data` (WS) | Tek adres: WebSocket'i gateway'den geçirmek demek, yukarıdaki karara aykırı |

### CORS hakkında

WebSocket handshake'i preflight yapmaz, CORS'a tabi değildir — tarayıcının doğrudan
`live-data`'ya bağlanması için `live-data` tarafında bir ayar gerekmiyor. Origin kısıtlaması
istenirse `UseWebSockets`'a `AllowedOrigins` verilir; bu kesitte gerekmiyor.

## Bedel

- Repo'da beşinci .NET servisi ve ikinci derleme hattı (Node) oluştu.
- Gateway bu kesitte bir fayda üretmiyor; yalnızca ingest rotasını taşıyor.
- Arayüz izlediği araçları konfigürasyondan biliyor: yeni araç eklemek konfigürasyon
  değişikliği demek. Filo aboneliği read model ④ ile gelecek.
- Harita tile'ları dışarıdan (OpenStreetMap) geliyor: internetsiz ortamda harita boş kalır,
  marker ve tablolar çalışmaya devam eder.
- Conflation penceresi kadar (varsayılan 1 sn) ekranda gecikme var; NFR-3'ün (5 sn) içinde.

## Bu kesitte yok

Kimlik doğrulama ve yetki, rate limiting, request aggregation, response şekillendirme,
gateway'de TLS sonlandırma, arayüzde yeniden bağlanma stratejisi, alarm yönetimi
(onaylama/kapatma), geçmiş veri sorgulama ekranı, araç detay ekranı, harita viewport
aboneliği (bbox), ikinci dashboard tipi, arayüz testleri.
