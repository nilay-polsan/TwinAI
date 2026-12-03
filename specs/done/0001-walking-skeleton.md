# Spec 0001 — Walking skeleton: aidat artışı referans senaryosu

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
POLSAN yöneticileri, "aidatı %20 artırırsak 1, 3 ve 5 yıl sonra fon büyüklüğümüz ne olur?" sorusuna
sistemin kendisinden doğru ve tekrarlanabilir bir cevap almak istiyor. Bu ilk dilimin başarısı: giriş
yapmış bir yönetici birkaç parametre girer, hesaplanmış projeksiyonu "ÖRNEK VERİ" ve "varsayıma dayalı
projeksiyon" etiketleriyle görür, senaryoyu isim vererek kaydedip yeniden açabilir ve gösterilen sayılar
elle hesaplanmış referansla birebir tutar. Ürünün diğer tüm modülleri (3D ikiz, grafikler, getiri,
enflasyon, gider, üye değişimi, risk, karşılaştırma, AI asistan, raporlar) bu spec'in **dışındadır**; bu
dilim, onların üzerine kurulacağı uçtan uca zemini kanıtlar.

## Requirements
**Giriş**
- R-1: Sistem, giriş yapılmadan hiçbir ekranı veya veriyi göstermez; kullanıcı kullanıcı adı ve parola ile giriş yapar.
- R-2: Yalnızca tek bir yönetici rolü vardır; sentetik, tohumlanmış tek hesapla çalışır (parola kaynak kodunda tutulmaz).
- R-3: Kullanıcı çıkış yapabilir; çıkıştan sonra korumalı içeriğe yeniden girişsiz erişemez.

**Simülasyon (referans senaryo: aidat artışı)**
- R-4: Kullanıcı şu parametreleri girer: başlangıç fon büyüklüğü (TRY), üye sayısı (sabit), aylık aidat (TRY), aidat artış oranı (tek seferlik, ilk aydan itibaren geçerli).
- R-5: Sistem, 1., 3. ve 5. yıl sonu fon büyüklüğünü iki biçimde hesaplar: artışsız **baz** ve artışlı **senaryo**; aradaki **fark** da gösterilir. Fon büyüklüğü = başlangıç fon büyüklüğü + biriken toplam aidat (getiri, enflasyon, gider ve üye değişimi bu modelde yoktur). İlk aidat ayından itibaren artışlı tutar toplanır; 1. yıl 12, 3. yıl 36, 5. yıl 60 aidat ayıdır.
- R-6: Aynı girdi her zaman aynı sonucu verir. Parasal hesap kuruş hassasiyetindedir; yuvarlama yalnızca gösterimde yapılır.
- R-7: Sınır dışı, boş veya sayı olmayan girdi sessizce düzeltilmez: alan bazlı Türkçe hata gösterilir ve sonuç hesaplanmaz.
- R-8: Her sonuç "ÖRNEK VERİ" ve "varsayıma dayalı projeksiyon" etiketlerini taşır.

**Senaryo kaydı**
- R-9: Kullanıcı bir senaryoyu (girdiler ve sonuç) isim vererek kaydeder; kayıtlı senaryoları listeler ve yeniden açar. Kayıt değişmezdir. Uygulama yeniden başlasa da kayıtlar durur. Senaryo adı 1–100 karakterdir; boş veya yalnızca boşluktan oluşan ad ve zaten var olan ad reddedilir (üzerine yazma yoktur).

**Mimari ve doğrulama zemini**
- R-10: `docs/architecture.md`'deki 1–3 numaralı yasak bağımlılıklar otomatik testle korunur.
- R-11: `scripts/check`, planlanan adımları etkinleştirir; fast ve full profiller bu makinede çalışır.

