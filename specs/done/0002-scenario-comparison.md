# Spec 0002 — Senaryo karşılaştırma

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent
POLSAN yöneticileri, aynı sorunun farklı varsayımlarla verdiği sonuçları (örn. "aidat %10, %20 veya %30 artarsa 1, 3 ve 5 yıl sonra fon büyüklüğümüz ne olur?") tek bakışta kıyaslamak istiyor. Bugün her kayıtlı senaryoyu ayrı ayrı açıp sayıları kafadan karşılaştırmak zorundalar. Bu dilimin başarısı: yönetici kayıtlı senaryolardan 2 ila 5 tanesini seçer, girdilerini ve 1., 3., 5. yıl sonuçlarını yan yana görür ve bir referans senaryoya göre ne kadar farklı olduklarını net okur. Kayıtlı senaryolar değişmez; yeni parametre, yeni hesap türü, grafik, rapor çıktısı ve kaydedilen "karşılaştırma" nesnesi bu dilimde yoktur. Sayılar nötr sunulur: hangi senaryonun "daha iyi" olduğu belirtilmez, karar yöneticidedir.

## Requirements
- **R-1 Seçim.** Kayıtlı senaryolar listesinden 2 ila 5 senaryo karşılaştırmaya seçilebilir. Üç ve daha fazla senaryo aynı anda yan yana görünür (`docs/domain.md` BR-9).
- **R-2 Karşılaştırma görünümü.** Seçilen her senaryo için şunlar yan yana gösterilir: ad, veri kaynağı, dört girdi (başlangıç fonu, üye sayısı, aylık aidat, artış oranı) ve 1., 3., 5. yıl için baz fon büyüklüğü, senaryo fon büyüklüğü ve kendi farkı. Değerler senaryonun kayıt anındaki değerleridir; yeniden hesaplanmaz.
- **R-3 Referans ve senaryolar arası fark.** Seçilen senaryolardan biri referanstır (varsayılan: ilk seçilen; kullanıcı değiştirebilir). Referans dışındaki her senaryo için, 1., 3., 5. yılda senaryo fon büyüklüğünün referansınkinden farkı gösterilir (diğer senaryo − referans; pozitif işaret fazla, negatif işaret az demektir). Referansın kendi sütununda bu fark boştur. Her fark kuruşu kuruşuna doğrudur.
- **R-4 Sayıyı yalnızca sunucu üretir.** Arayüz finansal sayı hesaplamaz (`docs/domain.md`, değişmezler); senaryolar arası farklar da sunucudan gelir ve arayüzde olduğu gibi gösterilir. Aynı seçim her zaman aynı sayıları verir (BR-5).
- **R-5 Etiketler.** Karşılaştırma ekranı "ÖRNEK VERİ" ve "varsayıma dayalı projeksiyon" etiketlerini gösterir; her senaryonun kendi veri kaynağı sütununda ayrıca görünür (BR-7, BR-8).
- **R-6 Nötr sunum.** Hiçbir senaryo, satır veya sayı "en iyi", "en kötü" ya da tavsiye olarak işaretlenmez.
- **R-7 Salt okunur.** Karşılaştırma kayıtlı senaryoları değiştirmez ve yeni kayıt oluşturmaz (BR-6). Karşılaştırmanın kendisi kaydedilmez.
- **R-8 Kalıcı görünüm.** Karşılaştırma sayfası yenilendiğinde veya adresi giriş yapmış bir kullanıcı tarafından yeniden açıldığında aynı seçim, aynı referans ve aynı sayılar görünür. Karşılaştırmadan listeye dönüldüğünde seçili senaryolar seçili kalır.
- **R-9 Yetki.** Karşılaştırma yalnızca giriş yapmış kullanıcıya açıktır.

