# Spec 0018 — İstek gövdesi sınırı: gerçek Kestrel üzerinde sınanır

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0018-plan.md`
- Self-critique: done

## Intent
Spec 0012 ile API'ye tek bir istek gövdesi sınırı kondu, ama testler uygulamayı süreç içi test sunucusunda çalıştırıyor ve o
sunucu Kestrel'in kendi sınırlarını uygulamıyor. Bu yüzden iki şey yalnızca elle `curl` ile doğrulandı: Kestrel'in ikinci savunma
hattı olan tavan (sınırın 8 katı + 1024 bayt) ve parçalı (chunked) gövdede çerçeve baytlarının sayılması (her veri baytı için altı
bayta kadar çerçeve). Sayaç akışının etrafındaki `catch` dalı da sınanan hiçbir yolda çalışmıyor. Güvenlik denetimi olan bir
sınırın bu iki yönü bir sonraki değişiklikte sessizce bozulabilir. Başarı: uygulamanın gerçek bir Kestrel dinleyicisinde
(loopback, otomatik port) çalışıp elle yaptığımız denemeleri otomatik tekrarlayan testler; tavan satırı, `catch` dalı ya da
sayaç bozulduğunda adı belli bir testin kırmızıya düşmesi. Bu spec'te yapılmayanlar: sınırın değeri ya da davranışı, üretim
kodu, hız sınırı, arayüz.

## Requirements
- Testler uygulamayı gerçek bir Kestrel dinleyicisinde çalıştırır (loopback, işletim sisteminin verdiği boş port); süreç içi test
  sunucusu bu testlerde kullanılmaz. Veritabanı diğer entegrasyon testleriyle aynı gerçek PostgreSQL kapsayıcısıdır.
- Elle doğrulanan her sonuç otomatik bir testtir: bildirilmiş ve parçalı gövdede sınır değeri ve bir bayt fazlası, 1 baytlık
  parçalarla çerçeve payı, 5 MB'lık parçalı gövde.
- Kestrel'in tavanının gerçekten devrede olduğu gösterilir: uygulamanın kendi sayacının görmediği bir okuma yolunda (gövdeyi
  sayaç akışı araya girmeden önceki özgün akıştan okuyan bir test uç noktası) aşırı büyük gövde Kestrel'in kendi 413'üyle durdurulur; tavan
  satırı kaldırılınca bu test kırmızı olur.
- Sayaç akışının etrafındaki `catch` dalı gerçek ardışık düzende sınanır: ham `Request.Body` okuyan bir test uç noktasında
  sınırı aşan gövde 500 değil 413 verir; `catch` kaldırılınca bu test kırmızı olur.
- Üretim davranışı değişmez. Testler gerekli uç noktaları ve düzeneği yalnızca test projesinde kurar.

## User experience
none — no user interface.

## Constraints & out of scope
- Kapsam yalnızca `tests/Twin.Web.IntegrationTests` ve belgeler. `src/` değişmez (bir test dikişi kaçınılmazsa plan bunu açıkça
  yazar ve davranışın aynı kaldığını kanıtlar; kaçınılmaz görünürse plan durup bildirir).
- Sınırın değeri (16 KiB), ayar adı, ret biçimi ve yetki sırası spec 0012'deki gibidir; burada değiştirilmez.
- Kapsam dışı: sayacı atlayan gerçek bir okuma yolu eklemek (ölçüm: `Request.BodyReader` sayaçtan geçiyor, bkz. A-1), hız sınırı, zaman aşımları, TLS, ters vekil, arayüz.
- Sensitive area: yok (`docs/domain.md` listesindeki alanlara dokunmaz); güvenlik denetimini sınar ve `docs/security.md`'ye
  bir cümle ekler.
- Backlog: B-20'yi kapatır.

## Acceptance criteria
- [x] AC-1 — Testler uygulamayı gerçek Kestrel dinleyicisinde çalıştırır: yalnızca `127.0.0.1` üzerinde, otomatik atanan portla;
  istekler gerçek bir TCP bağlantısıyla gider; test bitince dinleyici kapanır (port serbest kalır, açık süreç yok). Süreç içi
  test sunucusu bu testlerde kullanılmaz.
- [x] AC-2 — Bildirilmiş uzunluk (`Content-Length`): 16 385 bayt `requestTooLarge` koduyla 413 alır (Türkçe başlık, gövde ve yol
  yok); tam 16 384 bayt boyut kuralını geçer (413 değil, sıradaki kuralın yanıtını alır: oturumsuz giriş ucunda CSRF 400).
- [x] AC-3 — Parçalı gövde (uzunluk bildirilmeden): 16 385 bayt 413 alır, 16 384 bayt boyut kuralını geçer; aynı çiftler gövde 1
  baytlık parçalarla gönderildiğinde de (çerçeve payı veri baytının ~6 katı) aynı sonucu verir: 16 384 geçer, 16 385 413 alır.
- [x] AC-4 — Geçerli bir JSON önekiyle başlayan 5 MB'lık parçalı gövde 413 alır ve sunucu sınırdan fazlasını okumaz
  (okunan bayt, sınır + en fazla bir okuma dilimi). İstemci bağlantı sıfırlanması yaşayabilir; test yalnızca alınan yanıtın
  durumuna bakar ve bağlantı hatasını yanlış kırmızıya çevirmez.
- [x] AC-5 — Kestrel tavanı: sayaç akışının altındaki özgün gövde akışını okuyan bir test uç noktasında 5 MB'lık gövde, uygulamanın
  sayacı devrede olmadığı hâlde Kestrel'in kendi sınırıyla durur (okunan bayt, sınırın 8 katı + 1024 bayt tavanını geçmez ve yanıt
  413'tür). Tavan satırı kaldırılınca ya da tavan sınırın kendisine indirilince (1 baytlık parçalı 16 384 baytlık meşru gövde
  Kestrel'in 413'ünü alırdı) ilgili testler kırmızı olur.
- [x] AC-6 — `catch` dalı: ham `Request.Body` okuyan bir test uç noktasında sınırı aşan gövde (bildirilmiş ve parçalı) 500 değil
  `requestTooLarge` koduyla 413 verir; sınırın altındaki gövde 200 verir. `catch` ya da `when` süzgeci kaldırılınca bu test
  kırmızı olur.
- [x] AC-7 — Kararlılık ve süre: testlerde duvar saati eşiği yoktur (yalnızca geniş zaman aşımları); port sabit değildir (çakışma
  olmaz); testler sıradan bağımsızdır; her biri `Integration` etiketini taşır ve diğer entegrasyon testleriyle aynı PostgreSQL
  kapsayıcısını kullanır; yeni testlerin toplam süresi tam `scripts/check` süresine en fazla 30 saniye ekler (plan ölçüp
  kanıta yazar).
- [x] AC-8 — Üretim kodu ve mevcut testler değişmez: `git diff main -- src` boştur (ya da plan'ın bildirdiği, davranışı aynı
  bir dikiş), mevcut tüm testler değiştirilmeden yeşildir; `docs/security.md` Kestrel tavanının ve sayacın ayrı katmanlar
  olduğunu, sayacı atlayan bir okuma yolunun yalnızca tavanla korunduğunu (`Request.BodyReader` sayaçtan geçer) yazar; `specs/backlog.md` B-20'yi çıkarır.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 after approval (A-1: Request.BodyReader is counted by the limit, so the counter-bypassing read in AC-5 is the original stream saved before the middleware; test endpoints need a session cookie and GET) |
| Fix rounds | 0 |
| Review findings: real / noise / deferred | 1 / 7 / 1 (B-23) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique
- **G-1 Gerçek dinleyici nasıl kurulur:** `Microsoft.AspNetCore.Mvc.Testing` 10.0.15 derlemesi `UseKestrel` içeriyor (.NET 10'da
  `WebApplicationFactory` gerçek Kestrel'i başlatabiliyor); imzası ve davranışı (port 0, adres okuma, `Program` kökü, ortam)
  plan'da doğrulanır. Olmazsa yedek: uygulamayı kendi kodumuzla `WebApplication` olarak başlatmak (yine yalnızca test projesinde).
  Ayrı süreçte `dotnet run` seçilmedi: kırılgan, yavaş ve günlük/sayaç gözlemi zor.
- **G-2 Loopback ve güvenlik duvarı:** `localhost` yerine `127.0.0.1` verilir (IPv6'ya da bağlanıp Windows güvenlik duvarı
  istemi çıkarmasın); yalnızca loopback dinlenir. CI parity: CI da aynı Docker kapsayıcısını kullanıyor, ek bağımlılık yok.
- **G-3 Parça çerçevesini elle yazmak:** `HttpClient` 1 baytlık parçaları ve parça uzantılarını denetleyemez. Ham `TcpClient`
  ile elle yazılmış küçük bir HTTP/1.1 istek yazıcısı gerekir; CRLF hataları ya da yanlış `Transfer-Encoding` testi yanlış
  yeşile çevirebilir, bu yüzden yazıcının kendisi bilinen iyi bir isteği (küçük gövde, 200/başka kural yanıtı) sınayan bir
  testle doğrulanır.
- **G-4 Erken 413 ve istemci yazımı:** sunucu 5 MB gövdeyi yazarken 413 verip bağlantıyı kapatabilir; istemci yazma
  sırasında `IOException`/bağlantı sıfırlanması alabilir. Testler yanıtı yazımla paralel okur ve yanıt alındıysa yazma hatasını
  yutar; yanıt alınamadıysa kırmızıdır. Bu ayrım AC-4'te yazılı.
- **G-5 Test uç noktaları üretim koduna dokunmadan:** ham `Request.Body` ve `Request.BodyReader` okuyan uç noktalar yalnızca
  test projesinde `ConfigureTestServices` + `IStartupFilter` ile eklenir. Sorun: sınır ara katmanı `app.Use` ile ardışık
  düzenin başına konduğu ve uç noktalar `UseRouting` sonrasında eşlendiği için test uç noktasının sınırdan sonra, kimlik
  denetiminden önce çalışması plan'da gösterilmelidir (oturum çerezi taşıyan GET istekleri, bkz. A-1). Üretim dikişi gerekirse plan durup
  sorar.
- **G-6 (A-1 ile düzeltildi) `Request.BodyReader` sayaçtan geçiyor.** İlk varsayım, sayacın yalnızca `Request.Body` akışını
  sardığı ve `BodyReader` ile okuyan bir uç noktanın yalnızca Kestrel tavanıyla (sınırın 8 katı + 1024 = ~132 KB) korunduğuydu.
  BUILD'in ölçümü gösterdi ki ara katman `Request.Body`'yi değiştirdiği için `BodyReader` da o akışı okuyor ve sayaçtan geçiyor.
  Sayacı atlayan tek yol, sayaç akışından önce alınmış özgün akışı okumaktır (testte yapay olarak kurulur).
- **G-7 Mutasyon kanıtı:** AC-5/AC-6'nın "kaldırılınca kırmızı" cümleleri BUILD'de gerçek bozma denemeleriyle gösterilir (tavan
  satırı, tavanı sınıra eşitlemek, `catch`, `when` süzgeci, sayaç); tavan ancak sayaçsız bir okuma yolunda sınanabildiği için
  AC-5'in diğer yarısı (1 baytlık parçalı meşru gövde) tavan çok düşükse kırmızı olur.
- **G-8 Süre ve kararlılık:** tek bir Kestrel ana bilgisayarı bir test sınıfı boyunca paylaşılır (`IClassFixture`), her test
  yeni veritabanı kullanır; 5 MB loopback'te önemsiz. Bütçe +30 s ölçülür (AC-7). Ortam Development kalır (ret yanıtları aynı;
  üretim ortamında HTTPS yönlendirmesi vardır ve bu spec'in konusu değil).
- **G-9 Yanlış güven riski:** gerçek Kestrel'de geçerli olmayan JSON gövde çerçeve çözücüsünde 400 verir (spec 0012 kanıtı);
  tüm aşırı büyük örnekler geçerli bir JSON önekiyle başlar.

Evidence notes: CHECK GREEN (full, 8 steps, 204 s) at @57e629b (Web integration 139 = 124 + 15 new; the time was inflated by other worktrees' Docker tests); the commits since are plan docs and a merge of main. `git diff main -- src` is empty: the tests run on a real Kestrel listener (loopback, OS-assigned port, shared host torn down after the class), the test-only endpoints live in the test project, the class takes about 2 s. VERIFY broke the limit on purpose in a copy outside the repo (the ceiling line removed, lowered, set to null or raised a thousand-fold, the limit shifted by one byte in both directions and in each check, the counter never reporting an excess, the Request.Body wrap removed, BodyReader bypassing the counter, the catch and its filter, path scope) and every behaviour mutation turned a named test red; the whole class ran 5 times in a row and under parallel load without a flake; raw TCP exploration (duplicate Content-Length, Expect: 100-continue, a 30 MB chunked body, 1-byte chunks, chunk extensions, lying chunk sizes) found no bypass. The measurement during BUILD showed that Request.BodyReader is counted, so the premise of the backlog item about it was wrong and none was written. The exact ceiling value is pinned only roughly (between about 6 times the limit and 8 times plus about 100 KB). A chunk size above 0x7FFFFFFF makes Kestrel throw an IOException that a raw Request.Body reader turns into a 500 (JSON-binding endpoints give 400): B-23.
