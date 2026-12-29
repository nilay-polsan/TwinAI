# Spec 0080 — Yazdırmada girdi özeti (mini)

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0080-plan.md`
- Self-critique: done
- Source: Kullanıcı kararı (Nilay Cezik, 2026-12-29): "evet" (önerilen küçük iş: yazdırma çıktısına girdi özeti); spec 0075 kapsam dışı notu ve review raporu.
- Supersedes: yok
- Depends on: spec 0075 (`main` b868f2d)
- Sensitive area: yok

## Intent
Yazdırmada form gizlendiği için (spec 0075) kâğıda çıkan ödeme planı hangi anapara, faiz ve vadeyle hesaplandığını söylemez. Sonuç gösterilirken, yalnızca yazdırmada görünen bir "Girdi özeti" bloğu eklenir: ana borç girdileri sonuç kartında, yaşlandırma ve ek ödeme girdileri kendi bölümlerinde. Ekran görünümü değişmez. Yalnızca sunum: hesaplar, API ve metinler aynı; ön yüz finansal hesap yapmaz, blok sunucuya gönderilen girdinin metnini biçimler.

## Changed behavior
- [ ] CB-1 — Ana sonuç gösterilirken sonuç kartında bir "Girdi özeti" bloğu vardır (`hidden print:block`: ekranda görünmez, yazdırmada görünür) ve hesabın yapıldığı isteğin (gösterilen sonucun `wire` girdisi) şu satırlarını taşır: Anapara (TRY), Faiz oranı, Faiz dönemi (yıllık ise "nominal" notuyla), Vade (ay), Geri ödeme yöntemi, Faiz türü (Bileşik ya da Basit) ve yalnızca başlangıç tarihi verildiyse Başlangıç tarihi (gg.aa.yyyy). Sonuç yokken blok yoktur.
- [ ] CB-2 — Yaşlandırma sonucu gösterilirken, yaşlandırma bölümünde aynı biçimde bir "Girdi özeti" bloğu vardır: Kaçıncı ay (bugün) ya da (başlangıç tarihli borçta) Bugünün tarihi, Bugüne dek ödenen (TRY) ve yalnızca gecikme faizi oranı gönderildiyse Gecikme faizi oranı ile dönemi.
- [ ] CB-3 — Ek ödeme sonucu gösterilirken, ek ödeme bölümünde aynı biçimde bir "Girdi özeti" bloğu vardır: Ek ödeme ayı (ay sonu), Ek ödeme tutarı (TRY) ve Ek ödemenin etkisi (Süreyi kısalt ya da Taksiti düşür).
- [ ] CB-4 — Bloklar, gösterilen sonuçla aynı girdiden beslenir: sonuç yalnızca istek anahtarı formla eşleşirken gösterildiği için (spec 0045/0046/0051), blok da yalnızca o sürede vardır; girdi değişip sonuç silinince blok da silinir. Tutarlar yazıldığı gibi biçimlenir (`formatExact`, yuvarlama yok), oranlar `formatRatioAsPercent` ile metin olarak yüzdeye çevrilir, tarih `formatDate` ile.
- [ ] CB-5 — Erişilebilirlik ve stil: blok `role="group"` ve adlı bir `<dl>`; metin >= slate-700; satır içi `<style>` yok; spec 0076 axe taramaları blok varken de ihlalsiz kalır.

## Preserved behavior
- [ ] PB-1 — Ekran (screen) görünümü, mevcut testlerin hiçbir assert'i ve spec 0075 yazdırma davranışları değişmez; değişmesi gereken bir test çıkarsa DURULUR ve kullanıcıya sorulur.
- [ ] PB-2 — Hesaplar, API, para biçimlendirme ve mevcut metinler değişmez; "varsayıma dayalı" ibaresi (BR-8) ve tarafsızlık (spec 0002) durur.

## Out of scope
- Yöntem karşılaştırma tablosunun girdi özeti (tablo kendi "Faiz türü" etiketini ve satırlarını zaten taşıyor); sayfa üst/alt bilgisi; tarih/saat damgası (BR-5: sistem saati yok); CSV dosyalarının değişikliği.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones proposed to the user (not written to `specs/backlog.md` unasked)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
