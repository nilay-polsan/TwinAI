# Spec 0037 — Canlı renkli arayüz: karşılaştırma sayfası ve asistan paneli (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0037-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "arayüzü güzel yapmamışsın, renkli renkli, yenilikçi olsun"
- Design: ayrı tasarım dosyası yok; yön Intent'te. Önce/sonra ekran görüntüleri plandaki kanıt bölümünde.
- Supersedes: yok (0033'ün görünümünü değiştirir; kapalı spec dosyası değişmez)

## Intent
0033 sonrası karşılaştırma ve asistan yüzeyleri temiz ama sönük bulundu (beyaz zemin, tek indigo ton). Bu spec onları canlı hale getirir: her senaryo sütunu kendi renk kimliğini (gradyan başlık şeridi + hafif sütun tonu) alır, sayfa başlığı ve asistan paneli renkli gradyan başlıklı olur, asistan yanıt balonları ve rozetleri renklidir. Renk yalnızca **kimlik** içindir (sütunun hangi senaryo olduğunu ayırt eder); iyi/kötü/en iyi/önerilen anlamı taşımaz (spec 0002 R-6/AC-8). Yalnızca görünüm değişir: metinler, roller, davranış ve sayılar aynıdır.

## Changed behavior
- [ ] CB-1 — Karşılaştırma tablosunda her senaryo sütununun başlığı, listedeki sırasına göre (indigo, mor, fuşya, camgöbeği, kehribar, turkuaz; 6'dan sonra başa döner) gradyan renkli bir şerittir ve sütunun gövdesi aynı rengin hafif tonuyla ayrılır; renk senaryonun değerine değil yalnızca sırasına bağlıdır. Referans senaryo "(referans)" rozetiyle ve biraz daha koyu sütun tonuyla ayırt edilir.
- [ ] CB-2 — Satır başlığı sütunu (sabit sütun) dar ekranda daha geniştir ve satır başlıkları okunaklı biçimde sarılır; tablo yatay kaydırılır, kaydırma bölgesi klavyeyle odaklanabilir kalır.
- [ ] CB-3 — Karşılaştırma sayfasının başlık alanı gradyanlı bir bantır; referans seçici ve durum blokları bu yönle uyumludur.
- [ ] CB-4 — Asistan paneli gradyan başlıklı canlı bir karttır; yanıt kartında soru, yanıt ve dayandığı değerler renkli bölümler ve rozetlerdir.
- [ ] CB-5 — `ComparisonTable.tsx` satırındaki kullanılmayan `group` sınıfı kaldırılır.

## Preserved behavior
- [ ] PB-1 — `web/src/**/*.test.tsx` içindeki mevcut testler değişmeden geçer; rol, etiket ve metinler (`tr.ts`) aynıdır (yalnızca yeni anahtar eklenebilir).
- [ ] PB-2 — Nötr sunum (spec 0002 R-6/AC-8): hiçbir senaryo, satır veya sayı "en iyi/en kötü/önerilen" diye işaretlenmez; hücre sayıları renkle kodlanmaz; renk atama kuralı değerden bağımsızdır. Fark metni ve işareti aynı kalır.
- [ ] PB-3 — Asistan yanıtı düz metin (`whitespace-pre-line`), sunucunun kendi hata metni gösterilmez, yarış koruması (`inFlight`) ve `AssistantPanel`'in simülasyon sayfasındaki kullanımı aynıdır.
- [ ] PB-4 — Metin/zemin kontrastı WCAG AA (≥4.5:1); hareket yalnızca `motion-safe:`.

## Out of scope
- Kabuk, giriş, simülasyon sayfası (0034–0036), `index.css`.
- En iyi/en kötü işaretleme (spec 0002 yasaklar).
- Yeni bağımlılık, yeni metin (yalnızca gerekirse yeni `tr.ts` anahtarı), koyu tema.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
