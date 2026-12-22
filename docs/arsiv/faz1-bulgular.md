# Faz 1 — Bulgu Defteri

Planlanmamış, çalışırken çıkan şeyler. Mühendislik hattı kurulurken ölçmeye başlamanın yan
ürünü olarak görüldüler.

## Bulgular

| Bulgu | Ne yapıldı |
| --- | --- |
| İki serviste yüksek önemli iki güvenlik açığı bulunan bir paket, transitif bağımlılık olarak geliyordu | Açığı getiren paket bir yama sürümü yükseltildi. Pin yerine yükseltme seçildi: pin, projenin kullanmadığı bir paketi doğrudan bağımlılık listesine sokar ve ileride sessizce kısıtlayıcı olur |
| .NET'te kullanılan coverage aracının test çalıştırıcısına takılan sürümü **eşik uygulamıyor** — imkansız bir eşikle bile build geçiyor | Build'e takılan sürüme geçildi. Bu ölçülmeseydi, çalışmayan bir kapıyla yola devam edilecekti |
| Coverage raporu, proje köküne yazıldığı için depoya sızıyordu | Sürüm takibi dışına alındı |
| Yerel ölçüm ile CI ölçümü **aynı sayıyı vermiyor** (Java tarafında yaklaşık iki puan fark) | Taban artık CI ölçümünden alınıyor. En olası sebep, çalıştırma ortamındaki JDK yamasının farklı bytecode üretmesi |
| Dört entegrasyon testi coverage'a **tek satır eklemiyor** — testler çıkarıldığında oran değişmiyor | Kayda geçirildi. Oranın testin değerini ölçmediğinin somut kanıtı: bu testler gerçek broker'a karşı tel formatını doğruluyor, coverage bunu göremiyor |
| İki coverage tabanı da bıçak sırtındaydı; test edilmeyen tek bir satır kapıyı kıracaktı | Tabana pay verildi |
| Yedi image CI süresine yalnızca yirmi altı saniye ekledi | Beklenti birkaç dakikaydı; layer cache'e gerek görülmedi |

İlk üçü "solution dosyası oluştur" ve "coverage ölç" gibi sıradan adımların yan ürünü. Fazın
beklenmedik getirisi buydu: sistemi ölçülebilir hale getirmek, ölçmeden görülemeyecek şeyleri
gösterdi.

## Faz sonundaki test durumu

Fazın asıl çıktısı kapı değil, bu tabloydu: eksiğin sayıyla görünür hale gelmesi.

| Bileşen | Test | Satır kapsaması | Kapı |
| --- | --- | --- | --- |
| ingest-api | unit + entegrasyon (28 test) | %74.19 (dal %84.21) | var |
| stream (Java) | topology testi | %56 | var |
| live-data | **yok** | ölçüm yok | yok |
| alarm-consumer | **yok** | ölçüm yok | yok |
| measurement-consumer | **yok** | ölçüm yok | yok |
| api-gateway | **yok** | ölçüm yok | yok |
| web (Angular) | **yok** | ölçüm yok | yok |

**"Ölçüm yok", "%0" değildir.** Bu beş bileşen coverage raporunda hiç görünmüyor; test
projeleri olmadığı için ölçüm aracı onlara hiç uğramıyor. Oranın düşük olması değil, sayının
var olmaması söz konusu.

Testi olan iki bileşende kapsanmayan kısım aynı yerde toplanıyor: başlatma ve yapılandırma
kodu (`Program` %45.5, `Main` %0, `StreamSettings` %11.1). İş mantığı tarafı (endpoint,
doğrulama, publisher, topology, hız kuralı) %100.

## Kapının çalışma biçimi

Kapı bir hedef eşiği değil, **gerileme tabanıdır**. Taban = ölçülen bugünkü değerin bir iki
puan altı. Altına düşen değişiklik build'i kırar; tabanı yükseltmek bilinçli bir commit işi.

Pay bırakmak kapıyı körleştirmiyor: bir testin silinmesi oranı onlarca puan düşürür. Birebir
ölçülen değere çekilmiş bir taban ise gerileme değil, araç zinciri gürültüsü yakalar.

Taban yalnızca testi olan bileşenleri korur. Testi olmayan beş bileşende kapı sessizdir.

İki kapı da iki yönde sınandı: taban ölçülen değerdeyken build geçiyor, taban yapay olarak
yükseltildiğinde kırılıyor.