## User experience
- **Akış:** Giriş sonrası simülasyon ekranında "Kayıtlı senaryolar" listesi → her satırda seçim kutusu (etiketi senaryo adı) → 2–5 seçim → "Karşılaştır" → karşılaştırma ekranı → "Listeye dön". Karşılaştırma ekranında referans senaryo seçilebilir.
- **Durumlar:**
  - *Liste, hiç kayıt yok:* mevcut "kayıtlı senaryo yok" mesajı; karşılaştırma yapılamaz.
  - *Liste, 2'den az seçili:* "Karşılaştır" pasif ve nedeni görünür ("En az 2 senaryo seçin").
  - *Liste, 5 seçili iken 6. seçim:* seçim kabul edilmez ve "En fazla 5 senaryo karşılaştırılabilir" mesajı görünür.
  - *Karşılaştırma yükleniyor:* "yükleniyor" göstergesi.
  - *Karşılaştırma başarılı:* tablo (aşağıdaki sütun/satır düzeni), etiketler, referans seçici.
  - *Sunucuya erişilemedi:* Türkçe hata; seçim korunur ve yeniden denenebilir.
  - *Geçersiz seçim (adreste bilinmeyen senaryo, 2'den az, 5'ten fazla veya aynı senaryonun tekrarı):* Türkçe hata, kısmi tablo gösterilmez, listeye dönüş bağlantısı vardır.
  - *Yetkisiz (oturum yok veya süresi doldu):* giriş ekranına yönlendirilir.
- **Düzen:** Senaryolar sütun, etiket sütunu sabit ve tablo dar ekranda yatay kaydırılabilir; uzun senaryo adı (100 karaktere kadar) başlıkta sarılır ve tamamı okunabilir; aynı girdili ama farklı adlı iki senaryo iki ayrı sütundur ve aralarındaki fark 0'dır; satırlar sırasıyla girdiler, 1. yıl, 3. yıl, 5. yıl (her yıl için baz / senaryo / kendi farkı / referansa göre fark). Negatif tutar gerçek eksi işaretiyle yazılır.
- **Tasarım referansı:** none — the flow above is the design.
- **Erişilebilirlik:** Tüm akış klavyeyle tamamlanır; seçim kutularının, referans seçicinin ve düğmelerin görünür etiketi vardır; tablo başlıkları hücrelerle ilişkilendirilmiştir; odak görünür.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (senaryolar arası fark sayısı üretilir); Sentetik/gerçek veri ayrımı (etiketleme).
- Bu dilimde **yok:** grafik, dışa aktarım/rapor, karşılaştırmanın kaydedilmesi, 5'ten fazla senaryo, 10 yıllık ufuk, nominal/reel ayrımı (BR-4 sonraki dilimde), sıralama/filtreleme, senaryo düzenleme veya silme.
- Karşılaştırma yeni parametre veya yeni hesap türü eklemez; kullandığı sayılar kayıtlı senaryolardandır.
- Performans hedefi (ölçülüp raporlanır, kriter değildir): 5 senaryolu karşılaştırma ≤ 2 s.
- Split: önerilmedi — tek kullanıcı yeteneği (karşılaştırma); kriter sayısı walking skeleton ile aynı büyüklükte, tek spec olarak tutuluyor (Nilay Cezik, 2026-12-03, self-critique onayı).
- Karma veri kaynağı: bugün yalnızca `Synthetic` vardır; her sütundaki kaynak etiketi ileride `Real` senaryo eklense de karışımı ayırt eder.

## Acceptance criteria
Referans veri: A = referans vaka (başlangıç fonu 100.000.000 TRY, 50.000 üye, aylık aidat 200 TRY, artış %20) → senaryo fon büyüklüğü 1. yıl 244.000.000, 3. yıl 532.000.000, 5. yıl 820.000.000; baz 220.000.000 / 460.000.000 / 700.000.000. B = aynı girdiler, artış %10 (aidat 220 TRY) → senaryo 232.000.000 / 496.000.000 / 760.000.000. C = aynı girdiler, artış %0 → senaryo 220.000.000 / 460.000.000 / 700.000.000. Elle hesap: B için 100.000.000 + 50.000 × 220 × 12 = 232.000.000 (3. yıl ×36, 5. yıl ×60); A için aylık 50.000 × 240 = 12.000.000.

