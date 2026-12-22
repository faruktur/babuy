# Kapasite Hesabı

İlk dikey kesitin hedef yükü. Kaba hesap (back-of-the-envelope) — tasarımı belirlemez,
yalnızca büyüklük mertebesini verir.

## Girdi

- Araç sayısı: **100.000**
- Gönderim aralığı: **5 saniyede 1 mesaj**
- Mesaj içeriği: `vehicle_id`, `timestamp`, `lat`, `lon`, `speed`

## Hesap

| | |
|---|---|
| Mesaj hızı | 100.000 / 5 = **20.000 msg/s** |
| Mesaj boyutu (JSON) | ~150 byte (yukarı yuvarlanmış) |
| Ağ trafiği | 20.000 × 150 B = **3 MB/s** (~24 Mbit/s) |
| Günlük mesaj | 20.000 × 86.400 ≈ **1,7 milyar** |
| Günlük ham veri | 1,7 Mr × 150 B ≈ **260 GB/gün** |
| DB'de günlük (satır ~120 B, index dahil, sıkıştırmasız) | **~200 GB/gün** |

Trafik düzgün dağılmaz; tepe yük için **2-3x** pay bırakılır → ~40-60k msg/s.

## Çıkarımlar

- Sistem yazma ağırlıklı: her mesaj bir yazma, okumalar çok daha seyrek.
- Günde ~200 GB birikiyor; saklama süresi kaçınılması mümkün olmayan bir karar.
- 20k req/s tek API instance'ı ile karşılanmaz, yatay ölçekleme gerekir.

## İlk kesit için anlamı

İlk kesit bu yükü karşılamak zorunda **değil**. Kesit 1 araç / 1 mesaj ile doğrulanır.
Yukarıdaki sayılar hedefi tanımlar, kabul ölçütü değildir.
