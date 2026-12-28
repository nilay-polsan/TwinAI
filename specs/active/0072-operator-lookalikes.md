# Spec 0072 — İki sayı arasındaki çizgi ve harf benzerleri işlem sayılır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0072-plan.md`
- Self-critique: done
- Source: Backlog B-37 (spec 0022 VERIFY round 1, F-2) ve kullanıcı onayı (Nilay Cezik, 2026-12-28: altı spec'e de başla).
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok (asistan yanıtındaki sayı denetimi; güvenli yönde sıkılaştırma)

## Intent
AI asistan yanıtındaki sayı denetimi, saklı iki sayı arasında tek karakterlik bir işlem görürse yanıtı reddeder (türetilmiş değer, spec 0022 R-3). Bazı çizgi ve harf benzerleri bu denetimden geçiyor: kutu çizim yataylar (`─ ━` ve kardeşleri), `⁃` (U+2043), `ー` (U+30FC), `‖` (U+2016), `⁓` (U+2053), `‾` (U+203E), Yunanca `χ Χ` ve `ꭓ` (U+AB53). Bunlar da işlem sayılır; tablo hücre kenarlığı (dikey çizgiler) çalışmaya devam eder. Yanlış ret yönü güvenli yöndür.

## Changed behavior
- [ ] CB-1 — `src/Twin.Application/AssistantNumbers.cs`: `⁃ ー ‖ ⁓ ‾ χ Χ ꭓ` iki sayı arasında tek karakter olduğunda işlem sayılır (`MoreOperators` listesi).
- [ ] CB-2 — Tablo kenarlığı istisnası yalnızca **dikey** ve köşe/kavşak parçalarıyla sınırlanır: kutu çizim **yatay** karakterler (`─ ━ ┄ ┅ ┈ ┉ ╌ ╍ ═ ╴ ╶ ╸ ╺ ╼ ╾`) işlem sayılır; `|`, `¦`, `│ ┃ ║` ve diğer dikey/köşe/kavşak karakterleri işlem sayılmaz.

## Preserved behavior
- [ ] PB-1 — `| Yıl 3 | 820.000.000 |` ve `│ Yıl 3 │ 820.000.000 │` ile `¦` satırları reddedilmez; düz noktalama, para birimi, `%`, `‰`, `•`, `…`, `&` ve sözcükler işlem sayılmaz (mevcut testler aynen geçer).
- [ ] PB-2 — İki karakterli biçimler (`--`, `->`) ve sözcükle yazılan işlemler bu spec'te kapsam dışıdır (B-35).

## Out of scope
- `⁃ ー χ Χ` dışındaki harf benzerleri (B-42 türü görsel taklit); iki karakterli işlemler.

## Acceptance criteria
- [ ] AC-1 — `820.000.000 X 770.000.000 TRY.` metni, X yukarıdaki yatay kutu çizim karakterlerinden ve CB-1 listesinden her biri için reddedilir.
- [ ] AC-2 — Dikey kenarlıklı tablo satırları (`|`, `¦`, `│`, `┃`, `║`) kabul edilir.
- [ ] AC-3 — Mevcut sayı denetimi testlerinin hiçbir assert'i değişmez.

## Definition of Done
- [ ] Her kriter bir teste bağlı
- [ ] `scripts/check` yeşil
- [ ] Bağımsız review yapıldı
- [ ] B-37 backlog'dan kapatıldı (`specs/backlog.md`)
- [ ] Spec `specs/done/`'a taşındı

## Scorecard
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
