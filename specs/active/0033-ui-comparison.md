# Spec 0033 — Arayüz yenileme: karşılaştırma sayfası ve asistan paneli (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0033-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-17) — "ekran görselini sevmedim, daha güzel olabilir, daha yenilikçi olsun"
- Design: ayrı tasarım dosyası yok; ortak yön aşağıdaki Intent'te (0030–0033 aynı yönü paylaşır). Önce/sonra ekran görüntüleri plandaki kanıt bölümünde.
- Supersedes: yok

## Intent
POLSAN yöneticilerinin en çok baktığı iki yüzey, karşılaştırma sayfası ve asistan paneli, daha ferah ve modern görünsün. Ortak yön (0030 kabuk, 0031 giriş, 0032 simülasyon, 0033 karşılaştırma): "ferah, modern finans panosu"; indigo birincil, slate nötr, amber uyarı, rose hata; `rounded-2xl` kartlar, ince kenarlık ve hafif gölge, `tracking-tight` başlıklar, `tabular-nums` sayılar, indigo odak halkaları, hareket yalnızca `motion-safe:`. Yeni çalışma zamanı bağımlılığı yok. Yalnızca görünüm değişir: metinler, roller, davranış ve sayılar aynıdır.

## Changed behavior
<!-- Hepsi görünümle ilgili; kanıt: önce/sonra ekran görüntüsü + mevcut testlerin değişmeden geçmesi. -->
- [ ] CB-1 — Karşılaştırma sayfasında başlık alanı, referans seçici ve tablo kartlar halinde sunulur; birincil/ikincil düğmeler (Listeye dön, Yeniden dene) ve seçici yeni stildedir; yükleniyor, geçersiz ve hata durumları belirgin ve okunur bloklardır (hata rose, renk dışında metinle de anlaşılır).
- [ ] CB-2 — Karşılaştırma tablosunda satır başlığı sütunu sabit kalır ve kenarı görünür; sayılar sağa hizalı `tabular-nums`; referans senaryonun sütunu "(referans)" etiketine ek olarak nötr bir tonla ayırt edilir; yıl grupları görsel olarak ayrılır; dar ekranda tablo yatay kaydırılır ve kaydırma bölgesi klavyeyle odaklanabilir kalır.
- [ ] CB-3 — Asistan paneli kenarında indigo şerit olan ayrı bir kart olarak görünür; giriş metni bir bilgilendirme çubuğunda öne çıkar; soru alanı, sayaç, hata ve düğme yeni stildedir; yanıt kartında soru, kaynak/sağlayıcı rozetleri (amber), yanıt metni ve dayandığı değerler ayrı bölümlerdir.

## Preserved behavior
- [ ] PB-1 — `web/src/**/*.test.tsx` içindeki mevcut testler (özellikle `ComparisonPage.test.tsx`, `AssistantPanel.test.tsx`, `AssistantAfterSave.test.tsx`) assert'leri değişmeden geçer; rol, etiket ve metinler (`web/src/lib/tr.ts`) aynıdır.
- [ ] PB-2 — Nötr sunum (spec 0002 R-6/AC-8): hiçbir senaryo, satır veya sayı "en iyi", "en kötü" ya da tavsiye olarak işaretlenmez; farklar sunucudan geldiği gibi gösterilir (arayüz hesaplamaz), artı/eksi işaretli metin aynı kalır ve iyi/kötü çağrıştıran renkle kodlanmaz.
- [ ] PB-3 — Asistan yanıtı düz metin olarak gösterilir (`whitespace-pre-line`, HTML yorumlanmaz), sunucunun kendi hata metni gösterilmez, yeniden sorma ve yarış koruması (`inFlight`) davranışı aynıdır; `AssistantPanel` simülasyon sayfasında aynı props ile çalışır.

## Out of scope
- Kabuk, giriş ve simülasyon sayfası (0030, 0031, 0032); `index.css` ve renk belirteçleri.
- Tablodaki en iyi/en kötü değerlerin işaretlenmesi: spec 0002 R-6 yasaklar (kapanmış spec değişmez); istenirse yeni bir spec ve karar gerektirir.
- Yeni metin, yeni bileşen, grafik, koyu tema.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-* (UI: before/after screenshots, agent-captured, judged at SHIP)
- [ ] Spec moved to `specs/done/` (immutable there)
