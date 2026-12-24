# Spec 0060 — Yaşlandırma CSV'sine gecikme faizi sütunu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0060-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-24): "başlat" — dört küçük spec önerisi (0060-0063).
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Gecikme faizi (spec 0052) ekranda gösteriliyor ama indirilen yaşlandırma CSV'sinde yok. Oran girilmişse CSV de dilim başına gecikme faizini ve toplamları taşımalı.

## Changed behavior
- [ ] CB-1 — `agingCsv` (`web/src/lib/loanCsv.ts`): yanıtta gecikme faizi alanları varsa (`lateInterestTry` dilimlerde, `totalLateInterestTry` ve `totalDueWithLateInterestTry` toplamlarda) dilim tablosuna "Gecikme faizi (TRY)" sütunu eklenir ve toplam bölümüne "Toplam gecikme faizi (TRY)" ile "Gecikme faizi dahil toplam (TRY)" satırları yazılır. Değerler sunucu metninden, mevcut para biçimlendirmesiyle (ondalık virgül) gelir; arayüz toplama/çarpma yapmaz.
- [ ] CB-2 — Gecikme faizi alanları yoksa (oran girilmemiş) CSV **bayt bayt aynı** kalır.
- [ ] CB-3 — Gecikme oranı ve dönemi (varsa) CSV'nin bilgi satırlarında yazılır (örn. "Gecikme faizi oranı"): plan, ekranın mevcut metinlerinden alır; sunucudan oran geri gelmiyorsa bu satır **yazılmaz** ve plana gerekçe eklenir (uydurma yok).
- [ ] CB-4 — Tarihli yaşlandırmada (spec 0054) da aynı sütunlar çıkar.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [ ] PB-2 — Arayüz finansal sayı üretmez (BR-1 yaklaşımı): CSV'ye yalnızca sunucudan gelen metin, mevcut biçimlendirme kurallarıyla yazılır; formül enjeksiyon koruması, BOM, noktalı virgül ve ondalık virgül kuralları (spec 0050) aynen geçerli.
- [ ] PB-3 — Tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Yaşlandırma dışındaki CSV'ler, gecikme faizi hesabı, API.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
