# C4 — C1: Sistem Bağlamı

- **Seviye:** C1 Sistem bağlamı
- **Kapsam:** Araç takip sisteminin sınırı ve dışarıyla ilişkisi.
- **Okur:** Sistemi ilk kez gören herkes; teknik ayrıntı içermez.

## Diyagram

```mermaid
flowchart LR
  cihaz["Araç cihazı<br/>(simülasyon)"]
  sistem["Canlı Araç Takip ve<br/>Alarm Sistemi"]
  kullanici["Operatör<br/>(tarayıcı)"]
  osm["OpenStreetMap<br/>(harita tile servisi)"]

  cihaz -->|"konum ve hız ölçümü gönderir (HTTPS/JSON)"| sistem
  sistem -->|"canlı konum ve alarm akışı (WebSocket)"| kullanici
  kullanici -->|"harita tile'ı ister"| osm
```

## Elemanlar

| Eleman | Teknoloji | Sorumluluk |
| --- | --- | --- |
| Araç cihazı | Simülasyon scripti | Ölçümü tek request ile sisteme gönderir; gerçek donanım yok. |
| Canlı Araç Takip ve Alarm Sistemi | Bu repo | Ölçümü kabul eder, saklar, alarm üretir, canlı yayınlar. |
| Operatör | Tarayıcı | Haritada son konumu, listede alarmları izler. |
| OpenStreetMap | Dış servis | Harita tile'larını sağlar. |

## Notlar

- Harita tile'ı tarayıcı tarafından doğrudan alınır; sistem bu trafiğe aracılık etmez.
  İnternetsiz ortamda harita boş kalır, marker ve listeler çalışmaya devam eder.
- Kimlik doğrulama yok: operatör ayrımı ve yetki bu kesitte tanımlı değil.
