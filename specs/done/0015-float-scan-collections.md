# Spec 0015 — Kayan nokta taraması: koleksiyon ve yöntem grubu türleri

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0015-plan.md`
- Self-critique: done

## Intent
Para katmanlarını (Simulation, Domain, Application) `float`/`double`'dan koruyan tarama, spec 0011'den beri ifadenin türüne
bakıyor, ama yalnızca çıplak `float`/`double` türüne. Türü bir koleksiyon ya da genel tür olan ve içinde `double` taşıyan
ifadeler geçiyor: `var l = items.Select(decimal.ToDouble).ToArray();` (`double[]`), `var t = (1, decimal.ToDouble(d));`
(`(int, double)`), `var f = decimal.ToDouble;` (`Func<decimal, double>`). Bugün bunlar yalnızca bir eleman skaler okunduğunda
yakalanıyor; olduğu gibi başka yere verildiğinde (`Consume(l)`, bir listeye eklenip döndürüldüğünde) geçiyor. Ayrıca derleme
hataları denetlenmiyor: yalnızca "hata türü" olan ifadeler kırmızı sayılıyor, tek adaylı hatalı bir çağrı somut bir tür
döndürüp yeşil kalabiliyor. Başarı: bir ifadenin türü, ne kadar iç içe olursa olsun, `float` ya da `double` içeriyorsa test
kırmızıya düşer ve derlenmeyen kod sessizce yeşil kalmaz. Bilinçli olarak yapılmayanlar: üretim kodunda değişiklik, yeni
paket, Infrastructure ve Web taraması. Kaynak: `specs/backlog.md` B-19.

## Requirements
- R-1 — Anlam taraması bir ifadenin türünü özyinelemeli açar: dizi öğe türü, genel tür argümanları, demet öğeleri ve
  `Nullable<T>` içinde `float`/`double` varsa ifade kayan nokta sayılır (`double[]`, `IEnumerable<double>`,
  `Dictionary<string, double>`, `(int, double)`, `List<(int, double)>`, `Task<double>`, `double?[]`).
- R-2 — Yöntem grubunun doğal türü (`var f = decimal.ToDouble;` → `Func<decimal, double>`) aynı kuralla, kullanıldığı yer
  beklenmeden bildirildiği satırda yakalanır.
- R-3 — Derleme hatası bir ifadenin türü sağlam görünse bile taramayı kırmızıya düşürür: derlemenin hata düzeyindeki tanılamaları
  (örneğin yanlış sayıda argümanla çağrılan tek adaylı bir yöntem) kendi mesajıyla bildirilir. İki bilinçli istisna: sabit
  değerli gerçek `nameof(...)` çağrısı (spec 0011) ve kaynak üretecinin dolduracağı kısmi yöntem (`[GeneratedRegex]`; üretilen
  kod taranmaz). Başka hiçbir hata sessizce geçmez.
- R-4 — Meşru genel türler kırmızı vermez: `decimal`, `int` ve `string` taşıyan diziler, listeler, sözlükler, demetler, görevler
  ve yöntem grupları (`IEnumerable<decimal>`, `Dictionary<string, decimal>`, `(int, decimal)`, `Func<decimal, decimal>`).
- R-5 — Bugünkü davranış korunur: spec 0011'in ve ondan önceki sözdizimi kurallarının bütün örnekleri değiştirilmeden geçer;
  mesaj biçimi (`dosya:satır: metin`, satır başına bir kez, çözülemeyen için `çözülemedi`) aynen kalır; üç katmanın dosyaları
  gerçekten okunur.
- R-6 — B-19'da sayılan ek örnekler testle sabitlenir: lambda içinde `float`, üçlü işleçli `var`, `nameof(Bogus)`.
- R-7 — Tarama `scripts/check`'i spec 0011'in bütçesinin ötesinde uzatmaz: derleme ve tanılama okuması test çalıştırmasında bir
  kez yapılır (aynı derleme üzerinden, ikinci bir derleme kurulmaz).

## User experience
none — no user interface.

## Constraints & out of scope
- Sensitive area: Finansal hesaplama motoru (BR-1, kuruş hassasiyeti). Değişiklik yalnızca test ve belge katmanındadır; amaç
  BR-1 korumasını güçlendirmektir.
- Yalnızca `tests/Twin.Architecture.Tests` ve belgeler değişir. `src/` değişmez; yeni paket yok.
- Bir test üretim kodunda gerçek bir `float`/`double` ya da derleme hatası bulursa durulur ve bulgu ayrı iş olarak ele alınır;
  tarama bulguyu gizlemek için gevşetilmez (spec 0008 ve 0011'deki kural).
- Spec 0011'in hiçbir kriteri yanlış hâle gelmez; bu spec onları genişletir (0011/AC-1 ve AC-4'ün kapsamı büyür), bu yüzden
  `Supersedes` yok.
- Kapsam dışı: Infrastructure ve Web taraması; kaynak üreteçlerinin ürettiği kod; `#if` ile kapatılmış bloklar; `dynamic`;
  `unsafe`/işaretçi kodu; bir türün alanlarının ve özelliklerinin içine bakmak (`TimeSpan.TotalSeconds` zaten kendi ifadesiyle
  `double` olarak yakalanıyor).
