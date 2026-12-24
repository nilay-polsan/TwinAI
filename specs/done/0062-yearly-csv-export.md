# Spec 0062 — Yıllık özet CSV olarak indirilir (mini)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0062-plan.md`
- Self-critique: done
- Source: Kullanıcı onayı (Nilay Cezik, 2026-12-24): "başlat" — dört küçük spec önerisi (0060-0063).
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Ödeme planı ve yaşlandırma CSV indiriliyor (spec 0050) ama yıllık özet (spec 0053) indirilemiyor. Aynı kurallarla küçük bir indirme düğmesi eklenir.

## Changed behavior
- [x] CB-1 — `yearlyCsv` (`web/src/lib/loanCsv.ts`): sütunlar Yıl, Ay sayısı, Faiz (TRY), Anapara (TRY), Ödeme (TRY), Yıl sonu kalan borç (TRY). Üstte mevcut CSV'lerle aynı bilgi satırları ("varsayıma dayalı projeksiyon", yöntem, faiz türü yalnız Basit iken) yazılır; efektif yıllık faiz varsa ayrı bir satır olarak eklenir, yoksa (basit faiz) hiç yazılmaz.
- [x] CB-2 — Yıllık tablonun yanında "CSV indir" düğmesi (`CsvDownloadButton`, mevcut davranış: BOM, noktalı virgül, ondalık virgül, formül koruması); dosya adı sabit ve diğer CSV adlarıyla aynı kuralda (örn. `yillik-ozet.csv`, plan netleştirir).
- [x] CB-3 — Değerler sunucu metninden gelir; arayüz toplama/yuvarlama yapmaz.

## Preserved behavior
- [x] PB-1 — Mevcut testlerin assert'leri aynen geçer; hiçbiri değiştirilmez, silinmez ya da atlanmaz (değişmesi gereken bir test çıkarsa DURULUR, plana yazılır ve kullanıcıya sorulur).
- [x] PB-2 — Arayüz finansal sayı üretmez (BR-1 yaklaşımı): CSV'ye yalnızca sunucudan gelen metin, mevcut biçimlendirme kurallarıyla yazılır; formül enjeksiyon koruması, BOM, noktalı virgül ve ondalık virgül kuralları (spec 0050) aynen geçerli.
- [x] PB-3 — Tarafsızlık (spec 0002), "varsayıma dayalı" (BR-8) ibaresi ve API sözleşmesi değişmez; `scripts/check` yeşil.

## Out of scope
- Yıllık özetin hesabı, PDF/Excel dosyası, diğer CSV'ler.

## Definition of Done
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [x] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [x] Spec moved to `specs/done/` (immutable there)
