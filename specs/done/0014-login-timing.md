# Spec 0014 — Giriş: yanıt süresi kullanıcı varlığını sızdırmasın

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0014-plan.md`
- Self-critique: done

## Intent
Yerel girişte yanlış parola verilen **var olan** bir hesap, ek veritabanı işi yapar (yanlış deneme sayacı yazılır, hesap yeniden okunur); **var olmayan** bir kullanıcı adı yalnızca parola doğrulama süresini harcar. Aradaki milisaniyelik fark, kullanıcı adının var olup olmadığını dışarıdan anlamayı mümkün kılabilir (B-14). Başarı: bir kullanıcı adının var olup olmadığı, hatalı girişin yanıtından ve yanıtı veren işin türünden anlaşılmaz. Bilinçli olarak yapılmayanlar: üretimde kapanacak yerel girişin dışında bir korumaya (kurumsal OIDC, ADR 0002) yatırım, IP başına hız sınırı, "tam sabit milisaniye" vaadi, kilit politikasının (5 hata / 15 dakika) değişmesi. Alan hassas: kimlik doğrulama ve yetki (`docs/domain.md` hassas alan 6).

## Requirements
- **R-1 Yanıt aynı kalır.** Var olmayan kullanıcı adı, var olan hesaba yanlış parola ve kilitli hesap için yanıtın durum kodu, gövdesi ve başlıkları (zamana bağlı olanlar hariç) aynıdır. Bu bugünkü davranıştır (spec 0005 R-3) ve korunur.
- **R-2 Yanıttan önceki iş eşit.** Hatalı bir girişte, yanıt istemciye verilene kadar yapılan işin türü ve miktarı üç durumda aynıdır: var olmayan kullanıcı adı, var olan hesaba yanlış parola, kilitli hesap. İşin ölçüsü: tek bir parola doğrulaması ve aynı sayıda veritabanı komutu (kullanıcı adı varsa fazladan okuma ya da yazma, yanıttan önce kalmaz). Kayıt işi yanıttan sonraya alınabilir ya da var olmayan ad için eşdeğer iş yapılabilir; hangisi olacağı planın işidir.
- **R-3 Kilit politikası aynen sürer.** Art arda 5 hatalı parola hesabı 15 dakika kilitler, kilitliyken doğru parola da reddedilir, başarılı giriş sayacı sıfırlar (spec 0005 R-1, R-2). Yanlış denemeler kayıt işi yanıttan sonraya alınsa bile kaybolmaz: sonraki deneme, öncekinin sayacı yazıldıktan sonra işlenir; 50 paralel yanlış denemede 5 sınırı tutar.
- **R-4 Başarılı giriş değişmez.** Doğru parolayla giriş bugünkü gibi 200, oturum çerezi ve sayaç sıfırlama verir.
- **R-5 Kayıt hatası sızmaz.** Başarısız denemeyi saymak ya da kaydetmek hata verirse yanıt yine aynı 401 olur ve olay günlüğe parola ve girilen kullanıcı adı olmadan yazılır (bugünkü davranış).
- **R-6 Dokümantasyon.** `docs/security.md` bu özelliği ve sınırını doğru anlatır: eşit iş (ölçülen milisaniye değil), yalnızca yerel giriş, üretimde ADR 0002 ile kapanır.

## User experience
none — no user interface. Yönetici için giriş ekranı, hata metni ("Kullanıcı adı veya parola hatalı.") ve akış bugünkü gibidir; yalnızca sunucu davranışı değişir.

## Constraints & out of scope
- Sensitive area: kimlik doğrulama ve yetki (`docs/domain.md` madde 6); her düzeltme turu yeniden review edilir.
- Duvar saati süresi testte iddia edilmez: milisaniye eşikleri CI'da kararsız olur. Kanıt "aynı iş yapıldı" ölçüsüyle verilir (parola doğrulaması ve veritabanı komutu sayısı). Bu, sabit süreli yanıt vaadi değildir.
- Kilit politikası (5 hata, 15 dakika, kullanıcı adı başına), hata metni ve mevcut oturum davranışı değişmez.
- Kapsam dışı: IP başına hız sınırı, CAPTCHA, çok faktörlü doğrulama, kurumsal OIDC (B-2), kilidin elle açılması, çok örnekli (birden fazla sunucu) kilit sayacı.
- Yerel giriş ADR 0002 gereği üretimde kapanır; bu iş yalnızca Development ve test ortamındaki yerel yolu sıkılaştırır ve B-14'ü kapatır.
- Bölme: önerilmedi; tek yetenek, 8 ölçüt.

## Acceptance criteria
- [x] AC-1 — Var olmayan kullanıcı adı, var olan hesaba yanlış parola ve kilitli hesap için yanıtın durum kodu (401), gövdesi ve zamana bağlı olmayan başlıkları aynıdır; hiçbirinde oturum çerezi verilmez.
- [x] AC-2 — Yanıt istemciye verilene kadar yapılan veritabanı komutlarının sayısı, var olmayan kullanıcı adı, var olan hesaba yanlış parola ve kilitli hesap için aynıdır (testte komut sayacıyla ölçülür, süre eşiğiyle değil).
- [x] AC-3 — Üç hatalı durumun her birinde tam bir parola doğrulaması yapılır (var olmayan ad ve kilitli hesapta sahte doğrulama), yani parola doğrulama sayısı üçünde de aynıdır.
- [x] AC-4 — Aynı kullanıcı adıyla 5 hatalı denemeden sonra doğru parola da 401 alır ve çerez verilmez; 4 hatadan sonra başarılı giriş sayacı sıfırlar (4 hata daha hesabı kilitlemez); kilit 15 dakika sonra kalkar (kontrol edilen saatle).
- [x] AC-5 — 50 paralel yanlış denemeden sonra hesap kilitlidir ve doğru parola 401 alır: yanıttan sonraya alınan ya da eşitlenen kayıt işi sayaç güncellemelerini kaybetmez.
- [x] AC-6 — Doğru parolayla giriş bugünkü gibi 200, oturum çerezi ve kullanıcı adını verir; sayaç sıfırlanır.
- [x] AC-7 — Başarısız denemeyi sayma ya da kaydetme hata verirse (testte hata verdiren depo ile) yanıt yine aynı 401'dir, gövdede iç ayrıntı yoktur ve günlükte parola ya da girilen kullanıcı adı bulunmaz.
- [x] AC-8 — `docs/security.md` özelliği ve sınırını (eşit iş, ölçülen süre değil, yalnızca yerel giriş, üretimde kapanır) anlatır; mevcut tüm testler değişmeden yeşildir.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 after approval |
| Fix rounds | 2 (fix-1 code and tests, fix-2 test-only) |
| Review findings: real / noise / deferred | 5 / 3 / 1 (B-21) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique
Boşluklar ve kararlar (onayda kabul edilmesi istenir):
- **G-1 Süre testle ispatlanamaz.** Milisaniye eşikleri kararsızdır, bu yüzden spec "aynı iş" ölçüsüne bağlandı (AC-2, AC-3). Kalan fark (kapsam oluşturma, kilit kapısı beklemesi, önbellek) kabul edilir ve belgelenir (AC-8); "sabit süre" vaadi yoktur.
- **G-2 Kilit kapısı.** Var olan hesabın denemeleri hesap başına tek tek işlenir, var olmayan adların işlenmez. Aynı hesaba eşzamanlı denemeler birbirini bekler; bu yalnızca saldırganın kendi yüküyle gözlenir ve tek bir yanıttan varlık sızdırmaz. Kapsam dışı; docs'a not.
- **G-3 Yanıttan sonra yazmanın bedeli.** Kayıt işi yanıttan sonraya alınırsa, o aralıkta süreç ölürse bir deneme sayılmaz (kilit en çok bir denemeyle gevşer). Eşdeğer iş yanıttan önce yapılırsa bu risk yoktur ama var olmayan ad için sahte bir veritabanı işi gerekir. Yöntem planın kararıdır (R-2); spec yalnızca ölçüyü sabitler.
- **G-4 Eski hesaplar.** Kilit politikası öncesi oluşmuş bir hesapta kilit kapalıdır ve ilk denemede bir yazma ile açılır (`SetLockoutEnabledAsync`). Bu ek yazma R-2'nin ölçüsüne dahildir; plan bunu da yanıttan önce eşit tutmalıdır (ya da açılışa taşımalıdır).
- **G-5 Çok örnek.** Kilit kapısı süreç içidir (`LoginAttempts` açıklaması); birden fazla sunucu örneği bu spec'te çözülmez, üretimde yerel giriş kapalı olacağı için ADR 0002 ile örtüşür.
- **G-6 Üretimde değer.** Bu iş üretimde kapanacak yolu sıkılaştırır; sentetik/dev aşamasında ve gerçek veri öncesi bir güvence olarak sınırlı değeri bilinçli kabul edilir. Onay sorusu bu.

Evidence notes: CHECK GREEN (full, 8 steps, 146 s) at fix-2 @c73c01b (Web integration 107, Application 133, Architecture 109, Simulation 33); main (spec 0012's body limit, which also touched Program.cs and the test harness) was merged afterwards without a conflict and the full check was run again before the push (see the plan's Build evidence). VERIFY broke the login path on purpose in a copy outside the repo (26 mutations: decoy writes, fake password verifications, the kind of the decoy command, an early return, different responses, lock-out threshold and window, the per-account gate, logging of the password, the name and the exception, a counter-write failure that gives 500, a lazy dummy hash, the unguarded first-attempt write); 24 were red and the two that stayed green (logging the exception message in the catch blocks) were closed in fix-2 with a store whose outer exception message holds the secret. In the exploratory runs, seven wrong attempts on a known and on an unknown name gave identical responses, headers, command counts and verification counts. The guarantee is equal work, not equal milliseconds. Open: a control character in the username gives a 500 with database detail in the Development harness (pre-existing lookup behaviour, independent of the account): B-21.
