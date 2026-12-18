# Spec 0041 — Bento yerleşimli, cam kartlı simülasyon sayfası ve parıltılı grafik (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0041-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-18) — "biraz daha ön yüzü güzelleştir, arka fon renkli olsun, en modern site bu görünsün"
- Design: ayrı tasarım dosyası yok; yön Intent'te. Önce/sonra ekran görüntüleri plandaki kanıt bölümünde.
- Supersedes: yok (0036'nın görünümünü değiştirir; kapalı spec dosyası değişmez)

## Intent
0036 sonrası simülasyon sayfası renkli ama hâlâ "kutu kutu alt alta". Bu spec sayfayı modern bir bento düzenine çevirir: sayfanın arkasında canlı renk lekeleri, üstünde yarı saydam (cam) kartlar; form tek satırda, sonuç kutuları geniş ve büyük rakamlı, grafik ve tablo yan yana farklı boyutlarda, kayıtlı senaryolar kart ızgarasıdır. Grafikte parıltılı çizgi ve gradyan alan, formda renkli ikon rozetleri ve yumuşak odak halkası bulunur. Renk yalnızca **kimlik ve süstür**: iyi/kötü, değere bağlı renk yoktur (spec 0002, 0032). Yalnızca görünüm değişir; metinler, roller, davranış ve sayılar aynıdır.

## Changed behavior
- [ ] CB-1 — Sayfa kendi renk lekelerini eklemez (renkli zemin tek yerde, uygulama kabuğunda, spec 0039; review sonrası değişiklik: çift katman ve performans); tüm içerik (form, sonuçlar, grafik, tablo, kayıtlı senaryolar) en az %80 opak, bulanık arka planlı cam kartların içindedir; kart içindeki metin lekeden bağımsız olarak AA (≥4,5:1) karşıtlığındadır.
- [ ] CB-2 — Masaüstünde (lg ve üstü) bento düzeni: form dört alan tek satırda; sonuç kutuları üç sütun, büyük rakamlı; grafik (5/12) ve tablo (7/12) yan yana; kayıtlı senaryolar kart ızgarası. Mobilde (375 px) tek sütun, yatay taşma yok; tablo kendi kaydırma bölgesinde.
- [ ] CB-3 — Grafikte senaryo çizgisi parıltılıdır (bulanık gölge çizgisi, `aria-hidden`), alan gradyanı ve gradyanlar `userSpaceOnUse`'tur; tüm değerler eşit olsa da çizgi boyanır. Eksen sıfırdan başlar, çizgi biçimi/işaret şekli/etiketler korunur.
- [ ] CB-4 — Form alanlarının ikon rozetleri gradyanlıdır; odak halkası yumuşak (halka + dış çizgi) ve her zeminde görünürdür; sonuç kutuları ve kayıtlı senaryo kartları üzerine gelince hafifçe yükselir (yalnızca `motion-safe:`).

## Preserved behavior
- [ ] PB-1 — `web/src/**/*.test.tsx` içindeki mevcut testler değişmeden geçer; roller, etiketler, metinler (`tr.ts`, yalnızca yeni anahtar) ve DOM sırası aynıdır; `Field` giriş sayfasında da aynı çalışır.
- [ ] PB-2 — Nötrlük (spec 0002/0032): renk değere bağlı değildir; kutu tonu sıraya, nokta rengi kimliğe bağlıdır; yeşil/kırmızı yargı rengi yoktur; çizgi biçimi, işaret şekli ve etiketler renkten bağımsız ayırt edicidir.
- [ ] PB-3 — Metin/zemin kontrastı WCAG AA; hareket yalnızca `motion-safe:`; yeni çalışma zamanı bağımlılığı yoktur.

## Out of scope
- Kabuk (`Layout.tsx`, `index.css`), giriş, karşılaştırma sayfası ve asistan paneli.
- Koyu tema, yeni metin (yalnızca gerekirse yeni `tr.ts` anahtarı).

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (rezerve B-83..B-85)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
