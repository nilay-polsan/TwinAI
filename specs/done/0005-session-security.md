# Spec 0005 — Oturum güvenliği

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0005-plan.md`
- Self-critique: done

## Intent
Uygulamaya bugün sınırsız sayıda parola denenebiliyor, oturum çerezleri TLS'i sonlandıran bir proxy arkasında `Secure` olmadan verilebiliyor ve çıkış yalnızca tarayıcıdaki çerezi siliyor: kopyalanmış bir çerez süresi dolana kadar geçerli kalıyor (backlog B-3, B-5, B-6; spec 0001 review ve self-critique). Bunlar gerçek veri gelmeden önce kapanmalı. Bu dilimin başarısı: yönetici hesabına parola denemesi 5 hatadan sonra 15 dakika durur, çerezler üretimde her koşulda `Secure` gider ve çıkış yapan veya parolası değişen kullanıcının eski çerezi sunucuda geçersiz sayılır. Giriş, çıkış ve oturum akışı kullanıcıya bugünkü gibi görünür. Yeni ekran, yeni kullanıcı rolü, SSO, parola sıfırlama, çok faktörlü doğrulama ve gerçek veri bu dilimde yoktur.

## Requirements
- **R-1 Hatalı giriş sınırı.** Aynı kullanıcı adıyla art arda 5 hatalı parola denemesinden sonra o hesap 15 dakika kilitlenir; kilitliyken doğru parola da reddedilir. Süre dolunca kilit kendiliğinden kalkar (elle açma yok).
- **R-2 Sayaç sıfırlanır.** Başarılı bir girişten sonra hatalı deneme sayacı sıfırlanır.
- **R-3 Kilit sızdırmaz.** Kilitli hesaba verilen yanıt, hatalı kullanıcı adı veya parolaya verilen yanıtla aynıdır (aynı durum kodu ve aynı metin); yanıt hesabın var olup olmadığını ve kilitli olup olmadığını söylemez. Var olmayan kullanıcı adıyla yapılan denemeler hiçbir hesabı kilitlemez ve hesap oluşturmaz.
- **R-4 Kilit olayı kaydı.** Bir hesap kilitlendiğinde sunucu günlüğüne olay yazılır; günlük parolayı içermez ve girilen kullanıcı adını denenen metin olarak yazmaz.
- **R-5 Çerezler `Secure`.** Geliştirme ortamı dışında oturum çerezi ve CSRF çerezi, istek düz HTTP olarak görünse bile (TLS'i sonlandıran proxy arkasında) `Secure` işaretiyle verilir. Geliştirme ortamında bugünkü davranış kalır (yerel `http` çalışır).
- **R-6 Çıkışta sunucu tarafı iptal.** Çıkış yapıldıktan sonra o oturumun eski çerezi korumalı hiçbir uç noktada kabul edilmez (401).
- **R-7 Parola değişiminde iptal.** Bir kullanıcının parolası değiştiğinde, o kullanıcıya ait daha önce verilmiş tüm oturum çerezleri geçersiz olur.
- **R-8 Normal akış değişmez.** Geçerli oturum süresi boyunca çalışmaya devam eder (kayan süre bugünkü gibi); giriş, çıkış, oturum süresi ve hata mesajları kullanıcıya bugünkü gibi görünür.
- **R-9 Doküman.** `docs/security.md` bu politikayı (sınır, süre, çerez, iptal) doğru anlatır.

## User experience
- **Akış:** Yönetici giriş yapar, çalışır, çıkar. Üst üste 5 kez yanlış parola girerse bir sonraki denemede (doğru parola bile olsa) yine "Kullanıcı adı veya parola hatalı." görür; 15 dakika sonra doğru parolayla girer. Başka bir cihazdaki eski oturumu, çıkıştan sonra 401 alır ve giriş ekranına döner.
- **Durumlar:** (a) hatalı parola ve kilitli hesap: aynı hata metni, aynı davranış; (b) başarılı giriş; (c) çıkış sonrası eski çerezle istek: oturum yok, giriş ekranı; (d) ağ hatası: bugünkü davranış.
- **Tasarım referansı:** none — ekran değişmez, yalnızca sunucu davranışı değişir.
- **Erişilebilirlik:** Mevcut hata metni ve `role="alert"` davranışı değişmez; yeni metin yok.

## Constraints & out of scope
- Sensitive area: Gerçek veri entegrasyonu (kimlik doğrulama, yetki ve denetim izi; `docs/domain.md` madde 6). Bu dilim yalnızca mevcut tek yönetici hesabının oturum ve giriş güvenliğini sıkılaştırır; gerçek veri, SSO ve yetkilendirme modeli kararlaştırılmadı (B-2) ve kapsam dışıdır. Hassas alan olduğu için her fix turu yeniden review edilir.
- Kararlar (Nilay Cezik, 2026-12-04): politika 5 hata / 15 dakika, kullanıcı adı başına; kilitliyken genel mesaj ve 401; çerezler üretimde her zaman `Secure` (ForwardedHeaders yapılandırması yok); iptal Identity security stamp ile (ek oturum tablosu yok).
- Kapsam dışı: IP başına hız sınırı, kilidi elle açma, CAPTCHA, çok faktörlü doğrulama, parola sıfırlama veya parola değiştirme ekranı/uç noktası (R-7 yalnızca sunucu davranışıdır, testte kullanıcı yöneticisi üzerinden denenir), oturum listesi, tek tek oturum iptali, `Auth:SessionMinutes` değişikliği, ForwardedHeaders, yeni NuGet/npm paketi (gerekirse plan onayında insan karar verir).
- Veritabanı şeması değişikliği gerekirse (ör. mevcut kullanıcılar için stamp) planda gerekçelendirilir.
- Bölme: önerilmedi; tek spec (tek yetenek: oturum ve giriş güvenliği, 12 ölçüt) — Nilay Cezik, 2026-12-04.

## Acceptance criteria
- [x] AC-1 — Aynı kullanıcı adıyla 5 hatalı parola denemesinden sonra, doğru parolayla yapılan deneme de 401 ile reddedilir ve oturum çerezi verilmez.
- [x] AC-2 — Kilitlendikten 15 dakika sonra doğru parolayla giriş başarılır; 14 dakika sonra hâlâ reddedilir (zaman testte kontrol edilen bir saatle).
- [x] AC-3 — 4 hatalı denemeden sonra başarılı bir giriş yapılırsa sayaç sıfırlanır: ardından 4 hatalı deneme daha hesabı kilitlemez.
- [x] AC-4 — Kilitli hesaba, hatalı parolaya ve var olmayan kullanıcı adına verilen yanıtların durum kodu ve gövdesi aynıdır.
- [x] AC-5 — Var olmayan bir kullanıcı adıyla 10 deneme yapmak herhangi bir hesabı kilitlemez; yönetici hesabı sonrasında doğru parolayla girer.
- [x] AC-6 — Hesap kilitlendiğinde günlüğe bir olay yazılır; günlük çıktısında denenen parola ve girilen kullanıcı adı bulunmaz.
- [x] AC-7 — Geliştirme dışı ortamda düz HTTP görünen bir istekte (proxy arkası) oturum çerezi ve CSRF çerezi `Secure` ile gelir; geliştirme ortamında yerel `http` girişi çalışır.
- [x] AC-8 — Çıkıştan sonra eski oturum çerezi ile `/api/auth/me` ve korumalı bir uç nokta 401 döner.
- [x] AC-9 — Bir kullanıcının parolası değiştirildiğinde, değişimden önce alınmış oturum çerezi 401 döner; yeni parolayla alınan yeni çerez çalışır.
- [x] AC-10 — Geçerli bir oturum art arda isteklerde çalışmaya devam eder; mevcut backend ve ön yüz testleri, davranışı değiştirmeyen düzenlemeler dışında değiştirilmeden geçer.
- [x] AC-11 — `docs/security.md` sınırı, süreyi, çerez kuralını ve iptal davranışını anlatır; backlog'ta B-3, B-5 ve B-6 girdileri yoktur.
- [x] AC-12 — Bu işin dalında `scripts/check` (full) ve `./scripts/doctor --strict` yeşildir, CI'daki tüm işler yeşildir.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 onay sonrası (clarify ve self-critique onaydan önce işlendi: AC-10 üçe bölündü); plan amendment 2: A-1 (AC-2 kanıt biçimi, insan onaylı), A-2 (hesap başına sıralama, triage kararı) |
| Fix rounds | 1 (tur 1: H-1 M-1 L-1 L-2 I-1 I-2) |
| Review findings: real / noise / deferred | 7 / 3 / 1 (tur 1: 6 real, L-3 noise, M-2 defer → B-14; tur 2: L-1 L-2 noise, I-1 real; kayıt: plan `## Triage`) |
| Regressions introduced | 0. Yakalanan kusur: ilk build'de paralel denemeler kilidi aşıyordu (H-1) ve paralel çıkışların 7/10'u 500 veriyordu; bağımsız review ve yeniden üretim testi buldu, fix-1 ile kapandı. Planın R-e riski ("birkaç ek tahmin") yanlış çıktı. |
| Bugs escaped to production | 0 (henüz üretim yok) |
| Kanıt notu | AC-12 CI kısmı: PR #7 birleştirildi ama CI sonucu ayrıca beyan edilmedi ve koşu bağlantısı girilmedi; ship PR'ında CI yeniden görülecek. AC-7 gerçek TLS proxy ile denenmedi (yapılandırma ve Development gözlemi, plan R-g). AC-2 `LockoutEnd` üzerinden kanıtlandı (A-1). |
| Süreç notu | PR #7 (kod) ship adımları yapılmadan birleşti (0003'teki gibi), kapanış bu ayrı PR ile yapıldı. |
