# Spec 0079 — Borçlanma: aylık ödemenin faiz ve anapara payı grafiği (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0079-plan.md`
- Self-critique: done
- Source: parent önerisi C (borçlanma grafiği); onay: Nilay Cezik, "evet", 2026-12-29
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: none

## Intent
Borçlanma sonuç kartında yalnızca kalan borç grafiği vardı (spec 0045, `LoanBalanceChart`); aylık ödemenin ne kadarının faiz, ne kadarının anapara olduğu yalnızca tabloda okunabiliyordu. Bu spec, aynı karta ikinci bir SVG grafik ekler: her ay için taksit, altta faiz payı ve üstte anapara payı olarak yığılmış alan. Kalan borç grafiği olduğu gibi kalır (parent'ın "kalan borç + faiz/anapara" isteğinin ilk yarısı zaten vardı; bu spec yalnızca ikinci yarıyı ekler). **Yalnızca sunum**: hesap, API ve metinler aynı; grafik yalnızca planın satırlarındaki değerleri (`installmentTry`, `interestTry`, `principalTry`) çizer, ön yüz tutar hesaplamaz.

## Changed behavior
- [ ] CB-1 — Ödeme planı gösterilirken kalan borç grafiğinin altında (aynı kartta) "Aylık ödemenin dağılımı (TRY)" başlıklı bir grafik görünür: x ekseni ay, her ayda faiz payı altta ve anapara payı onun üstünde; yığının üst sınırı satırın `installmentTry` değeridir (sunucunun metni, ön yüz toplamaz). Eşit taksitte faiz payı azalıp anapara payı artar, basit faizde faiz payı sabittir; bu grafikte olduğu gibi çizilir.
- [ ] CB-2 — Grafikte yazılan her tutar sunucu metninin `formatMoney` çıktısıdır (en yüksek taksit; erişilebilir ad içinde ilk ve son ayın faiz ve anapara payı); sayıya çevirme yalnızca çizim koordinatı içindir, kayan nokta sonucu hiçbir yerde tutar olarak yazılmaz. Geçersiz bir değer çizimi bozmaz (`NaN` yazılmaz).
- [ ] CB-3 — Erişilebilirlik: `role="img"` ve anlamlı `aria-label` ("Aylık ödemenin faiz ve anapara payı: …"; "Kalan borç" ifadesini içermez, çünkü kalan borç grafiği o adla bulunur); aynı rakamlar altındaki ödeme planı tablosundadır. İki seri yalnızca renkle ayrılmaz: faiz payı çizgili desenle, anapara payı düz dolguyla çizilir ve altında "Faiz payı" / "Anapara payı" göstergesi (lejant) vardır. Metinler ≥ `slate-700`; grafik tarafsızdır (iyi/kötü sözcüğü ve vurgusu yok); gradyan yok, desen `userSpaceOnUse`, satır içi `style` yok.
- [ ] CB-4 — Yazdırmada (spec 0075) grafik görünür ve bölünmez (`print:break-inside-avoid`); dar ekranda `viewBox` ile ölçeklenir, taşmaz. Kenar durumlar: tek ödemeli plan (tek satır) alan yerine tek bir yığılmış sütun çizer; 360 aylık plan geçerli çizim verir.

## Preserved behavior
- [ ] PB-1 — Kalan borç grafiği (`LoanBalanceChart`) ve onu sınayan mevcut testler değişmez; mevcut hiçbir test ve assert değişmez, silinmez ya da atlanmaz.
- [ ] PB-2 — API, hesap, CSV ve plan tablosu değişmez; `scripts/check` yeşil kalır; Borçlanma ekranı `axe` taramasından (spec 0076) grafikle birlikte ihlalsiz geçer.

## Out of scope
- Kalan borç grafiğinin değiştirilmesi; ek ödemeli plan ya da yöntem karşılaştırması için grafik; etkileşimli ipucu/imleç; yıllık özet grafiği; yazdırma girdi özeti (spec 0080).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
