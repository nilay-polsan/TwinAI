# Spec 0077 — Yıllık özet CSV'sinde efektif yıllık faiz yüzde olarak yazılır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0077-plan.md`
- Self-critique: done
- Source: Canlı kontrol turu 2 (2026-12-28), Düşük bulgu 1; kullanıcı onayı (Nilay Cezik, 2026-12-28: "önerinle devam et" ve üç korunan assert'in değiştirilmesine "evet", koordinatör aracılığıyla aktarıldı).
- Supersedes: yok (spec 0062 ve 0066 teslim edilmiş, dokunulmaz; BR-18 `docs/domain.md`'de güncellenir)
- Depends on: yok (`main`)
- Sensitive area: yok (indirilen dosyanın biçimi; hesap yok)

## Intent
`yillik-ozet.csv` içindeki efektif yıllık faiz satırı sunucunun ham oran metnini (`0,3448888242462984371781349182`, 28 hane) yazıyordu; Excel'de okunaksızdı. Satır ekrandaki gibi yüzde olarak ve 2 ondalıkla yazılır: `Efektif yıllık faiz (%);34,49`.

## Changed behavior
- [ ] CB-1 — Yıllık özet CSV'sinde efektif yıllık faiz satırı `Efektif yıllık faiz (%);26,82` biçimindedir: ekranın yüzdesi (`formatRatioAsPercent`, spec 0053 CB-4) ile aynı rakamlar, `%` işareti ve binlik ayracı yok, ondalık virgül; ondalık noktası oran metninde iki basamak kaydırılır ve tam ortada çifte yuvarlanır (kayan noktalı sayıya hiç dönüşmez).
- [ ] CB-2 — Etiket `Efektif yıllık faiz (oran)` yerine `Efektif yıllık faiz (%)` olur (`tr.csv.yearly.effective`).
- [ ] CB-3 — `docs/domain.md` BR-18, efektif oranın ham yazılmadığını, yüzde ve 2 ondalıkla yazıldığını söyler.

## Preserved behavior
- [ ] PB-1 — Basit faizli planın yıllık CSV'sinde efektif oran satırı yoktur (BR-17); `Faiz türü;Basit` satırı ve plan/yaşlandırma CSV'leri aynen kalır (efektif oran yalnız yıllık özette yazılıyordu).
- [ ] PB-2 — Ekrandaki gösterim (`formatRatioAsPercent`, `%26,82`) değişmez; yeni yardımcı aynı kaydırmayı paylaşır.
- [ ] PB-3 — Yıllık tablo satırları, dosya adı, BOM, `;` ayracı ve para hücreleri (BR-18) değişmez.

## Out of scope
- Plan ve yaşlandırma CSV'lerinde efektif oran yoktur (taranıp doğrulandı); onlara bir şey eklenmez.
- Efektif oranın başka bir tanımı ya da basit faizde IRR (iptal edildi).

## Acceptance criteria
- [ ] AC-1 — `yearlyCsv(years, '0.268241794562545318301696')` metni `Efektif yıllık faiz (%);26,82\r\n` içerir; 28 haneli `0.3448888242462984371781349182` için `…;34,49`.
- [ ] AC-2 — `roundRatioAsPercentText` ondalık sınır, tam ortada çift yuvarlama (`0.12345` → `12.34`, `0.12355` → `12.36`), `4095` → `409500.00`, sayı olmayan metnin aynen dönmesi ve 24 haneli oranlarda kayan nokta kullanılmadığı sınanır; ekran yüzdesiyle aynı rakamları verir.
- [ ] AC-3 — Basit faizde satır yok (mevcut testler aynen geçer).
- [ ] AC-4 — Değişen korunan assert'ler yalnızca üçüdür: `csvMoney.test.ts:157`, `yearlyCsv.test.ts:29`, `YearlyCsv.test.tsx:75` (`(oran);0,268241794562545318301696` → `(%);26,82`).

## Definition of Done
- [ ] Her kriter bir teste bağlı
- [ ] `scripts/check` yeşil
- [ ] Bağımsız review yapıldı
- [ ] Spec `specs/done/`'a taşındı

## Scorecard
| Metric | Value |
|---|---|
| Spec revisions | |
| Fix rounds | |
| Review findings: real / noise / deferred | |
| Regressions introduced | |
| Bugs escaped to production | |
