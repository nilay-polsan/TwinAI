# Spec 0057 — Borçlanma: "Sandık borç alıyor" seçeneği ve Taraf alanı kaldırılır (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0057-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-23): canlı ekranı gördükten sonra istenen düzeltme.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Kullanıcı "Sandık borç alıyor" seçeneğinin kaldırılmasını istedi. Hesap iki tarafta aynı olduğundan geriye tek taraf ("Sandık borç veriyor") kalır; Taraf alanı ekranda anlamsızlaşır ve tamamen kalkar.

## Changed behavior
- [ ] CB-1 — Borçlanma formunda "Taraf" alanı ve iki seçenek kalkar; arayüz isteklerde her zaman `side: "lender"` gönderir.
- [ ] CB-2 — Bu alanı anlatan metinler güncellenir: `tr.loan.intro` ("borç verirse ya da borç alırsa" → yalnızca borç verme), `sameNote` ("Hesap iki tarafta aynıdır…") kalkar, `sides.borrower`, borrower yaşlandırma başlığı ve CSV/karşılaştırma yerlerindeki yalnız-borrower metinleri silinir; lender metinleri korunur.
- [ ] CB-3 — API **değişmez**: `side` alanı ve `borrower` değeri sunucuda kabul edilmeye devam eder (geriye uyum; sunucu testleri ve sözleşme aynen). Yalnızca arayüz artık göndermez.
- [ ] CB-4 — Kaldırılan seçeneği sınayan arayüz testleri (borrower seçimi) **silinir/uyarlanır**; hangileri olduğu plana tek tek yazılır ve review denetler. Başka hiçbir test zayıflatılmaz.

## Preserved behavior
- [ ] PB-1 — Mevcut testler (kaldırılan seçeneği sınayanlar hariç) aynen geçer; API ve motor testleri hiç değişmez.
- [ ] PB-2 — `docs/domain.md` terimi ("taraf") güncellenir: arayüzde tek taraf; motor ve API iki tarafı desteklemeyi sürdürür.
- [ ] PB-3 — `scripts/check` yeşil.

## Out of scope
- Sunucudan `borrower` değerini kaldırmak (kullanıcı kararı: alan ekrandan kalkar; API uyumluluk için kalır).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
