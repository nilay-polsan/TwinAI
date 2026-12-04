# Spec 0004 — Dar ekran düzeni

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0004-plan.md`
- Self-critique: done

## Intent
POLSAN yöneticileri uygulamayı telefonda veya dar bir pencerede de açabilmeli. Bugün 390 piksel genişlikte kenar çubuğu ekranın yarıdan fazlasını kaplıyor: içerik alanı yaklaşık 166 piksel kalıyor, karşılaştırma tablosunda yalnızca etiket sütunu görünüyor, ana sayfa formu ekranın dışına taşıyor ve çok uzun bir senaryo adı sayfayı yatay kaydırıyor (backlog B-12 ve B-13, spec 0002 doğrulamasından). Bu dilimin başarısı: oturum açmış bir kullanıcı en az 360 piksel genişlikte hiçbir sayfada yatay sayfa kaydırması görmez, menüye ve çıkışa ulaşır, geniş ekrandaki görünüm olduğu gibi kalır. Davranış, metin ve sayılar değişmez; yalnızca düzen değişir. Yeni özellik, yeni sayfa, görsel kimlik değişikliği, koyu tema, animasyon, hamburger menü ve tablet için ayrı düzen bu dilimde yoktur.

## Requirements
- **R-1 Dar ekranda menü.** 768 piksel genişliğin altında kenar çubuğu yerine ekranın üstünde bir şerit görünür: uygulama adı ve "Finansal Simülasyon" bağlantısı. 768 piksel ve üstünde kenar çubuğu bugünkü gibi kalır.
- **R-2 Kullanıcı ve çıkış.** Dar ekranda kullanıcı adı ve çıkış düğmesi görünür kalır; uzun bir kullanıcı adı kesilmez, satıra sarılır.
- **R-3 Yatay sayfa kaydırması yok.** 360 ve 390 piksel genişlikte giriş sayfasında, ana sayfada (form, sonuç tablosu, kayıtlı senaryolar listesi) ve karşılaştırma sayfasında sayfa yatay olarak kaydırılmaz.
- **R-4 Geniş tablolar kendi içinde kaydırılır.** Ekrana sığmayan bir tablo (sonuç tablosu ve karşılaştırma tablosu) kendi kapsayıcısında yatay kaydırılır; kapsayıcıya klavye ile ulaşılır ve ekran okuyucuya adı söylenir.
- **R-5 Uzun senaryo adı.** 100 karakterlik, boşluksuz bir senaryo adı kayıtlı senaryolar listesinde ve karşılaştırma başlığında sarılır, taşmaz ve tamamı okunabilir.
- **R-6 Geniş ekran değişmez.** 1024 piksel ve üstünde kabuk, ana sayfa ve karşılaştırma sayfasının görünümü bugünküyle aynıdır.
- **R-7 Yalnızca düzen.** İşlevler, metinler, sayılar ve etiketler değişmez.
- **R-8 Erişilebilirlik.** Dar ekranda menü bölgesinin adı korunur; klavye ile sırayla menü bağlantısına ve çıkış düğmesine ulaşılır; odak görünür.

## User experience
- **Akış:** Kullanıcı telefonda uygulamayı açar, giriş yapar, ana sayfada formu doldurup hesaplar, sonuç tablosuna bakar, senaryo kaydeder, kayıtlı senaryolardan 2–5 tanesini seçip karşılaştırmaya gider. Hiçbir adımda sayfayı yana kaydırması gerekmez.
- **Durumlar:** (a) 360 ve 390 piksel: üst şerit, tek sütunlu içerik; (b) 768 piksel ve üstü: kenar çubuğu; (c) 1024 piksel ve üstü: bugünkü görünüm. Her ekranın yükleniyor, hata, boş ve başarı durumları bugünkü davranışını korur.
- **Tasarım referansı:** none — the flow above is the design.
- **Erişilebilirlik:** Menü bölgesi adlandırılmış kalır, Tab sırası şerit içinde bağlantıdan çıkış düğmesine gider, odak halkası görünür, kaydırılabilir tablo kapsayıcısı klavye ile odaklanır ve adı vardır.

## Constraints & out of scope
- Sensitive area: yok (motor, veri ayrımı, KVKK veya dış servis gönderimi etkilenmez).
- Desteklenen en dar ekran 360 piksel; ölçüm 360 ve 390 pikselde.
- Kapsam dışı: hamburger menü, koyu tema, animasyon, yeni görsel kimlik, tablet için ayrı düzen, yazı boyutunu büyütme (yakınlaştırma) için ayrı iyileştirme, yeni menü öğesi, API ve veri değişikliği.
- Kanıt ekran görüntüsü ve ölçümle alınır (`docs/testing.md`, Evidence for UI criteria); görüntüler depoya girmez.
- Bölme: önerilmedi; tek spec (tek yetenek, 10 ölçüt) — Nilay Cezik, 2026-12-04.

## Acceptance criteria
- [x] AC-1 — 768 pikselin altında kenar çubuğu yoktur; ekranın üstünde uygulama adını ve "Finansal Simülasyon" bağlantısını içeren bir şerit görünür ve bağlantı çalışır.
- [x] AC-2 — 768 piksel ve üstünde kenar çubuğu bugünkü genişliği ve öğeleriyle görünür, üst şerit görünmez.
- [x] AC-3 — 360 ve 390 piksel genişlikte giriş sayfası yatay olarak kaydırılmaz (sayfanın yatay kaydırma genişliği görüntü alanını aşmaz).
- [x] AC-4 — 360 ve 390 piksel genişlikte ana sayfa (form, sonuç tablosu, kayıtlı senaryolar listesi) yatay olarak kaydırılmaz; sonuç tablosu ekrana sığmıyorsa kendi kapsayıcısında kaydırılır ve kapsayıcı klavye ile odaklanabilir ve erişilebilir adı vardır.
- [x] AC-5 — 360 ve 390 piksel genişlikte karşılaştırma sayfası yatay olarak kaydırılmaz; tablo kendi kapsayıcısında kaydırılır ve kaydırmadan etiket sütunu ile en az bir senaryo sütunu görünür.
- [x] AC-6 — 100 karakterlik boşluksuz bir senaryo adı, kayıtlı senaryolar listesinde ve karşılaştırma tablosunun başlığında 360 ve 390 piksel genişlikte taşmaz ve tamamı okunabilir.
- [x] AC-7 — Dar ekranda uzun bir kullanıcı adı (40 karakter) şeritte satıra sarılır; çıkış düğmesi görünür ve tıklanabilir kalır.
- [x] AC-8 — 1024 piksel ve üstünde kabuğun, ana sayfanın ve karşılaştırma sayfasının görünümü değişmemiştir (öncesi ve sonrası ekran görüntüleri aynı).
- [x] AC-9 — Mevcut ön yüz testleri değiştirilmeden (yalnızca `docs/testing.md` "Lists that grow" kuralının izin verdiği düzenlemelerle) geçer; hiçbir metin, sayı veya etiket değişmemiştir.
- [x] AC-10 — Dar ekranda menü bölgesinin adı bugünküyle aynıdır ("Ana menü"); Tab ile sırayla menü bağlantısı ve çıkış düğmesi odaklanır ve odak görünür.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 onay sonrası (clarify ve self-critique onaydan önce işlendi); plan amendment yok |
| Fix rounds | 1 (tur 1: M-1) |
| Review findings: real / noise / deferred | 1 / 2 / 0 (tur 1; tur 2 fix diff temiz; kayıt: plan `## Triage`) |
| Regressions introduced | 0. Yakalanan kusur: build kanıtında 332/328 yanlış okundu ("kaydırılır"), bağımsız review M-1 ile buldu, fix-1 ile kapandı. |
| Bugs escaped to production | 0 (henüz üretim yok) |
| Kanıt notu | AC-8: öncesi/sonrası ekran görüntüleri repo dışında (docs/testing.md Evidence policy); 1280 px'te sütun genişlikleri ve `aside` ölçümle öncesiyle aynı. CI sonucu insan beyanıyla ("CI hepsi yeşil", PR 0004, 2026-12-04) işlendi, koşu bağlantısı girilmedi. |
