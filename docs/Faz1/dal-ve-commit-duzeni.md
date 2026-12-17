# Dal ve Commit Düzeni

Main'e kırık kod girmemesi için konan kurallar. Araç değil, anlaşma; CI'ın zorladığı kısım
yalnızca sonuncusu.

## Dal adları

```
<tip>/<kisa-aciklama>
```

Örnek: `feat/dlq-policy`, `ci/branch-protection`, `fix/live-data-group-id`.

Tip, commit tipleriyle aynı listeden seçilir. Açıklama İngilizce ve tire ile ayrılır.

## Commit mesajları

Conventional commit biçimi. Kural 4 gereği commit mesajları İngilizce.

```
<tip>(<kapsam>): <ne yaptığı>
```

Kapsam isteğe bağlı. Örnekler:

```
feat(stream): add dead letter topic for unparseable measurements
fix(live-data): pin consumer group id to the service name
ci: require ci-ok check on main
docs(faz1): record coverage floors
build(deps): bump Microsoft.Extensions.Hosting to 11.0.1
```

| Tip | Ne zaman |
| --- | --- |
| `feat` | Yeni davranış |
| `fix` | Hatalı davranışın düzeltilmesi |
| `refactor` | Davranış aynı, yapı değişti |
| `perf` | Ölçülmüş performans iyileştirmesi |
| `test` | Yalnızca test eklenmesi veya düzeltilmesi |
| `docs` | Yalnızca doküman |
| `ci` | Pipeline ve kapılar |
| `build` | Bağımlılık, derleme yapılandırması, Dockerfile |
| `chore` | Yukarıdakilerin hiçbiri |

Bu kural **bundan sonrası için** geçerlidir; geçmiş commit mesajları geriye dönük
düzeltilmez.

## Main'e girme kuralı

Main korumalıdır. Doğrudan push kapalıdır; her değişiklik bir PR'dan geçer.

| Kural | Değer |
| --- | --- |
| PR zorunlu | evet |
| Onay sayısı | **0** |
| Zorunlu kontrol | `ci-ok` |
| Dal güncel olmalı | evet |
| Yöneticiye de uygulanır | **evet** |

**Onay sayısı neden sıfır:** depo tek kişilik. Onay zorunlu kılınsa kendi PR'ını onaylayamaz
ve her şey kilitlenirdi. Zorunlu olan şey insan onayı değil, yeşil CI.

**Zorunlu kontrol neden tek:** matris işleri `images (web, web)` gibi isimler bildiriyor.
Bunlar zorunlu kontrol olarak yazılsaydı, matris her değiştiğinde ismi değişen kontrol hiç
bildirilmez ve her PR süresiz bloke olurdu. `ci-ok` işi diğer dört işin sonucuna bakar ve
tek sabit isim üretir.

**Yöneticiye de uygulanmasının bedeli:** acil bir düzeltmede dahi PR açman gerekir. Kuralı
geçici olarak kapatmak hâlâ mümkün, ama bu bilinçli bir işlem olur — kazara yapılmaz.

## Bu fazda bilinçli olarak yok

- **Onay zorunluluğu ve CODEOWNERS** — tek kişilik depoda karşılığı yok
- **Merge biçiminin kısıtlanması** (squash/rebase zorunluluğu) — bugün sorun üretmiyor
- **Commit mesajlarının otomatik denetimi** (commitlint) — kural yazıldı, araç gerekirse sonra
- **Geçmiş commit'lerin düzeltilmesi** — yapılmayacak
