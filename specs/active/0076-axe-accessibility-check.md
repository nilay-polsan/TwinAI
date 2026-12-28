# Spec 0076 — Ana ekranlara otomatik erişilebilirlik denetimi (axe) (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0076-plan.md`
- Self-critique: done
- Source: parent önerisi D (erişilebilirlik denetimi); onay: Nilay Cezik, "küçükleri önce başlat", 2026-12-28
- Supersedes: yok
- Depends on: yok (`main`)
- Sensitive area: none

## Intent
Ekranların erişilebilirlik kurallarına (etiket, ad, rol, tablo başlıkları, landmark, benzersiz id, dil, başlık) uyumu şimdiye kadar yalnızca elle ve tek tek testlerle sınandı. Bu spec, ana ekranları açık durumlarında `axe-core` ile tarayan kalıcı bir test seti ekler; bir değişiklik etiketsiz alan, adsız düğme ya da başlıksız tablo getirirse CI'da kırılır. **Üretim kodu değişmez**; yalnızca test, test yardımcısı ve bir devDependency eklenir.

## Changed behavior
- [ ] CB-1 — `axe-core` (sürümü sabit, devDependency) ile bir test yardımcısı (`web/src/test/axe.ts`) eklenir: WCAG 2.0/2.1/2.2 A ve AA ile axe best-practice kural kümeleri çalışır. **Yalnızca `color-contrast` kapalıdır**, çünkü jsdom boyama ve yerleşim yapmaz, bu kural orada gerçek bir cevap veremez; kontrast mevcut renk kural testlerine (metin ≥ slate-700, hata metni ≥ rose-900, opak kartlar) bırakılır. Bu istisna yardımcının başında yazılıdır.
- [ ] CB-2 — `web/src/Accessibility.test.tsx`, şu ekranları ulaşılan durumlarında tarar ve hiçbirinde ihlal bulunmaz: giriş; Simülasyon (kayıtlı senaryo listesi, sonuç tablosu ve kaydetme, açık senaryo ve cevaplanmış asistan); Karşılaştırma (liste ve tablo); Borçlanma (form, ödeme planı ile özet/efektif oran/yıllık tablo, yöntem karşılaştırması, yaşlandırma tablosu ve grafiği, ek ödeme planı).
- [ ] CB-3 — Belge düzeyindeki kurallar (başlık, dil) jsdom'un boş belgesine değil ürünün gerçek kabuğuna karşı çalışır: testler `web/index.html`'in `<html lang>` ve `<head>` içeriğini (betik olmadan) belgeye kurar.
- [ ] CB-4 — Denetimin kırılabildiği kanıtlanır: etiketsiz giriş, adsız düğme ve metinsiz görsel içeren sahte bir DOM `label`, `button-name`, `image-alt` ihlali verir; aynı öğeler adlandırılınca ihlal yoktur.

## Preserved behavior
- [ ] PB-1 — Üretim kodu (`web/src` altındaki test olmayan dosyalar) değişmez; mevcut hiçbir test ve assert değişmez; yalnızca `package.json` ve `package-lock.json` bir devDependency satırı kazanır.
- [ ] PB-2 — `scripts/check` yeşil kalır; yeni test sunucu, veritabanı ya da ağ gerektirmez (mevcut sahte sunucuyu kullanır).

## Out of scope
- Renk kontrastının ölçülmesi (jsdom yapamaz; gerçek tarayıcıda ayrı bir tur olurdu); klavye gezinmesi ve ekran okuyucu davranışı; gerçek tarayıcıda axe; üretim kodundaki olası düzeltmeler (bu turda ihlal çıkmadı).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
