# Spec 0039 — Uygulama kabuğu: aurora arka plan ve cam yüzeyler (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0039-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — "biraz daha ön yüzü güzelleştir, arka fon renkli olsun, en modern site bu görünsün"
- Design: kullanıcı isteği; 0034'ün sade mesh zeminini ve düz kenar çubuğunu değiştirir. Yön: çok katmanlı aurora arka plan (renkli gradyan + yavaş süzülen bulanık lekeler), cam (glassmorphism) kenar çubuğu ve üst çubuk, gradyan marka yazısı. Görsel kanıt: önce/sonra ekran görüntüleri (plan, Build evidence).
- Supersedes: 0034/CB-1, CB-2, CB-3 (kabuğun görünümü; menü, kullanıcı adı ve çıkış davranışı aynı kalır)

## Intent
Oturum açmış kullanıcının gördüğü kabuk (kenar çubuğu, üst çubuk, sayfa zemini) daha canlı ve çağdaş görünsün: zengin renkli bir aurora arka plan ve arkadaki rengi geçiren cam yüzeyler. Yalnızca görünüm; renk anlam taşımaz (spec 0002).

## Changed behavior
- [ ] CB-1 — Sayfa zemini çok katmanlı, doygun renkli bir aurora'dır (indigo, fuşya, camgöbeği, mor); az sayıda `position: fixed` bulanık leke `motion-safe:` ile yavaşça süzülür, `prefers-reduced-motion`'da durağandır. Zemin içerikle birlikte kaymaz.
- [ ] CB-2 — Kenar çubuğu ve üst çubuk cam yüzeydir (yarı saydam, bulanık arka plan): arkadaki aurora rengi geçer; metinler her zeminde WCAG AA (4,5:1) karşıtlığındadır, odak halkası her zeminde görünür.
- [ ] CB-3 — `index.css`'te yeniden kullanılabilir yardımcılar tanımlıdır: `bg-aurora`, `glass`, `glass-strong`, `glass-dark`, `gradient-text` (yalnızca kabukta kullanılır).
- [ ] CB-4 — Marka yazısı gradyan renklidir; etkin menü öğesi gradyan dolguludur (kontrast AA).

## Preserved behavior
- [ ] PB-1 — Kabuğun mantığı ve davranışı aynıdır: yükleme, anonim → `/login`, kullanıcı adı ve baş harf avatarı, çıkış (hata uyarısı `role="alert"`), tek menü öğesi `tr.nav.simulation`, `<nav aria-label>`. `web/src` altındaki mevcut testler assert'leri değişmeden geçer; `tr.ts` ve `package.json` değişmez.
- [ ] PB-2 — Mobil (768 px altı) davranış aynıdır: kenar çubuğu üst şeride döner, yatay taşma yoktur. Dekoratif öğeler `aria-hidden`; `pointer-events-none`.

## Out of scope
- Sayfa içerikleri (giriş, simülasyon, karşılaştırma): 0040–0042.
- Koyu mod.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (B-77..B-79 rezerve)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
