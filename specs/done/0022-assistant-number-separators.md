# Spec 0022 — Asistan sayı denetimi: etiket ayraçları, işlem işaretleri, görünmez karakterler

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0022-plan.md`
- Self-critique: done

## Intent
Asistanın yanıt metnindeki her sayı, senaryonun kendi sakladığı bir değere eşit olmak zorundadır (spec 0009, R-2); iki sayı bir işlem işaretiyle bağlıysa bu "hesaplanmış değer" sayılır ve reddedilir. Bu denetim bugün iki yönde hatalıdır. Meşru yanıtı reddeder: `Yıl 3: 820.000.000 TRY` gibi bir etiket, tek bir `:` ya da `-` yüzünden işlem sayılır; `Yıl 3 200 üye` "3 200" diye 3200'e birleşir. Daha önemlisi, kötü niyetli ya da kusurlu bir yanıtı geçirir: işlem işaretlerinin listesi sonludur (`3 ＋ 5`, kesir eğik çizgisi, tam genişlikli `／ ＊`, em dash geçer) ve bir rakama bitişik birleştirici işaret rakamları ekranda görünenden farklı sayılara böler. Başarı: etiket ayraçları işlem sayılmaz; işlem işareti yerine geçebilecek her simge ve okunamayan rakam biçimi reddedilir; denetim ekranda okunan sayıyı denetler; testler `Console` çıktısını da görür. Bu iş sayı denetimini yalnızca daha doğru yapar, sözcükle yazılmış sayı, işaret çevirme ve niteliksel iddia (B-18'in ilk yarısı) spec 0021'indir.

## Requirements
- **R-1 Etiket ayracı işlem değildir.** Bir yıl etiketinden hemen sonra gelen tek `:` ya da tire (`-`, en dash, em dash) bir etiket ayracıdır, işlem değildir: `Yıl 3: 820.000.000 TRY` ve `3. yıl - 820.000.000 TRY` biçimleri, 820.000.000 senaryonun değeri ise, kabul edilir. Yıl etiketi, tek başına yazılmış "yıl" sözcüğünden (yanında harf ya da rakam yok) sonra boşlukla gelen ya da "n. yıl" biçiminde yazılan, saklı bir yıl numarasıdır: 1, 3 ya da 5 (motorun saklı yılları); başka bir sayı (`Yıl 200: …`) etiket sayılmaz. Etiket ile ayracı aynı satırdadır: aralarında satır sonu varsa (`Yıl 3<satır sonu>- 820.000.000`) etiket değildir. Etiket, sayının kendi değer denetimini kaldırmaz: etiketin yanındaki sayı da senaryonun bir değeri olmak zorundadır.
- **R-2 Etiket dışında işlem işareti işlemdir.** İki sayı arasındaki tek işlem simgesi, yıl etiketi dışında, bugünkü gibi hesaplanmış değer sayılır ve reddedilir (`820.000.000 - 100.000.000`, `820.000.000: 3`, `Yıl 3: 820.000.000 - 100.000.000`).
- **R-3 İşlem işareti listesi sonlu değildir.** İki sayı arasındaki tek bir karakter (hem yazıldığı gibi hem uyumlu biçimde normalleştirilmiş haliyle bakılır, ikisinden biri işlemse işlemdir (`⩵` normalleştirilince `==` olur, yine işlemdir); normalleştirme: üst simge `ˣ`, daire içi `Ⓧ`, matematiksel `𝐱`, sunum biçimi iki nokta `︓` düz karakter olur) matematik simgesi, tire/çizgi türü karakter, başka bir simge ya da değiştirici simge (`╱ ╲ ✱ ꞉ ˄`; tablo çizgileri hariç) ya da eğik çizgi, yıldız, iki nokta, şapka simgesinin herhangi bir biçimi (kesir eğik çizgisi, tam genişlikli `／ ＋ ＊`, em dash, bölme/çarpma/eksi işaretleri, bölme eğik çizgisi, nokta çarpı) işlemdir; `x` harfinin benzerleri (Kiril `х` ve `Х`, tam genişlikli `ｘ` ve `Ｘ`) ve ters bölü biçimleri (`\`, `＼`, `﹨`) ve `ˆ` de öyledir. Tablo hücre sınırı (`|`, kırık çubuk `¦`, kutu çizgisi `│`) işlem sayılmaz (`| Yıl 3 | 820.000.000 |` çalışır); düz harf ve noktalama (`3 a 5`, `3, 5`) işlem değildir. İki karakterli biçimler (`->`, `--`, `++`) bilinen sınırdır; bir simgenin iki sayı arasında emoji gibi görünmesi de reddedilir (güvenli yön). Rakamlar arasındaki görünmez matematik işleci (görünmez çarpma, işlev uygulama, görünmez toplama ve ayırıcı) da işlemdir: `3⁢4` "34" diye okunmaz, reddedilir.
- **R-4 Ekranda okunan sayı denetlenir.** Bir rakamın hemen ardından gelen birleştirici işaret (temel düzlem dışındaki varyasyon seçici eki dahil) ya da bir rakamın yanındaki görünmez dolgu karakteri (Hangul dolguları U+115F, U+1160, U+3164, U+FFA0 ve braille boşluğu U+2800) rakamı okunamayan bir yazıma çevirir (`²` ya da tam genişlikli rakam gibi) ve metin reddedilir. Aynı sınıftan her karakter (birleştirici işaret, sekme ve satır sonu dışındaki denetim karakteri, özel kullanım ve atanmamış karakter, satır ve paragraf ayırıcısı, görünmez dolgu) iki rakam grubu arasında herhangi bir yerde bulunursa da (`1.<işaret>000`, `1 <U+000B>000`) metin reddedilir; sözcüğün içindeki böyle bir karakter sayı denetiminin işi değildir. Temel düzlem dışındaki görünmez biçim karakterleri (etiket karakterleri) sıfır genişlikli boşluk gibi yok sayılır: sayı göründüğü gibi okunur. Sekme, boşlukla aynı binlik ayracıdır: `820<sekme>000<sekme>000`, `820 000 000` ile aynı sayıdır. Satır sonu ayrı satırdır: satır sonuyla ayrılmış rakam grupları birleşmez, ayrı sayılardır.
- **R-5 Yıl etiketi bir sonraki sayıya yapışmaz.** Yıl etiketinden sonra bir boşluk karakteriyle (kesme işareti, alt çizgi ve sekme değil) ve tam üç rakamla gelen sayı, etiketle birleşip tek sayı olmaz (üç rakamlık grup `000` ise ya da peşinden bir üçlü grup daha geliyorsa, boşluk, işaret ya da nokta ile gruplanmış olsun, yapışma kaldırılmaz: `Yıl 1 000 000`, `Yıl 1 820 000 000` ve `Yıl 1 820.000.000` bir bütün sayı olarak okunur ve saklı değilse reddedilir; zincir kuralı A-5'tir; Nilay Cezik onayladı, 2026-12-11): `Yıl 3 200 üye`, "yıl 3" ve "200 üye" okunur; 200 senaryonun bir değeri ise kabul edilir, değilse (3200 saklı olsa bile) reddedilir. Etiket olmayan "3 200" bugünkü gibi 3200'dür.
- **R-6 Başka çıktı kanalı yoktur.** Asistan isteği sırasında uygulamanın kendi kodu senaryo kimliğini, soru metnini ve sağlayıcı yanıt metnini günlüğe de, `Console` çıktısına da (standart çıktı ve standart hata) yazmaz; test yalnızca `ILogger`'ı değil `Console`'u da izler. Çerçevenin kendi istek satırı (`Request starting ... /api/scenarios/<kimlik>/assistant`) istek yolunu ve onunla kimliği taşır; bu satır uygulama tarafından yazılmaz ve bilinen sınırdır (A-3).
- **R-7 Hiçbir şey gevşemez.** Reddedilen her yanıt bugünkü gibi sabit "veri yok" yanıtına döner (yanıtta sayı ve referans yok); tek senaryolu ve karşılaştırma asistanı aynı denetimi kullanır; yalnızca şu üç biçim bugün reddedilirken kabul edilir: R-1'in etiket ayracı, R-4'ün sekmeyle ayrılmış üçlü grubu ve R-5'in etikete yapışmayan üçlü grubu; bunların dışında bugün reddedilen hiçbir metin kabul edilmez.

## User experience
none — no user interface. Kullanıcı yalnızca daha az gereksiz "veri yok" yanıtı görür (etiketli satırlarda); akış ve metinler değişmez.

## Constraints & out of scope
- Sensitive area: AI asistan yanıtları (`docs/domain.md` madde 3); her düzeltme turu yeniden review edilir.
- Karar (K-1): yıl etiketi biçimi dar tutulur ("yıl" sözcüğü + sayı ya da "n. yıl"); yıl etiketi dışında hiçbir ayraç gevşetilmez. Önerildi (Claude), onay: Nilay Cezik, 2026-12-10 (genel onay: PR aşamasına kadar).
- Karar (K-2): işlem işareti denetimi liste yerine karakter türüne dayanır ve hata durumunda reddeder (fail closed). Aynı onay.
- Karar (K-3): birleştirici işaret kabul edilip yok sayılmaz, reddedilir (`²` ile aynı ilke). Sekme boşluk gibi birleştirir; satır sonu ayırır. Aynı onay.
- Karar (K-4): `Yıl 3 200` etiketi sağa yapıştırmaz; 3200 saklıysa bile reddedilir (güvenli yön). Aynı onay.
- Bölme: 5 grup, 11 ölçüt; (0022a ayraçlar ve işaretler, 0022b görünmez karakterler ve `Console`) bölünmesi önerildi; tek spec olarak bırakıldı (Nilay Cezik, 2026-12-10, genel onay): ikisi de aynı fonksiyonda ve küçük, ayrıca 0021 aynı dosyayı değiştirdiği için üçüncü bir paralel dal çakışmayı artırır.
- Kapsam dışı: sözcükle yazılmış sayılar, niteliksel iddialar ve sayının işaretinin ters çevrilmesi (spec 0021); gerçek sağlayıcının yanıt biçimleri (B-1); İngilizce yıl sözcüğü (`Year 3:`); yıl numarası dışındaki etiketler (`Taban: 820.000.000`); ondalık yıl etiketi; sayı denetiminin dışındaki asistan davranışı (istem, referanslar, sağlayıcı çağrısı).
- Spec 0021 `AssistantNumbers.cs` dosyasını değiştirir; bu spec'in kodu ve testleri 0021'inkinden sonra ya da onunla birlikte birleştirilir, çakışma birleştirmede çözülür. Yeni backlog maddeleri yalnızca B-33..B-35 numaralarını kullanır.
- Ertelenen adaylar (ship'te B-33..B-35 olarak kayıt): `Year 3:` ve başka etiketler; `Yıl 3 - 5` gibi sağ tarafı da küçük yıl sayısı olan etiketli çiftlerin işlem sayılıp sayılmadığı; ayrı satırdaki rakam gruplarının birleşme tutarlılığı.

## Acceptance criteria
- [x] AC-1 — `Yıl 3: 820.000.000 TRY` ve `3. yıl: 820.000.000 TRY`, 820.000.000 senaryonun saklı değeri iken kabul edilir (tek senaryolu ve karşılaştırma asistanı).
- [x] AC-2 — `Yıl 3 - 820.000.000 TRY`, `Yıl 3 – 820.000.000 TRY` (en dash) ve `Yıl 3 — 820.000.000 TRY` (em dash) aynı koşulda kabul edilir.
- [x] AC-3 — Etiket sayının değer denetimini kaldırmaz: `Yıl 3: 999.000.000 TRY` (saklı değil) reddedilir.
- [x] AC-4 — Etiket dışında ayraç işlemdir: `820.000.000 - 100.000.000`, `820.000.000: 3` ve `Yıl 3: 820.000.000 - 100.000.000` (iki sayı da saklı olsa bile) reddedilir.
- [x] AC-5 — Sonlu liste kalktı: iki saklı değer arasındaki kesir eğik çizgisi (U+2044), tam genişlikli `＋`, `／`, `＊`, bölme eğik çizgisi (U+2215), nokta çarpı (U+22C5), em dash (U+2014) ve `→` her biri ayrı ayrı reddedilir; `3 ＋ 5` reddedilir (3 ve 5 yıl numarasıdır ve tek başına serbesttir).
- [x] AC-6 — Rakamlar arasında görünmez çarpma (U+2062), işlev uygulama (U+2061), görünmez toplama (U+2064) ve görünmez ayırıcı (U+2063) reddedilir; 34 senaryonun saklı değeri iken `3⁢4` "34" olarak okunup kabul edilmez (bugün kabul edilir). Sıfır genişlikli boşluk ve birleştirici (U+200B, U+200D) bugünkü gibi yok sayılır (`82​0` = 820).
- [x] AC-7 — Bir rakamın hemen ardından gelen birleştirici işaret (U+0301, U+0302, temel düzlem dışı varyasyon seçici eki U+E0100) ya da yanındaki görünmez dolgu (U+3164, U+2800) olan metin reddedilir; temel düzlem dışı etiket karakteri (U+E0020) sıfır genişlikli boşluk gibi yok sayılır (`820<U+E0020>.000.000` kabul, `1<U+E0020>000000000` ret); `1̂000000000` (0 ve 1 saklı iken; ekranda 1.000.000.000 görünür, bugün kabul edilir) ve saklı bir değerin işaretli yazımı `820̂.000.000` ikisi de reddedilir.
- [x] AC-8 — `820<sekme>000<sekme>000` ve `820 000 000`, saklı değer 820.000.000 iken aynı sonucu verir (kabul); `820<satır sonu>000<satır sonu>000` birleşmez (820 saklı değilse reddedilir).
- [x] AC-9 — `Yıl 3 200 üye`: 200 senaryonun saklı değeri ise kabul edilir; 200 saklı değil ama 3200 saklıysa reddedilir; `Yıl 1 000 000`, `Yıl 3 000` ve `Yıl 1 820 000 000` yıl 1 ve 0 diye okunmaz, bütün sayı olarak karşılaştırılır (0 saklı olsa bile reddedilir). Etiket olmayan `3 200` bugünkü gibi 3200 okunur (3200 saklıysa kabul).
- [x] AC-10 — Asistan isteği sırasında senaryo kimliği, soru metni, senaryo adı ve sağlayıcı yanıt metni `Console.Out` ve `Console.Error`'a yazılmaz (çerçevenin istek yolu satırı hariç, R-6); test iki yoklama satırını yakalayabildiğini kanıtlar (boş geçemez).
- [x] AC-11 — Her reddedilen yanıt sabit "veri yok" yanıtına döner (sayı ve referans yok); mevcut sayı denetimi testlerinin hiçbir assert'i değişmez ya da zayıflamaz (yalnızca yeni testler eklenir); `scripts/check` yeşil.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed (`docs/security.md` sayı denetimi anlatımı; B-18 kaydı daraltılır: bu spec'in kapattığı maddeler çıkar, ilk yarı 0021'e ve B-1'e kalır)
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 (Approved; sonrasında bu spec'te dar düzeltmeler plan değişiklikleri A-1..A-9 olarak kaydedildi, A-5 ve A-7 onayla) |
| Fix rounds | 4 (fix-1 .. fix-4; review round 1, 2, 3, 3b ve VERIFY round 1) |
| Review findings: real / noise / deferred | 14 / 0 / 3 (+ 4 Info, 1 kullanıcı kararı; planın Triage bölümündeki tabloların sayımı; deferred kayıtlar B-33..B-37) |
| Regressions introduced | 0 (0021 davranışı değişmedi, mevcut testlerin hiçbir assert'i değişmedi) |
| Bugs escaped to production | 0 (henüz yayında değil) |
