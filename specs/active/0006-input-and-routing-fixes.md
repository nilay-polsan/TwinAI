# Spec 0006 — Girdi ve yönlendirme düzeltmeleri

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0006-plan.md`
- Self-critique: done

## Intent
Bir yönetici yüzde alanına alışkanlıkla `+20` yazdığında sistem bunu %20 değil %2000 olarak simüle ediyor; sessiz ve
yanlış bir sonuç, finansal karar destek aracında kabul edilemez. Ayrıca uygulama yeni sürüme geçtikten sonra eski bir
derleme dosyasını isteyen tarayıcı, dosya yerine ana sayfa HTML'ini alıyor ve anlaşılmaz bir hata görüyor. Başarı: `+`
işaretli yüzde girişi yazılan değeri aynen yansıtır, olmayan bir dosya isteği açık bir "bulunamadı" ile biter. Bu spec
yalnızca bu iki küçük hatayı kapatır; test eksikleri (B-8, B-11) ayrı bir spec'e bırakıldı (0007).

## Requirements
- R-1 — Yüzde alanında kullanıcı başa `+` koyarak yazabilir; değer `+` olmadan yazılmış gibi aynı orana çevrilir
  (`+20` → %20, `+,5` → %0,5). Girişte `+` korunmaz, orana taşınmaz.
- R-2 — Oran → yüzde gösterimi (formu doldururken) mevcut davranışını korur; bu davranış testle sabitlenir.
- R-3 — Dosya adı belirten bir yol (son bölümünde nokta olan, ör. `/assets/eski.js`, `/favicon.ico`) için dosya yoksa
  yanıt 404'tür; ana sayfa HTML'i dönmez.
- R-4 — Uygulama sayfası yolları (ör. `/login`, `/compare`) ve kök yol ana sayfayı döndürmeye devam eder; var olan statik
  dosyalar olduğu gibi sunulur; `/api/...` yollarının davranışı değişmez.

## User experience
none — yeni ekran yok. Akış: kullanıcı yüzde alanına değer yazar (`+` önekli olabilir), simüle eder; gösterilen oran
yazdığı yüzdeyle tutarlıdır. Durumlar mevcut formdaki gibidir (geçerli / geçersiz giriş mesajı); yeni durum eklenmez.
Erişilebilirlik: değişiklik yok.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (yönetici girdisinin motora doğru oranla ulaşması).
- Sunucu sözleşmesi değişmez: API `+` önekli oranı eskisi gibi kabul eder; düzeltme istemcidedir.
- Kapsam dışı: B-8 (Simulation kaynak taraması `float`/`double`) ve B-11 (`Real` kaynak etiketi testi) → spec 0007.
- Split: proposed 0006 (B-7, B-9) + 0007 (B-8, B-11); kept as proposed — Nilay Cezik, 2026-12-07, hata düzeltmeleri ile
  test eksikleri ayrı kapılardan geçsin.
- Kapsam dışı: sunucunun `+` önekli oranı kabul etmesi (doğrudan API çağrısı oran gönderir, yüzde değil); B-15'e yazıldı.
- Kapsam dışı: HTTP önbellek başlıkları, eski bundle'ların saklanması, dağıtım düzeni.

## Acceptance criteria
- [ ] AC-1 — `+20` yüzde girişi `0.20` oranına çevrilir.
- [ ] AC-2 — `+,5` ve `+0.5` yüzde girişi `0.005` oranına çevrilir (virgül ve nokta; baştaki sıfırsız hali dahil `+.5`).
- [ ] AC-3 — `20`, `12,5`, `-5` girişlerinin sonucu değişmez (`0.20`, `0.125`, `-0.05`); `+` işaretli ve işaretsiz aynı
  değerler aynı sonucu verir.
- [ ] AC-4 — Geçersiz metin (`+`, `+-5`, `abc`, boş) olduğu gibi döner ve sunucu hatayı bildirir (davranış değişmez).
- [ ] AC-5 — Oran → yüzde gösterimi sabitlenir: `0.2` → `20`, `0.125` → `12,5`, `-0.05` → `-5`, `0` → `0`.
- [ ] AC-6 — Olmayan dosya yolu (`/assets/missing.js`, `/favicon.ico`): oturum açıkken 404, anonim istekte 401 (varsayılan-reddet); ikisinde de yanıt gövdesi ana sayfa HTML'i değildir.
- [ ] AC-7 — Sayfa yolları (`/`, `/login`, `/compare`, bilinmeyen noktasız yollar) 200 ve ana sayfa HTML'i döner.
- [ ] AC-8 — Var olan statik dosya (`/assets/` altındaki gerçek bir dosya) 200 ve kendi içeriğiyle döner.
- [ ] AC-9 — `/api/...` yolları değişmeden çalışır: bilinmeyen `/api/yok` oturum açıkken 404, anonim istekte 401 döner; ana sayfa HTML'i dönmez.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
