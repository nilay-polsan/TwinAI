# Spec 0012 — İstek gövdesi boyut sınırı

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0012-plan.md`
- Self-critique: done

## Intent
API bugün istek gövdesini boyut sınırı koymadan okuyor: sunucunun varsayılanı yaklaşık 30 MB. Oysa en büyük meşru istek birkaç
kilobayt (500 karakterlik asistan sorusu, 100 karakterlik senaryo adı ve dört sayı). Giriş uç noktası oturumsuz çağrılabildiği
için herkes sunucuya on binlerce kat büyük gövdeler gönderip bellek ve süre harcatabilir; asistan sorusunun 500 karakter kuralı
da gövde belleğe alındıktan sonra çalışıyor. Başarı: tüm API için tek, belgeli ve ayarlanabilir bir gövde sınırı; sınırı aşan
istek gövdesi okunup işlenmeden temiz bir hatayla reddedilir, normal kullanım hiç etkilenmez. Bu spec'te yapılmayanlar: istek hızı
sınırı, zaman aşımları, başlık boyutu, ters vekil (proxy) ayarları ve arayüz.

## Requirements
- Her `/api` isteği için tek bir en büyük gövde boyutu vardır (bayt cinsinden, ayarlanabilir, belgeli varsayılanı vardır).
- Sınırı aşan gövde, istek bir kullanım senaryosuna ulaşmadan ve gövde tümüyle okunmadan reddedilir; hiçbir kayıt oluşmaz ve
  sağlayıcı çağrılmaz.
- Gövde boyutu, gövdenin gerçekte gelen baytlarıyla ölçülür; istemcinin bildirdiği uzunluğa güvenilmez (uzunluk bildirmeyen ya da
  eksik bildiren istek de aynı sınırla durdurulur).
- Ret yanıtı kullanıcıya anlaşılır ve gövdeden, yoldan ya da sunucu ayrıntısından hiçbir şey taşımaz.
- Sınırın altındaki tüm istekler bugünkü gibi çalışır: giriş, benzetim, senaryo kaydı, senaryo karşılaştırma ve asistan.
- Boyut kuralı oturum ve CSRF denetiminden önce uygulanır: aşırı büyük bir istek, oturumsuz ya da CSRF'siz olsa da, önce boyut
  nedeniyle reddedilir (ret, oturumun var olup olmadığı hakkında bilgi vermez).

## User experience
none — no user interface. Arayüz normal istekler gönderdiği için bu spec'ten etkilenmez; reddedilen istek bir API istemcisinin
göreceği yanıttır (aşağıdaki ölçütler).

## Constraints & out of scope
- Varsayılan sınır **16 KiB (16 384 bayt)**. Gerekçe: en büyük meşru gövde, 500 karakterlik sorunun en kötü kaçışlı biçimiyle
  (`\uXXXX`, karakter başına 6 bayt) yaklaşık 3 KB; senaryo kaydı ve giriş bunun altında. 16 KiB yaklaşık beş kat pay bırakır ve
  yine de varsayılandan (≈30 MB) ~1800 kat küçüktür. Değer `Http:MaxRequestBodyBytes` ayarıyla değişir.
- Kapsam dışı: istek hızı sınırı (rate limit), başlık boyutu, okuma zaman aşımları, yük (payload) sıkıştırma, ters vekil
  (nginx vb.) sınırları (docs'ta uyarı olarak anılır), 500 karakter sorusu kuralının kendisi (olduğu gibi kalır), asistan sayı
  denetimi, arayüz.
- Sensitive area: yok (`docs/domain.md` listesindeki alanlara dokunmaz); güvenlik sertleştirmesidir ve `docs/security.md`'yi
  günceller.
- Backlog: B-18'in "istek gövdesi boyut sınırı" parçasını kapatır; B-18'in kalanı açık kalır.

## Acceptance criteria
- [ ] AC-1 — Sınırın altındaki normal istekler bugünkü gibi çalışır: giriş, benzetim, senaryo kaydı, karşılaştırma ve asistan
  (500 karakterlik, her karakteri en kötü kaçışlı yazılmış soru dahil); mevcut testler değiştirilmeden yeşil kalır.
- [ ] AC-2 — Gövdesi sınırı aşan istek (`Content-Length` ile bildirilmiş) 413 alır ve kullanım senaryosuna ulaşmaz: senaryo
  kaydı sonrası liste değişmez, asistan isteğinde sağlayıcı çağrılmaz.
- [ ] AC-3 — Uzunluk bildirmeyen (parçalı) ve gerçek gövdesi sınırı aşan istek de 413 alır; sınır aşıldığında okuma durur
  (tüm gövde okunmadan).
- [ ] AC-4 — Sınır değerinde: tam 16 384 bayt gövde kabul edilir (bugünkü kurallara göre işlenir), 16 385 bayt 413 alır.
- [ ] AC-5 — 413 yanıtı `ProblemDetails` biçimindedir: Türkçe başlık, kararlı `code` = `requestTooLarge`; gövde metni, yol,
  istisna ya da yığın izi içermez ve günlüğe gövde yazılmaz.
- [ ] AC-6 — Boyut kuralı yetkiden önce çalışır: **bildirilmiş uzunluğu** sınırı aşan oturumsuz istek (giriş dahil) ve CSRF belirteci
  olmayan aşırı büyük istek 413 alır (401 ya da 400 değil); sınırın altındaki oturumsuz istek bugünkü gibi 401 alır. Uzunluk bildirmeyen
  (parçalı) oturumsuz bir istek korumalı uç noktada gövde okunmadan 401 alır (A-1 of plan 0012); giriş ucu gövdesini okuduğu için orada 413 alır.
- [ ] AC-7 — Sınır `Http:MaxRequestBodyBytes` ile değişir (daha küçük değerde bir önceki normal istek 413 olur); sıfır ya da
  negatif değer uygulamanın açılışını bir hatayla durdurur.
- [ ] AC-8 — `docs/security.md` sınırı, varsayılan değeri, ayar adını ve "ters vekilin de kendi sınırı olmalı" uyarısını yazar;
  `specs/backlog.md` B-18'den bu parçayı çıkarır.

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
