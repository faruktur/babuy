# Test Durumu

Hangi bileşende ne tür test var, ne yok. Amaç eksiği gizlemek değil, sayıyla görünür
tutmak. Test açıklarının kapatılması bu fazın işi değil; bu tablo o işin listesidir.

Buradaki oranlar CI'ın her koşuda ürettiği ölçümden gelir, elle yazılmış hedef değildir.

## Bileşen bazında

| Bileşen | Kaynak dosya | Test | Satır kapsaması | Kapı |
| --- | --- | --- | --- | --- |
| ingest-api | 4 | unit + entegrasyon (5 dosya, 28 test) | **%74.19** (branch %84.21) | var |
| stream (Java) | 8 | topology testi (1 dosya) | **%56** (yerelde %57.9) | var |
| live-data | 8 | **yok** | ölçüm yok | yok |
| alarm-consumer | 3 | **yok** | ölçüm yok | yok |
| measurement-consumer | 3 | **yok** | ölçüm yok | yok |
| api-gateway | 1 | **yok** | ölçüm yok | yok |
| web (Angular) | 7 | **yok** (`.spec.ts` dosyası yok) | ölçüm yok | yok |

**"Ölçüm yok", "%0" değildir.** Bu beş bileşen coverage raporunda hiç görünmüyor; test
projeleri olmadığı için ölçüm aracı onlara hiç uğramıyor. Oranın düşük olması değil,
sayının var olmaması söz konusu.

Testi olan iki bileşende de kapsanmayan kısım aynı yerde toplanıyor: başlatma ve
yapılandırma kodu (`Program` %45.5, `Main` %0, `StreamSettings` %11.1). İş mantığı
tarafı (endpoint, doğrulama, publisher, topology, hız kuralı) %100.

Coverage'ın ölçemediğine dair ölçülmüş bir örnek: `ingest-api`'de dört entegrasyon testi
çıkarıldığında oran **değişmiyor** (%74.19). O testler gerçek bir Kafka broker'ına karşı tel
formatını doğruluyor — değerleri gerçek, ama coverage'a tek satır eklemiyorlar. Oran, testin
değerini ölçmez.

## Kapıların çalışma biçimi

Kapı bir **hedef eşiği değil, gerileme tabanıdır**. Taban = ölçülen bugünkü değer. Altına
düşen değişiklik build'i kırar; tabanı yükseltmek bilinçli bir commit işidir, otomatik
olarak kaymaz.

| Taraf | Ölçülen | Taban | Nerede duruyor | Hangi komut uyguluyor |
| --- | --- | --- | --- | --- |
| .NET | %74.19 | satır **73** | `IngestApi.Tests.csproj` içinde `Threshold` | `dotnet test` |
| Java | %56 | satır **0.54** | `pom.xml` içinde jacoco `check` kuralı | `mvn verify` |

**Taban, ölçülen değerin bir iki puan altındadır.** Birebir ölçülen değere çekilmiş bir taban,
test edilmeyen tek bir satırda bile kırar; bu hassasiyet gerileme değil, araç zinciri
gürültüsü yakalar (JDK/SDK yaması, runner imajı güncellemesi). Pay bırakmak kapıyı
körleştirmiyor: bir testin silinmesi oranı onlarca puan düşürür.

**Taban CI ölçümünden alınır, yerel ölçümden değil.** İkisi aynı sayıyı vermiyor — Java'da
yerel çalıştırma %57.9, CI %56 hesapladı; en olası sebep runner'daki JDK yamasının farklı
bytecode üretmesi. Yerel sayıya göre konan taban CI'ı kırar.

Taban yalnızca testi olan bileşenleri korur. Testi olmayan beş bileşen için kapı
sessizdir — onları unutulmaktan koruyan tek şey bu tablonun kendisidir.

İki kapı da tek yönlü değil, iki yönde sınanmıştır: taban ölçülen değerdeyken build
geçiyor, taban yapay olarak yükseltildiğinde build kırılıyor.

## Ölçüm araçları

| Taraf | Araç | Not |
| --- | --- | --- |
| .NET | `coverlet.msbuild` | `coverlet.collector` eşik uygulamıyor; %99 eşikle bile çıkış kodu 0 verdiği ölçülerek görüldüğü için msbuild sürümüne geçildi |
| Java | `jacoco-maven-plugin` | `prepare-agent` + `report` + `check`, `verify` fazına bağlı |

Coverage ölçümü ayrı bir CI adımı değil; her iki tarafta da mevcut test komutunun içinde
çalışıyor, yani kapı yerelde de aynı komutla kapanıyor.

## Bu fazda bilinçli olarak yok

- **Yeni test yazılmadı.** Beş bileşenin test açığı bu fazın konusu değil; bu tablo o işin
  girdisidir.
- **Mimari testler** (NetArchTest / ArchUnit) — yeni test kodu demek.
- **Web'de test adımı** — `.spec.ts` dosyası olmadığı için `ng test` koşturacak bir şey
  bulamaz; adım konmadı, headless tarayıcı kurulumu da gerekmedi.
- **Branch kapsaması kapısı** — ölçülüyor ve yukarıda yazılı, ama kapı yalnızca satır
  kapsamasına bakıyor. İki metriğe birden ayrı taban vermek, karşılığı olmayan bir
  karmaşıklık.
- **Coverage özetinin PR gövdesine basılması** — sayılar zaten CI kayıtlarında görünüyor;
  ayrıca rapor üreten bir betik yazmaya değmedi.
