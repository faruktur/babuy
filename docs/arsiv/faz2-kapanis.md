# Faz 2 — Kapanış

## Hedef

Mimari kararların **ölçülerek** doğrulanabilir hale gelmesi: "sistem çalışıyor" cümlesinin
bir izlenim değil, bir sorgunun cevabı olması.

## Ne oldu

Faz ölçme **yeteneğini** kurdu, **sayılarını** üretmedi.

| # | Adım | Durum |
| --- | --- | --- |
| 1 | Metrik envanteri ve boşlukların kapatılması | Tam |
| 2 | Dashboard | Tam |
| 3 | Alarm kuralları | **Kısmi** — eşiksiz beş kural yazıldı, eşikliler ertelendi |
| 4 | Distributed tracing | Tam |
| 5 | Yük testi ve baseline | **Ertelendi** |
| 6 | SLO tanımları | **Ertelendi** |
| 7 | Canary ve simülasyon | **Ertelendi** |

Kurulanlar: altı bileşenin tamamından metrik (iki bileşen hiç üretmiyordu), runtime
metrikleriyle yaşam sinyali, broker tarafında lag exporter, tek sistem dashboard'u (dokuz
satır, yirmi yedi panel), Grafana'da beş eşiksiz alarm kuralı, Tempo ile gateway'den canlı veri
servisine kadar tek parça trace (dokuz span), Kafka üzerinden elle yazılmış bağlam taşıma
(bir üretim, dört tüketim noktası).

Kararlar ADR-008 – ADR-012'de.

## Ne ertelendi

| Ertelenen | Tek satır gerekçe |
| --- | --- |
| Yük testi ve baseline | Kesit basit, sonucu kestirilebilir; mimari istediğim olgunlukta değil |
| SLO tanımları | Yük testine bağlı |
| Canary ve simülasyon | Yük testine bağlı |
| Eşikli alarmlar | Dayanacakları baseline yok |

## Taşınan borç

1. **Performans hedefleri ölçülmedi.** NFR-1 ve NFR-3 için baseline yok.
2. **Canlı yol gecikmesinin bağımsız doğrulaması yok.** Ölçüm iki ayrı sürecin saatini
   çıkarıyor; servisler ayrı düğümlere dağıldığında saat kayması ölçüme karışır.
3. **Coverage payı 0,28 puan.** Taban 73, ölçülen 73,28. Birkaç satır testsiz kod CI'ı kırar.
4. **Elle yazılan bağlam taşıma unutulabilir.** Yeni Kafka noktasında iki çağrı yazılmazsa
   zincir sessizce kopar; derleyici uyarmaz, test yok.
5. **Tüketici tarafındaki bağlam çıkarma kodunun testi yok.** O üç bileşende test projesi yok.
6. **Java agent'ın Kafka Streams kapsaması belirsiz.**
7. **Durağan sistemde dashboard boş görünüyor.**
8. **Hiçbir alarmın gerçekten tetiklendiği görülmedi.** Kuralların yüklendiği görüldü.
