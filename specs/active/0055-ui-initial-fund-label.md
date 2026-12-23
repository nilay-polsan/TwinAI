# Spec 0055 — Başlangıç alanı adı: "Başlangıç sandık gelir büyüklüğü" (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0055-plan.md`
- Self-critique: done
- Source: Kullanıcı isteği (Nilay Cezik, 2026-12-23): canlı ekranı gördükten sonra istenen düzeltme.
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: yok

## Intent
Finansal Simülasyon formunda ilk alanın adı "Başlangıç fon büyüklüğü (TRY)". Kullanıcı bunun sandığın gelirinin büyüklüğü olduğunu belirtti ve alanın "Başlangıç sandık gelir büyüklüğü (TRY)" diye adlandırılmasını istedi.

## Changed behavior
- [ ] CB-1 — `web/src/lib/tr.ts` `form.fields.initialFund` metni "Başlangıç sandık gelir büyüklüğü (TRY)" olur. Bu alanın adını kullanan başka metinler (karşılaştırma satırı `compare.rows.initialFund` "Başlangıç fonu (TRY)", yardım/hata metinleri, asistan örnekleri) aynı terime çevrilir; plan, bulunan **tüm** yerleri listeler.
- [ ] CB-2 — "Yıl sonundaki fon büyüklüğü" gibi **sonuç** metinleri değişmez (kullanıcı yalnızca başlangıç alanını istedi); karar plana yazılır.
- [ ] CB-3 — Alan kimliği, API alan adı (`initialFundTry`) ve hesap değişmez; yalnızca görünen metin.

## Preserved behavior
- [ ] PB-1 — Mevcut testlerin assert'leri aynen geçer; bu spec'in **bilerek** değiştirdiği metin/davranışı sınayan testler dışında hiçbiri değiştirilmez, silinmez ya da atlanmaz. Değiştirilen her test planın "Build notes" bölümünde tek tek sayılır (eski → yeni, neden); bağımsız review bunu ayrıca denetler.
- [ ] PB-2 — API sözleşmesi ve hesap sonuçları, aksi belirtilmedikçe, değişmez; arayüz finansal sayı üretmez (BR-1).
- [ ] PB-3 — `scripts/check` yeşil; tarafsızlık (spec 0002) ve "varsayıma dayalı" (BR-8) ibaresi durur.

## Out of scope
- Sonuç ve grafik metinlerinin yeniden adlandırılması, API/alan kodu adları.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