- [x] AC-1 — Giriş yapmamış kullanıcı karşılaştırma ekranına gitmeye çalışınca giriş ekranına yönlendirilir ve hiçbir senaryo verisi görmez.
- [x] AC-2 — Kayıtlı senaryolar listesinde 2 ila 5 senaryo seçilebilir; 2'den az seçiliyken "Karşılaştır" pasiftir ve nedeni görünür; 5 seçiliyken 6. seçim kabul edilmez ve Türkçe mesaj görünür; karşılaştırmadan "Listeye dön" ile dönüldüğünde önceki seçim korunur.
- [x] AC-3 — A, B ve C seçilip karşılaştırılınca her senaryonun adı, veri kaynağı, dört girdisi ve 1/3/5. yıl baz, senaryo ve kendi farkı kayıt anındaki değerlerle birebir görünür (A: 244.000.000 / 532.000.000 / 820.000.000 vb. yukarıdaki sayılarla).
- [x] AC-4 — Referans A iken B için referansa göre fark −12.000.000 / −36.000.000 / −60.000.000, C için −24.000.000 / −72.000.000 / −120.000.000 TRY gösterilir (negatif sayı gerçek eksi işaretiyle); referansın kendi sütununda bu fark boştur.
- [x] AC-5 — Referans B olarak değiştirilince A için +12.000.000 / +36.000.000 / +60.000.000, C için −12.000.000 / −36.000.000 / −60.000.000 TRY gösterilir.
- [x] AC-6 — Kuruş hassasiyeti korunur: başlangıç fonu 0, 3 üye, aylık aidat 0,10 TRY, artış %0 senaryosu ile aynı girdilerle aylık aidatı 0,30 TRY olan senaryo karşılaştırılınca 1. yıl senaryo değerleri 3,60 ve 10,80, referansa göre fark tam olarak 7,20 TRY'dir; izin verilen en büyük girdilerle (başlangıç fonu ve aylık aidat 1.000.000.000.000 TRY, 10.000.000 üye, artış %200) kaydedilmiş iki senaryonun karşılaştırması taşma olmadan, tüm basamaklarıyla tamamlanır.
- [x] AC-7 — Karşılaştırma ekranı "ÖRNEK VERİ" ve "varsayıma dayalı projeksiyon" etiketlerini gösterir ve her senaryonun veri kaynağı kendi sütununda yazılıdır.
- [x] AC-8 — Hiçbir senaryo, satır veya sayı "en iyi", "en kötü" ya da tavsiye olarak işaretlenmez ve böyle bir metin görünmez.
- [x] AC-9 — Karşılaştırma açılıp kapatıldıktan sonra kayıtlı senaryolar listesi ve her senaryonun girdileri ile sonuçları öncekiyle aynıdır; yeni kayıt oluşmaz.
- [x] AC-10 — Aynı seçim ve aynı referansla (referans seçimi de adrestedir) ekran yenilenince veya adres giriş yapmış kullanıcı tarafından yeniden açılınca aynı sayılar görünür; aynı seçim iki kez istendiğinde sunucu birebir aynı sayıları verir.
- [x] AC-11 — Bilinmeyen bir senaryo, 2'den az seçim, 5'ten fazla seçim veya aynı senaryonun tekrarı içeren bir karşılaştırma isteği Türkçe bir hatayla reddedilir ve kısmi tablo gösterilmez.
- [x] AC-12 — Arayüz her listelenen durumu gösterir: yükleniyor, sunucuya erişilemedi (Türkçe hata, seçim korunur), kayıt yokken boş liste mesajı, geçersiz seçim hatası, oturum yokken girişe yönlendirme; tüm akış klavyeyle tamamlanabilir, seçim kutularının, referans seçicinin ve düğmelerin görünür etiketi vardır ve tablo başlıkları hücrelerle ilişkilidir.
- [x] AC-13 — Senaryolar arası farklar sunucudan gelir ve arayüz onları değiştirmeden gösterir: sunucu bilinçli olarak farklı bir değer döndürdüğünde arayüz o değeri olduğu gibi yazar.
- [x] AC-14 — `scripts/check` fast ve full profilde yeşildir ve residue testi her iki profilde temiz çıkar.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 onay sonrası (self-critique G1–G7 onaydan önce işlendi) |
| Fix rounds | 3 (tur 1: M-1 M-2 L-1; tur 2: F-1 F-4; tur 3: B-1 B-1b) |
| Review findings: real / noise / deferred | 8 / 6 / 4 (review turları 1–4 ve VERIFY turları 1–3; kayıt: plan `## Triage`; ertelenenler B-10…B-13) |
| Regressions introduced | 0 (F-1 ilk düzeltmesi kısmi kaldı: asıl neden BUILD'den kalan, jsdom'un görmediği bir CSS kusuruydu, yalnızca gerçek tarayıcı ölçümü yakaladı; fix-3 ile kapandı) |
| Bugs escaped to production | 0 (henüz üretim yok) |