## User experience
- **Flow:** Giriş ekranı → (başarılı giriş) → "Finansal Simülasyon" ekranı: parametre formu referans vaka değerleriyle önceden dolu ve "ÖRNEK VERİ" etiketli → "Hesapla" → sonuç tablosu (1/3/5. yıl: baz, senaryo, fark) → isim girip "Kaydet" → kayıtlı senaryolar listesi → bir kayda tıklayınca girdi ve sonuç yeniden açılır. "Çıkış" ile giriş ekranına dönülür.
- **States:**
  - Giriş ekranı: boş, yükleniyor, hatalı kimlik hatası.
  - Simülasyon ekranı: sonuç yok (boş), hesaplanıyor (yükleniyor), alan hataları, sunucuya erişilemedi hatası (girdiler korunur), başarı, yetkisiz (girişe yönlendirme).
  - Kayıtlı senaryolar: liste boş, liste dolu, açılıyor.
- **Menü:** Yalnızca çalışan öğe (Finansal Simülasyon) gösterilir; boş veya "yakında" sayfası yok.
- **Design reference:** none — the flow above is the design. Referans görsel ve marka dili (neon, cam efekti, 3D) sonraki spec'lerin konusudur.
- **Accessibility:** tüm akış klavyeyle yürütülebilir, her alanın görünür etiketi ve odak göstergesi var, metin kontrastı WCAG AA.

