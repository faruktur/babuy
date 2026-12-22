# Faz 1 — Kapanış

## Hedef

Üstüne servis eklenebilecek bir mühendislik hattı: her değişikliğin derlendiği, test edildiği,
ölçüldüğü ve kırıksa main'e giremediği bir zemin.

Faz boyunca bir kısıt sabit tutuldu: **çalışan servislerin kodu açılmadı ve yeni test
yazılmadı.** Dokunulan her şey build ve CI yüzeyi.

## Ne oldu

| # | Madde | Durum |
| --- | --- | --- |
| 1 | CI pipeline | Tam |
| 2 | Test piramidinin iskeleti | **Kısmi** — mimari testler yapılmadı |
| 3 | Kalite kapısı | **Kısmi** — coverage kapısı var, statik analiz yok |
| 4 | Image registry | Tam |
| 5 | Dal ve commit disiplini | Tam |

Kurulanlar: tek workflow / beş iş (üç build-test, yedi image'lık matris, bir toplayıcı
`ci-ok`), altı .NET projesini toplayan solution dosyası, iki dilde coverage ölçümü ve gerileme
tabanı, bilinen güvenlik açığında build'i kıran bağımlılık kapısı, GHCR'a commit sha ile
yayınlanan yedi image, dal adı ve conventional commit kuralları, korumalı main.

Kararların gerekçeleri bu fazda ADR'a yazılmadı; kayıt bu dosya ile bulgu defterindedir.

## Ne ertelendi

| Ertelenen | Tek satır gerekçe |
| --- | --- |
| Mimari testler | Yeni test kodu demekti, fazın kısıtı dışarıda bırakıyordu |
| Beş bileşenin testleri | Fazın işi eksiği kapatmak değil, ölçülebilir ve görünür kılmaktı |
| Statik analiz | Üç dil için ayrı kurulum ve ayrı eşik kararı, bugün kazancından fazla sürtünme |
| Dependency bot | PR akışının kendisi bu fazda yeni kuruldu, önce oturması gerekiyor |
| Image / SBOM taraması | Yayınlanan image'ların bağlanacağı bir politika henüz yok |

## Taşınan borç

1. **Beş bileşende hiç test yok.** Coverage kapısı oralarda sessiz.
2. **Mimari test yok.** Katman ihlalleri otomatik yakalanmıyor.
3. **Statik analiz, dependency bot ve SBOM taraması yok.**
4. **Yayınlanan image'ların erişimi kapalı.** Dağıtımda çeken tarafın kimlik doğrulaması gerekecek.
5. **Dockerfile'lar işi ikinci kez yapıyor.** Image derlenirken testler yeniden koşuyor.
6. **Entegrasyon testleri Docker erişilemediğinde atlanmıyor, hata veriyor.** CI kod yüzünden
   değil ortam yüzünden kırmızı olabilir.
7. **Doğrudan push'un gerçekten reddedildiği sınanmadı.** Ayar geri okunarak doğrulandı,
   davranışın kendisi görülmedi.
