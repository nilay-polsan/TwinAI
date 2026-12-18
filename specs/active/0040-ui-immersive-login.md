# Spec 0040 — Giriş sayfası: sürükleyici aurora arka plan ve cam kartlar (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0040-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — "biraz daha ön yüzü güzelleştir, arka fon renkli olsun, en modern site bu görünsün"
- Design: kullanıcı isteği; 0035'in görünümünü daha doygun ve hareketli yapar. Yön: doygun aurora/mesh arka plan (indigo, violet, fuchsia, cyan + sıcak pembe/turuncu vurgu), yavaş süzülen bulanık lekeler (`motion-safe`), solda büyük gradyan başlık ve yüzen cam kartlar, sağda kenarı parıltılı cam giriş kartı. Görsel kanıt: önce/sonra ekran görüntüleri (plan, Build evidence).
- Supersedes: 0035/CB-1 (arka plan ve sol sütun görünümü; iki sütunlu yerleşim, cam kart ve `aria-hidden` illüstrasyon ilkesi korunur)

## Intent
Giriş sayfası ürünün ilk izlenimi. 0035 koyu zeminde canlı bir görünüm getirdi; kullanıcı daha da modern ve renkli bir arka plan istiyor. Arka planı daha doygun ve hareketli yapıyor, sola yüzen cam kartlar ekliyor, giriş kartına parıltılı bir kenar veriyoruz. Giriş davranışı aynı kalır.

## Changed behavior
- [ ] CB-1 — Arka plan tam ekran koyu zeminde indigo, violet, fuchsia, cyan ve sıcak (pembe/turuncu) tonlarda doygun aurora/mesh gradyandır (görsel dosya yok); lekeler yavaşça süzülür. Hareket yalnızca `prefers-reduced-motion: no-preference` iken çalışır, azaltılmış harekette sayfa statiktir.
- [ ] CB-2 — Sol sütunda büyük gradyan başlık, açıklama ve en az iki yüzen cam kart (fon büyüklüğü, üye sayısı, aidat etiketleri; mini grafik çizimiyle) bulunur. Kartlar dekoratiftir: `aria-hidden`, sayı içermez, hareketi `motion-safe` ile sınırlıdır.
- [ ] CB-3 — Giriş kartı cam efektli, ince parıltılı (gradyan) kenarlıdır; birincil düğme gradyanlıdır. Masaüstünde iki sütun, mobilde (375 px) tek sütun, yatay kaydırma yok.
- [ ] CB-4 — Tüm metin/yüzey ikilileri WCAG AA (4,5:1) sağlar; yarı saydam lekelerin ve kartların metin altındaki en kötü durumu hesaplanır ve plana yazılır. Yeni metinler `tr.login.*` altına yeni anahtar olarak eklenir.

## Preserved behavior
- [ ] PB-1 — Giriş akışı aynıdır: alan etiketleri, `autoComplete` değerleri, hata iletileri, gönderirken devre dışı düğme, başarıda `/`'a yönlenme, `<h1>` marka adı, `form` `aria-labelledby`. `web/src` altındaki mevcut testler assert'leri değişmeden geçer.
- [ ] PB-2 — `Field.tsx` ve diğer sayfalar değişmez; `tr.ts`'te yalnızca yeni anahtar eklenir; yeni çalışma zamanı bağımlılığı yoktur.

## Out of scope
- Giriş dışındaki sayfalar (0039, 0041 ve sonrası); `Field.tsx` görünümü.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (B-80..B-82 kullanılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
