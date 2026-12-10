# Spec 0017 — Giriş: kullanıcı adında denetim karakteri

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0017-plan.md`
- Self-critique: done

## Intent
Yerel girişte kullanıcı adına bir NUL ya da başka bir denetim karakteri yazılırsa kullanıcı adı aramasının sorgusu veritabanında hata verir (Postgres `22021`, "geçersiz bayt dizisi"): yanıt 500 olur ve geliştirme ortamında gövde iç ayrıntı taşır (B-21, spec 0014'ün VERIFY turunda bulundu). Yanıt hesabın var olup olmamasına bağlı değildir, yani kullanıcı varlığı sızmaz; ama bir giriş denemesinin 500 vermesi hem kullanıcıya yanlış sinyal hem ayrıntı sızıntısı riskidir ve spec 0014'ün "tüm hatalı girişler aynı 401" sözüyle çelişir. Başarı: böyle bir kullanıcı adı, var olmayan bir ad gibi aynı genel 401'i, aynı iş miktarını ve türünü verir, veritabanına hiç hata üretmez; üretim yapılandırmasında bir giriş hatasının 500 gövdesinin ayrıntı taşımadığı bir testle doğrulanır. Bilinçli olarak yapılmayanlar: parola kuralları, kullanıcı adı biçim politikası, başka uç noktalardaki metin alanları.

## Requirements
- **R-1 Aranamayan ad, var olmayan ad gibi yanıtlanır.** Veritabanının saklayamayacağı ya da aramaya uygun olmayan bir kullanıcı adı (NUL dahil her denetim karakteri, eşlenmemiş vekil karakter, boş, yalnız boşluk ya da eksik) var olmayan bir kullanıcı adıyla aynı yanıtı alır: aynı 401, gövde ve başlıklar, oturum çerezi yok. Hiçbir durumda 500 yoktur.
- **R-2 Eşit iş.** Böyle bir giriş denemesinde yanıt verilene kadar yapılan iş, spec 0014'ün ölçüsüyle sıradan bir var olmayan kullanıcı adındakiyle aynıdır: aynı sayıda ve türde veritabanı komutu, tek bir parola doğrulaması. Kötü değer veritabanına hiç gönderilmez; arama yerine yansız bir değerle eşdeğer iş yapılır (yöntem planın kararıdır).
- **R-3 Hata ve günlük.** Yanıtta ve günlükte iç ayrıntı (SQL, Postgres hata kodu, istisna metni), girilen kullanıcı adı ve parola bulunmaz; bu denemeler bir veritabanı hatası üretmez.
- **R-4 Hiçbir hesabı etkilemez.** Bu denemeler hiçbir gerçek hesabın yanlış deneme sayacını artırmaz ve kilitlemez (ör. `admin` + NUL denemeleri `admin` hesabını kilitlemez).
- **R-5 Sıradan adlar aynen çalışır.** Türkçe ve aksanlı harfler içeren kullanıcı adları ve baştaki/sondaki boşluk ile büyük/küçük harf farkı bugünkü gibi çözülür; kilit politikası ve başarılı giriş değişmez.
- **R-6 Üretimde ayrıntı yok.** Üretim yapılandırmasında girişte beklenmeyen bir istisna (testte hata veren depoyla) ayrıntısız bir 500 ProblemDetails verir: `exception`, yığın izi, SQL ya da Postgres metni içermez. Geliştirme ortamındaki ayrıntılı sayfa üretimde yoktur.
- **R-7 Dokümantasyon.** `docs/security.md` bu davranışı (aranamayan ad = var olmayan ad, eşit iş, üretimde ayrıntısız hata) doğru anlatır; B-21 kapanır.

## User experience
none — no user interface. Giriş ekranı, hata metni ("Kullanıcı adı veya parola hatalı.") ve akış bugünkü gibidir; yalnızca olağan dışı bir kullanıcı adıyla gönderilen istek artık 500 yerine bu metni alır.

## Constraints & out of scope
- Sensitive area: kimlik doğrulama ve yetki (`docs/domain.md` madde 6); her düzeltme turu yeniden review edilir.
- Duvar saati süresi testte iddia edilmez; kanıt spec 0014'teki gibi "aynı iş yapıldı" ölçüsüdür (komut sayısı ve türü, parola doğrulama sayısı).
- Kilit politikası (5 hata, 15 dakika, kullanıcı adı başına), hata metni ve oturum davranışı değişmez; spec 0014'ün ve 0005'in testleri değişmeden yeşil kalır.
- Kapsam dışı: parola alanı, kullanıcı adı biçim ya da uzunluk politikası, giriş dışındaki uç noktaların metin alanları (senaryo adı, soru), IP hız sınırı, kurumsal OIDC (B-2). Yerel giriş ADR 0002 gereği üretimde kapanır; bu iş yalnızca Development ve test ortamındaki yolu sıkılaştırır.
- Bölme: önerilmedi; tek yetenek, 8 ölçüt.

## Acceptance criteria
- [x] AC-1 — NUL (`"admin\u0000"`, `"\u0000"`, ortada `"adm\u0000in"`) ve diğer denetim karakterleri (`\u0001`, `\u001f`, `\u007f`, `\u0085`; kırpılmayan, kullanıcı adının içinde ya da sonunda) içeren bir kullanıcı adıyla giriş, var olmayan sıradan bir ad ile aynı 401'i verir (aynı gövde ve zamana bağlı olmayan başlıklar, oturum çerezi yok); hiçbiri 500 vermez.
- [x] AC-2 — JSON'da eşlenmemiş vekil karakter içeren bir kullanıcı adı (U+D800 tek başına, U+DC00 başka harflerin arasında) 500 vermez: istek bağlayıcısı gövdeyi hesabın varlığından bağımsız bir 400 ile reddeder (A-1: ölçüm, plan 0017); üretim yapılandırmasında bu 400'ün gövdesi ayrıntı taşımaz. (Aranabilirlik yardımcısı eşlenmemiş vekili yine aranamayan ad sayar; birim testiyle sınanır.)
- [x] AC-3 — Aranamayan her ad için (AC-1, AC-2'deki adlar ile boş, yalnız boşluk ve eksik kullanıcı adı) yanıt verilene kadar yapılan veritabanı komutlarının sayısı ve türü (SELECT/UPDATE) sıradan bir var olmayan kullanıcı adındakiyle aynıdır ve parola doğrulama sayısı bire eşittir (spec 0014'ün komut sayacı ve doğrulama sayacıyla ölçülür, süre eşiğiyle değil).
- [x] AC-4 — Bu denemelerde veritabanı hata üretmez (günlükte ve yakalanan istisnalarda Postgres hatası, `22021` ya da SQL yok), yanıtta ve günlükte girilen kullanıcı adı ve parola bulunmaz.
- [x] AC-5 — `admin` hesabına karşı 10 kez `"admin\u0000"` denemesi `admin` hesabını kilitlemez ve sayacını artırmaz: sonrasında doğru parolayla `admin` girişi 200 verir.
- [x] AC-6 — Identity'nin izin verdiği noktalama içeren bir kullanıcı adıyla tohumlanan hesap (ör. `yonetici.sc-1@polsan`) doğru parolayla 200 ile girer; baştaki/sondaki boşluklu ve büyük/küçük harfi farklı yazılış aynı hesaba çözülür; yazılan Türkçe/aksanlı harfli bir ad (Identity bunu bir hesap adı olarak kabul etmez, A-2: ölçüm) sıradan bir var olmayan ad gibi aynı 401'i alır, 500 değil; mevcut `SessionSecurityTests` ve `LoginTimingTests` değişmeden yeşildir.
- [x] AC-7 — Üretim yapılandırmasında (`environment: "Production"`): AC-1'deki kullanıcı adları 401 alır; girişte beklenmeyen bir istisna (testte kullanıcı aramasında hata veren depoyla) 500 ProblemDetails verir ve gövdede `exception`, yığın izi, SQL ya da Postgres/istisna metni yoktur.
- [x] AC-8 — `docs/security.md` aranamayan adın var olmayan ad gibi yanıtlandığını, eşit işi ve üretimde ayrıntısız hata davranışını anlatır; `specs/backlog.md`'deki B-21 kapanır.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 3 (original, A-1, A-2) |
| Fix rounds | 1 |
| Review findings: real / noise / deferred | 1 / 4 / 0 (B-22 recorded from G-5) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique
Boşluklar ve kararlar (onayda kabul edilmesi istenir):
- **G-1 Hangi karakterler.** Veritabanının metin sütununda saklayamadığı değer NUL'dur; eşlenmemiş vekil karakter UTF-8'e çevrilirken hata ya da değiştirme üretebilir (Npgsql'in davranışı planın ilk adımında ölçülür). Spec daha geniş tutuldu: her denetim karakteri (`char.IsControl`) ve eşlenmemiş vekil "aranamayan ad" sayılır, çünkü böyle bir ad gerçek bir hesap adı olamaz (hesaplar yapılandırmadan tohumlanır). Biçim karakterleri, özel kullanım alanı ve benzeri veritabanının sakladığı karakterler normal yoldan gider.
- **G-2 Bağlayıcı.** JSON'da `\ud800` gibi eşlenmemiş bir vekil, istek bağlayıcısında endpoint'e hiç ulaşmadan 400 verebilir ya da değiştirme karakterine dönüşebilir. Hangisi olduğu plan sırasında ölçülür; 400 çıkarsa bu, hesabın varlığından bağımsız ve ayrıntısızsa kabul edilir ve AC-2 buna göre değişir (ölçüt değişikliği kaydı).
- **G-3 Eşit iş yöntemi.** Kötü değerle arama yerine yansız bir değerle (örneğin rastgele, var olamayacak bir ad) aynı aramayı yapmak komut sayısını ve türünü var olmayan sıradan ad ile birebir aynı tutar; aramayı atlayıp yerine eşdeğer bir okuma koymak da olur. Yöntem planın kararıdır; spec yalnızca ölçüyü sabitler (AC-3).
- **G-4 Boş ad kapsamı.** Spec 0014'ün VERIFY turu boş, yalnız boşluk ve eksik adın 4 yerine 3 komut yaptığını buldu (aramayı atlıyor) ve "bir şey sızdırmıyor" diye noise saymıştı. Bu spec onları aynı kurala bağlar (AC-3): bir yardımcı "aranabilir ad mı?" sorusunu tek yerde yanıtlar. Küçük bir kapsam genişlemesidir; istenmezse AC-3'ten bu üç ad çıkarılır.
- **G-5 Giriş dışı alanlar.** Kimliği doğrulanmış kullanıcının senaryo adı da veritabanına yazılır ve `ScenarioNameRules` denetim karakterlerini kontrol etmez; NUL içeren bir senaryo adı büyük olasılıkla aynı 500'ü verir. Bu spec'in kapsamı dışında (kimlik doğrulama gerektirir, giriş sızıntısı değildir); ship'te backlog'a ayrı madde olarak yazılması önerilir.
- **G-6 Üretim 500 testi.** `UseExceptionHandler` yalnız Development dışında açık ve `AddProblemDetails` ile ayrıntısız gövde üretir; AC-7 bunu testle sabitler. Üretim yapılandırmasının tamamı (HTTPS yönlendirmesi, HSTS) test sunucusunda farklı davranabilir; plan ölçer ve gerekirse çerez/yönlendirme farkını açıkça yazar.
- **G-7 Değer.** Yerel giriş üretimde ADR 0002 ile kapanacak; bu iş ayrıntı sızıntısı ve 500'ü kapatan küçük bir sertleştirmedir, B-21'i kapatır. Onay sorusu bu.