- Süre bütçesi (R-7): mimari test adımı, spec 0011 sonrası `main`'e göre en fazla 10 saniye uzar; ölçülen önce/sonra değerleri
  plan kanıtına yazılır.
- Docs: `docs/conventions.md` içindeki BR-1 taraması cümlesi, taramanın koleksiyon ve genel türlerin içine de baktığını ve
  derleme hatalarını kırmızı saydığını söyler; `FloatingPointScan` üst açıklaması güncellenir. Backlog B-19 ship'te silinir.

## Acceptance criteria
- [x] AC-1 — Şu parçalar, her biri tek satır ve `double`/`Double` sözcüğü içermeden, yakalanır: `var l = items.Select(decimal.ToDouble).ToArray();`
  (`double[]`), `var e = items.Select(decimal.ToDouble);` (`IEnumerable<double>`), `var m = items.ToDictionary(k => k, k => decimal.ToDouble(k));`
  (`Dictionary<_, double>`), ve olduğu gibi başka yere verilen `Consume(items.Select(decimal.ToDouble).ToArray());`.
- [x] AC-2 — Demet, `Nullable` ve iç içe türler yakalanır: `var t = (1, decimal.ToDouble(d));`, `var u = (decimal.ToDouble(d), 1);`,
  `var q = Task.FromResult(decimal.ToDouble(d));`, `var n = new List<(int, double?)>();` (anahtar sözcük `double` sözdizimi
  kuralıyla da yakalanır; tür kuralının tek başına yakaladığı örnekler anahtar sözcüksüz olanlardır).
- [x] AC-3 — Yöntem grubunun doğal türü bildirildiği satırda yakalanır: `var f = decimal.ToDouble;`; `decimal` karşılığı
  (`var h = decimal.Negate;`) yakalanmaz.
- [x] AC-4 — Derleme hatası yeşil bırakılmaz: tek adaylı bir yöntemin yanlış sayıda argümanla çağrısı (`var r = Helper.Rate(1, 2, 3);`,
  `Helper.Rate` `decimal` döndürüyor) ve türü sağlam görünen başka bir hata, `dosya:satır: derleme hatası CSxxxx: metin`
  mesajıyla başarısız olur (bir satır için bir kez); sabit değerli gerçek `nameof(x)` ve `[GeneratedRegex]` kısmi yöntemi
  başarısız olmaz; bugünkü Simulation, Domain ve Application kaynağında bu iki istisna dışında hata yoktur.
- [x] AC-5 — B-19'un ek örnekleri sabitlenir: lambda içinde `float` (`Func<decimal, object> f = z => (float)z;`) yakalanır, üçlü
  işleçli `var v = a > 0 ? decimal.ToDouble(a) : 0;` yakalanır, `var s = nameof(Bogus);` çözülemedi olarak başarısız olur.
- [x] AC-6 — Meşru genel türler yeşil kalır: `var l = items.Select(x => (decimal)x).ToList();`, `Dictionary<string, decimal>`, `(int, decimal)`,
  `Task.FromResult(a)` (`Task<decimal>`), `var h = decimal.Negate;`, `IEnumerable<int>`; spec 0011'in ve sözdizimi kurallarının
  bütün mevcut örnek testleri değiştirilmeden geçer.
- [x] AC-7 — Bugünkü para katmanı kaynağında tarama temizdir (yeşil), `src/` altında hiçbir dosya değişmemiştir ve mesaj biçimi
  (`dosya:satır: metin`, satır başına bir kez, boş dosya kümesi kırmızı) korunur.
- [x] AC-8 — Süre: mimari testlerin tamamı, spec 0011 sonrası `main`'in süresinden en fazla 10 saniye uzun sürer (ölçülen önce/sonra
  değerleri plan kanıtında); tanılama okuması mevcut derleme üzerinden yapılır, ikinci bir derleme kurulmaz.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 after approval |
| Fix rounds | 3 (test-only apart from small scan changes) |
| Review findings: real / noise / deferred | 7 / 8 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

Evidence notes: CHECK GREEN (full, 8 steps, 129 s) at fix-3 @900b235 (Architecture 159, Simulation 33, Application 133, Web integration 95); the commits since are plan docs and a merge of main, which CI checks. `git diff main -- src` is empty, no new package. VERIFY broke the scan on purpose in a copy outside the repo (array branch, type-argument branch, ContainingType, depth cap in three ways, diagnostics, the GeneratedRegex allow-list in three ways, the nameof skip, Type versus ConvertedType, scan layers, a double-containing expression and a compile error planted in each of the three production layers) and ran 40+ hostile samples; two mutations stayed green because the checks are redundant defences. It found one false red that already existed in spec 0011's scan (omitted-size array expressions in method bodies), closed in fix-3. Review rounds closed three further Low findings (depth cap silent green, nested types, a look-alike GeneratedRegex attribute in the same namespace). Time cost: about 2 s for the Architecture tests, no measurable change. The scan skips the name of a constant nameof call and the omitted array size, and allows the one CS8795 of the real GeneratedRegex partial method. Open limits: a keywordless pointer type is not opened (unsafe code is a compile error anyway).
