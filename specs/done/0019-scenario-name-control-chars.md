# Spec 0019 — Senaryo adında denetim karakteri

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0019-plan.md`
- Self-critique: done

## Intent
Kaydedilen bir senaryonun adına NUL ya da başka bir denetim karakteri yazılırsa kayıt büyük olasılıkla veritabanında hata verir (Postgres `22021`, "geçersiz bayt dizisi") ve kullanıcı 500 görür; NUL dışındaki denetim karakterleri ise sessizce saklanır ve listede, karşılaştırmada ve asistanın cevabında görünmez bozukluklar yaratır (B-22, spec 0017'nin G-5 bulgusu; **500 henüz ölçülmedi**, ölçüm planın ilk adımıdır). Giriş yapmış kullanıcının kaydettiği tek satırlık bir ad böyle karakterler taşıyamamalı: kayıt, anlaşılır bir ad hatasıyla reddedilir, hiçbir şey saklanmaz, 500 olmaz. Yapılmayan: ad biçimi ya da uzunluk politikasının değişmesi, görünmez biçim karakterlerinin (sıfır genişlikli boşluk, yön değiştirici) yasaklanması, mevcut kayıtların temizlenmesi.

## Requirements
- **R-1 Denetim karakteri içeren ad reddedilir.** Kırpmadan sonra adın içinde (baş ve sonda değil, çünkü kırpma onları zaten atar) NUL dahil herhangi bir denetim karakteri (C0 aralığı, DEL, C1 aralığı; sekme ve satır sonu dahil, ad tek satırdır) ya da eşlenmemiş vekil karakter bulunursa kayıt, ad alanına bağlı ve kararlı bir hata koduyla reddedilir. Hiçbir durumda 500 yoktur.
- **R-2 Hiçbir şey saklanmaz.** Reddedilen kayıt senaryo listesini ve kayıtlı senaryoları değiştirmez; veritabanı hata üretmez (günlükte ve yakalanan istisnalarda Postgres hatası, `22021` ya da SQL yok).
- **R-3 Kullanıcıya anlaşılır metin.** Hata Türkçe ve ad alanına bağlı gösterilir ("Senaryo adı denetim karakteri içeremez." ya da planın seçeceği eşdeğer metin); mevcut ad hataları (boş, çok uzun, alınmış) gibi sunulur.
- **R-4 Sıradan adlar aynen çalışır.** Türkçe ve aksanlı harfler, noktalama, boşluk, geçerli vekil çiftler (ör. emoji), baştaki/sondaki boşluk (kırpılır) ve tam 100 karakterlik ad bugünkü gibi kaydedilir; 101 karakter, boş ve alınmış ad bugünkü kodlarla reddedilir.
- **R-5 Tek ad hatası, belirli sıra.** Aynı ad birden fazla kuralı bozarsa ad alanı tek bir hata kodu alır: önce boş, sonra çok uzun, sonra geçersiz karakter. Ad hatası ile girdi alanı hataları bugünkü gibi birlikte raporlanır.
- **R-6 Mevcut kayıtlar etkilenmez.** Daha önce saklanmış adlar (içlerinde NUL dışı denetim karakteri olanlar dahil) bugünkü gibi listelenir ve açılır; bu iş bir veri temizliği yapmaz.
- **R-7 Dokümantasyon.** `docs/security.md` senaryo adı kuralını (denetim karakterleri reddedilir) doğru anlatır; B-22 kapanır.

## User experience
Akış bugünküyle aynıdır: kullanıcı kaydetme alanına adı yazar ve kaydeder. Tek yeni durum: ad denetim karakteri içeriyorsa (ör. başka bir yerden yapıştırılmış) kayıt olmaz ve ad alanının altında R-3'ün metni görünür; girilen diğer değerler korunur. Tasarım bağlantısı: none — the flow above is the design (mevcut ad hatası sunumu yeniden kullanılır, yeni görsel yoktur). Erişilebilirlik bugünkü ad hatalarıyla aynıdır (hata metni alanla ilişkili ve ekran okuyucuya iletilir).

## Constraints & out of scope
- Sensitive area: yok. Giriş yapmış kullanıcının metin alanı doğrulaması; kimlik doğrulamanın kendisine, hesaplama motoruna ya da veri ayrımına dokunmaz.
- Kimlik doğrulama davranışı değişmez: oturumsuz istek bugünkü gibi 401 alır, doğrulama oturumdan sonra çalışır.
- Kapsam dışı: görünmez biçim karakterleri (U+200B sıfır genişlikli boşluk, U+202E yön değiştirici vb.) ve görsel taklit; ad uzunluk ve benzersizlik politikası; mevcut kayıtların taranıp temizlenmesi; senaryo adı dışındaki metin alanları (asistan sorusu vb.); kullanıcı adı (spec 0017 kapattı).
- Eşlenmemiş vekil karakterin JSON'da nasıl karşılandığı (istek bağlayıcısı 400 mü verir, değiştirme karakterine mi çevirir) ölçülür (spec 0017'nin A-1 deneyimi: bağlayıcı 400 verdi); ölçüt iki sonucu da kabul eder, yeter ki 500 ve saklama olmasın.
- Bölme: önerilmedi; tek yetenek, 9 ölçüt.
- Ölçüt değişikliği A-1: AC-6'nın `nameRequired` kapsamı (plan 0019, Amendments).
- Ölçüt değişikliği A-2: başarılı kayıt yanıtı 201 (spec 200 yazmıştı; davranış değişmedi, plan 0019 Amendments).

## Acceptance criteria
- [x] AC-1 — Kırpmadan sonra içinde `"\u0000"`, `"\u0001"`, `"\u001f"`, `"\u007f"`, `"\u0085"`, ortada sekme ya da satır sonu bulunan bir senaryo adıyla kayıt (ör. `"a\u0000b"`, `"a\tb"`, `"a\nb"`) 400 verir ve ad alanında aynı kararlı hata kodunu taşır; hiçbiri 500 vermez.
- [x] AC-2 — AC-1'deki her kayıt denemesinden sonra senaryo listesi değişmemiştir (boş liste boş kalır, var olan senaryolar aynı kalır) ve günlükte ya da yakalanan istisnalarda Postgres hatası, `22021` ya da SQL yoktur.
- [x] AC-3 — JSON'da eşlenmemiş vekil karakter içeren ad (`"a\ud800b"`, `"a\udc00b"`) 500 vermez ve hiçbir şey saklamaz; yanıt R-1'in ad hatası ya da isteğin bağlayıcıda reddedildiği 400'dür (hangisi olduğu planın ilk ölçümüyle yazılır, ölçüt değişikliği kaydıyla).
- [x] AC-4 — Baştaki ya da sondaki denetim/boşluk karakteri kırpılır ve ad kaydedilir: `"  Ad  "`, `"Ad\n"`, `"\u0085Ad"` → kayıtlı ad `Ad`; kırpmadan sonra bu ad aynı adı taşıyan bir kayda karşı "alınmış" kuralına bugünkü gibi girer.
- [x] AC-5 — Türkçe/aksanlı ad (`"Şükrü’nün Ağır Senaryosu"`), noktalama, geçerli vekil çifti içeren ad (`"Plan 🙂"`) ve tam 100 karakterlik ad 201 ile kaydedilir ve açıldığında aynen döner; 101 karakter `nameTooLong`, boş ve yalnız boşluk `nameRequired`, alınmış ad `nameTaken` kodlarını bugünkü gibi alır.
- [x] AC-6 — 101 karakterlik ve içinde NUL olan ad tek bir ad hata kodu alır (`nameTooLong`); kırpmadan sonra boş kalan ad (yalnız boşluk, sekme, satır sonu ya da U+0085) `nameRequired` alır, yalnız `\u0001` gibi boşluk olmayan bir denetim karakterinden oluşan ad ise yeni hata kodunu alır (A-1); içinde denetim karakteri olan geçerli uzunlukta ad yeni hata kodunu alır. Ad hatası ile bozuk girdi alanı aynı istekte birlikte raporlanır.
- [x] AC-7 — Yeni hata kodunun Türkçe metni R-3'e uygundur ve kayıt formunda ad alanının altında gösterilir (arayüz ya da API'nin ürettiği ileti testle sabitlenir); mevcut ad hatalarının metinleri değişmez.
- [x] AC-8 — Daha önce saklanmış, içinde NUL dışı bir denetim karakteri bulunan bir ad (testte veritabanına doğrudan yazılır) listelenir ve açılır; oturumsuz kayıt isteği yeni kuraldan bağımsız olarak 401 alır.
- [x] AC-9 — `docs/security.md` (ya da planın seçtiği doküman) senaryo adında denetim karakterlerinin reddedildiğini anlatır; `specs/backlog.md`'deki B-22 kapanır.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 3 (original, A-1, A-2) |
| Fix rounds | 2 |
| Review findings: real / noise / deferred | 8 / 1 / 1 (B-24 recorded) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique
Düşmanca okuyucunun soruları ve kararlar (onayda kabul edilmiştir):
- **G-1 500 ölçülmedi.** B-22 "büyük olasılıkla" diyor. Planın ilk adımı (kırmızı önce) NUL için 500'ü, diğer denetim karakterleri için sessiz saklamayı ölçer; ölçüm spec'in iddiasını doğrulamazsa (ör. NUL zaten 400 alıyorsa) ölçüt değişikliği kaydı yazılır. Davranış kuralı (R-1) ölçümden bağımsız doğrudur: denetim karakteri reddedilir.
- **G-2 Reddet mi, temizle mi.** Öneri reddetmek: sessizce karakter silmek kullanıcının yazdığı adı değiştirir, benzersizlik ve listede görünen ad şaşırtır; kırpma zaten baş/sondakini siler. Temizleme istenirse R-1 ve AC-1 değişir (ölçüt değişikliği).
- **G-3 Sekme ve satır sonu.** Ad tek satırlık bir etikettir; ortadaki sekme ve satır sonu da reddedilir (`char.IsControl`). Baştaki/sondaki olanlar kırpılır (AC-4). Alternatif: ortadakini boşluğa çevirmek; önerilmez (G-2).
- **G-4 Hata kodu adı.** Spec kodun metnini sabitlemez; ad alanı ve kararlılık (testin dayandığı bir sabit) yeter, adı planın kararıdır (`InputErrorCodes`'daki mevcut `name*` adlarıyla uyumlu).
- **G-5 Sıra.** Boş → çok uzun → geçersiz karakter sırası, tek ad hatası kuralı (R-5, AC-6). Uzunluk karakter (UTF-16 birimi) sayısıdır ve bugünkü ölçüyle aynı kalır; vekil çifti emoji 2 birim sayılır (bugünkü davranış, değişmez).
- **G-6 Görünmez biçim karakterleri.** U+200B, U+202E gibi karakterler veritabanını bozmaz ama listede ad taklidine açar. Kapsam dışı bırakıldı (R-1 yalnızca bozuk/saklanamayan ve denetim karakterlerini kapsar); ayrı bir backlog maddesi olarak ship'te yazılması önerilir (numara B-24).
- **G-7 Mevcut veriler.** NUL zaten saklanamadığından mevcut kayıtlarda yalnız NUL dışı denetim karakterleri olabilir; sentetik aşamada bilinen bir kayıt yok. Temizlik kapsam dışı, davranış AC-8 ile sabit.
- **G-8 Değer.** Bu küçük bir sertleştirmedir (kimlik doğrulamalı, sızıntı yok); B-22'yi kapatır.

Onay: genel onay: PR aşamasına kadar (Nilay Cezik, 2026-12-10).