## Constraints & out of scope
- `Sensitive area: Finansal hesaplama motoru; Sentetik/gerçek veri ayrımı` (`docs/domain.md`).
- Para `decimal` (BR-1), saf deterministik motor (BR-5), sentetik veri etiketi (BR-7), projeksiyon ifadesi (BR-8).
- Parametre sınırları: üye sayısı 0–10.000.000 tamsayı; aylık aidat 0–1.000.000.000.000 TRY; başlangıç fon büyüklüğü 0–1.000.000.000.000 TRY (üst sınır: plan 0001 A-5, Nilay Cezik 2026-12-02); artış oranı −%50 ile +%200 (uçlar dahil).
- Ondalık hassasiyet: parasal girdi en çok 2, artış oranı en çok 2 ondalık basamak (örn. %12,50). İç hesap tam hassasiyettedir; yalnızca gösterimde kuruşa yuvarlanır (`MidpointRounding.ToEven`).
- Oturum: süre yapılandırılabilir bir varsayılandır; süre dolduğunda AC-1 geçerlidir (giriş ekranı).
- Performans: sentetik veriyle tek hesap ve gösterim 2 saniyeyi aşmaz (plan'da ölçülür, kriter değildir).
- **Out of scope:** getiri, enflasyon, gider, üye ayrılma/kazanım, reel (enflasyondan arındırılmış) gösterim (BR-4, enflasyon parametresi gelince), grafikler, 3D ikiz, risk, senaryo karşılaştırma, rapor, AI asistan, rol bazlı yetki, kullanıcıya özel kayıt ayrımı (tek hesapta tüm kayıtlar ortaktır), hatalı giriş denemesi sınırlaması (backlog B-3), kayıt silme/yeniden adlandırma, görsel kimlik ve responsive cila, gerçek veri, CI/uzak depo, dağıtım.
- Split: proposed giriş / simülasyon / kaydetme; kept as one — human (S7 accepted), 2026-11-30, walking skeleton ince bir uçtan uca dilimdir.

## Acceptance criteria
Referans vaka: başlangıç fonu 100.000.000 TRY, 50.000 üye, aylık aidat 200 TRY, artış %20 (yeni aidat 240 TRY). Elle hesap: baz → 1. yıl 220.000.000, 3. yıl 460.000.000, 5. yıl 700.000.000; senaryo → 1. yıl 244.000.000, 3. yıl 532.000.000, 5. yıl 820.000.000; fark → 24.000.000 / 72.000.000 / 120.000.000 TRY.

- [x] AC-1 — Giriş yapılmamışken simülasyon ekranına veya kayıtlı verilere gitmeye çalışan kullanıcı giriş ekranına yönlendirilir ve hiçbir veri görmez.
- [x] AC-2 — Doğru kimlikle giriş yapılınca simülasyon ekranı açılır; hatalı kullanıcı adı veya parola reddedilir ve hangisinin yanlış olduğu belli edilmez.
- [x] AC-3 — Çıkış yapan kullanıcı, yeniden giriş yapmadan korumalı içeriğe ulaşamaz.
- [x] AC-4 — Giriş sonrası parametre formu referans vaka değerleriyle önceden dolu ve "ÖRNEK VERİ" etiketli açılır; "Hesapla" ile baz, senaryo ve fark değerleri yukarıdaki elle hesaplanmış sayılarla (1., 3. ve 5. yıl) birebir eşleşir.
- [x] AC-5 — Artış oranı %0 iken senaryo değerleri baz değerlerine eşittir ve fark 0'dır.
- [x] AC-6 — Sınır değerler hesaplanır: üye sayısı 0 iken fon büyüklüğü her yılda başlangıç fonuna eşittir; üye sayısı 10.000.000 ve artış %200 ile hesap hatasız tamamlanır; artış −%50 iken aylık aidat yarıya iner (referans vakada senaryo 5. yıl 100.000.000 + 50.000 × 100 × 60 = 400.000.000).
- [x] AC-7 — Sınır dışı (negatif üye, 10.000.001 üye, −%51 veya %201 artış, negatif aidat), ondalıklı üye sayısı, izin verilenden fazla ondalık basamak (parasal girdide 3, oranda 3), boş veya sayı olmayan girdide ilgili alanın yanında Türkçe hata görünür ve sonuç hesaplanmaz.
- [x] AC-8 — Aynı girdi iki kez hesaplandığında sonuç aynıdır; kuruş hassasiyeti korunur: başlangıç fonu 0, 3 üye, aylık aidat 0,10 TRY, artış %0 iken 1. yıl fon büyüklüğü tam olarak 3,60 TRY'dir.
- [x] AC-9 — Her sonuç ekranı "ÖRNEK VERİ" ve "varsayıma dayalı projeksiyon" etiketlerini gösterir.
- [x] AC-10 — Hesaplanan senaryo isim verilerek kaydedilir; kayıtlı senaryolar listesinde görünür ve yeniden açıldığında girdiler ve sonuç kayıt anındakiyle aynıdır.
- [x] AC-11 — Uygulama yeniden başlatıldıktan sonra kayıtlı senaryolar listede durur.
- [x] AC-15 — Boş, yalnızca boşluktan oluşan veya 100 karakteri aşan senaryo adı ile zaten kayıtlı bir ad reddedilir; Türkçe hata görünür ve mevcut kayıt değişmez.
- [x] AC-12 — Arayüz her listelenen durumu gösterir: hesaplanıyor, sunucuya erişilemedi (Türkçe hata, girdiler korunur), kayıtlı senaryo yokken boş liste mesajı, hatalı giriş hatası; tüm akış klavyeyle tamamlanabilir ve her alanın görünür etiketi vardır.
- [x] AC-13 — Mimari test, `docs/architecture.md` yasak bağımlılıklarını 1–3 doğrular; yasağı ihlal eden bir referans eklendiğinde test kırmızı olur.
- [x] AC-14 — `scripts/check` planlanan adımları etkin olarak çalıştırır; fast ve full profil yeşildir ve residue testi her iki profilde temiz çıkar.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 onay sonrası (Parametre sınırları satırı: para üst sınırı 1e12, plan A-5) |
| Fix rounds | 3 (tur 1: F1 F2 F3 F5 F9; tur 2: F12; tur 3: F-V1 F-V2 F-V3) |
| Review findings: real / noise / deferred | 11 / 7 / 5 (review turları 1–3 ve VERIFY; kayıt: plan `## Triage`; ertelenenler B-5…B-9) |
| Regressions introduced | 0 (F-V1, build'de kaçan ve yalnızca gerçek uygulamayı çalıştıran VERIFY'ın yakaladığı bir kusurdu; hiçbir test onu yakalamıyordu, düzeltmeyle birlikte test eklendi) |
| Bugs escaped to production | 0 (henüz üretim yok) |
