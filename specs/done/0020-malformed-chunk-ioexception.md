# Spec 0020 — İstek gövdesi: bozuk parça çerçevesi 500 değil 400 verir

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0020-plan.md`
- Self-critique: done

## Intent
Spec 0012 ile API'ye tek bir istek gövdesi sınırı kondu, spec 0018 bunu gerçek Kestrel üzerinde sınadı. O sınama sırasında bir
açık bulundu (B-23): parça boyutu 0x7FFFFFFF'i aşan bozuk bir parçalı (chunked) gövde (`FFFFFFFFFFFFFFFF`) Kestrel'de bir
okuma hatası üretiyor; gövde sınırı ara katmanı bunu bir "sınır aşıldı" durumu saymadığı için ham gövdeyi okuyan bir uç nokta
500 veriyor (geliştirmede istisna sayfasıyla). Gövde kabul edilmiyor ve sınır aşılmıyor, yani bu bir güvenlik açığı değil,
yanlış bir hata durumu: bozuk istek bir istemci hatasıdır, sunucu hatası değil. Bugün üretimde ham gövde okuyan bir uç nokta
yok; ama biri eklendiği gün bozuk bir gövde izlenebilir bir 500'e ve gürültülü bir günlüğe yol açar. Başarı: ham gövdeyi
okuyan bir uç noktada bozuk parça çerçevesi ayrıntısız bir 400 yanıtı alır; sınırı aşan gövde bugünkü gibi 413 alır; hiçbir
yol 500 vermez. Bu spec'te yapılmayanlar: sınırın değeri, yeni uç nokta, hız sınırı, arayüz.

## Requirements
- R-1 Bozuk çerçeve: istek gövdesinin parçalı çerçevesi bozuksa (parça boyutu 0x7FFFFFFF'i aşıyor, parça boyutu onaltılık sayı
  değil, parça sonunda satır sonu yerine başka bayt var) ve uygulama gövdeyi ham okuyorsa istek 500 değil, Türkçe başlıklı ve kararlı
  kodlu bir 400 yanıtı alır. Gövde kabul edilmez, uç noktanın işi yapılmaz.
- R-2 Sınır aşımı değişmez: sınırı aşan gövde (bildirilmiş ya da parçalı) bugünkü gibi `requestTooLarge` kodlu 413 alır.
  Bozuk çerçeve 413 sayılmaz (gövde büyük olduğu için değil, bozuk olduğu için reddedilir); büyük ama geçerli çerçeve 400 sayılmaz.
- R-3 JSON bağlayan uç noktalar (ör. giriş) bozuk çerçevede bugün framework'ün verdiği 400'ü verir; bu değişmez, 500 ya da 413 olmaz.
- R-4 Ayrıntı yok: yanıtta ve günlükte istisna metni, yığın izi, gövde, yol ya da başlık değeri bulunmaz; geliştirme ortamında
  da istisna sayfası değil, ayrıntısız yanıt görünür (aynı kural 413 için de geçerlidir).
- R-5 Yanıt zaten başlamışsa ya da istemci bağlantıyı kendisi koparmışsa bugünkü davranış aynen kalır (ikinci bir yanıt
  yazılmaz, istemci kopmasının gürültüsü artmaz).
- R-6 Geçerli gövdeler (sınırın altında, sınırda, bildirilmiş ya da parçalı) bugünkü gibi çalışır; üretim kodundaki tek davranış
  değişikliği bozuk çerçevenin yanıtıdır.
- R-7 Dokümantasyon: `docs/security.md` bozuk çerçevenin 400, sınır aşımının 413 verdiğini ve ikisinin ayrıntı taşımadığını
  anlatır; B-23 kapanır.

## User experience
none — no user interface. (Yanıt başlığı Türkçedir: örn. "İstek gövdesi geçersiz."; arayüz bu kodu bugün göstermiyor.)

## Constraints & out of scope
- Kapsam: `src/Twin.Web/Api/RequestBodyLimit.cs` ve `ErrorMessages` (yanıt metni), `tests/Twin.Web.IntegrationTests` ve belgeler.
- Sınırın değeri (16 KiB), ayar adı, 413 biçimi, Kestrel tavanı ve yetki sırası spec 0012/0018'deki gibidir; değişmez.
- Kapsam dışı: yeni bir ham gövde okuyan üretim uç noktası eklemek, istemci kopmasını ayrıca yanıtlamak, hız sınırı, zaman
  aşımları, TLS, ters vekil, arayüz.
- Sensitive area: yok (`docs/domain.md` listesindeki alanlara dokunmaz); güvenlik denetiminin hata durumunu düzeltir.
- Backlog: B-23'ü kapatır. Yeni bir ertelenen bulgu çıkarsa yalnızca B-27..B-29 numaraları kullanılır.
- Split: önerilmedi (tek yetenek, 7 ölçüt).

## Acceptance criteria
- [x] AC-1 — Gerçek Kestrel'de, ham `Request.Body` okuyan bir test uç noktasına parça boyutu `FFFFFFFFFFFFFFFF` olan bozuk bir
  parçalı gövde gönderilince yanıt 500 değil 400'dür; başlık Türkçedir, kararlı kod `requestBodyInvalid`'dir; uç noktanın işi yapılmaz.
- [x] AC-2 — Aynı uç noktada diğer bozuk çerçeveler de (parça boyutu onaltılık olmayan bir değer, parça sonunda satır sonu yerine başka bayt) 400 verir; plan hangi bozuk çerçevelerin Kestrel'de okuma hatası ürettiğini ölçüp kanıta yazar,
  hata üretmeyenler (Kestrel'in kendi yanıtını verdiği) bu ölçütten çıkarılır ve planda gerekçelendirilir.
- [x] AC-3 — Sınır aşımı değişmedi: ham okuyan uç noktada 16 385 bayt (bildirilmiş ve parçalı) `requestTooLarge` kodlu 413 verir,
  16 384 bayt 200 verir; mevcut spec 0018 testleri değiştirilmeden yeşildir.
- [x] AC-4 — Giriş ucu (JSON bağlayan) bozuk çerçevede 400 verir (500 ve 413 değil); `FFFFFFFFFFFFFFFF` ve onaltılık olmayan boyut için sınanır.
- [x] AC-5 — Yanıt gövdesi ve başlıkları ile günlük satırları (`Twin.*` kategorileri) istisna metnini ("Bad chunk size", yığın izi),
  gönderilen gövdeyi ve yolu içermez; Development ortamında da istisna sayfası dönmez.
- [x] AC-6 — Geçerli parçalı ve bildirilmiş gövdeler (sınırın altında ve tam sınırda, 1 baytlık parçalar dahil) bugünkü
  sonuçlarını verir; istemcinin bağlantıyı yarıda kesmesi 500 ya da ikinci bir yanıt üretmez (sunucu sonraki isteğe yanıt verir).
- [x] AC-7 — Yeni testler `Integration` etiketli, gerçek Kestrel dinleyicisinde ve spec 0018'in düzeneğindedir; bozuk çerçeve
  işleme satırı kaldırılınca AC-1 ve AC-2 testleri kırmızı olur (mutasyon kanıtı); duvar saati eşiği yoktur; toplam süre tam
  `scripts/check` süresine en fazla 15 saniye ekler.
- [x] AC-8 — `docs/security.md` R-7'yi anlatır; `specs/backlog.md` B-23'ü çıkarır; mevcut testler değişmez; `git diff main -- src`
  yalnızca `RequestBodyLimit.cs` ve yanıt metni dosyasını gösterir.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 1 after approval (A-1: "satır sonu eksik" bozuk çerçeve değil, Kestrel 408 veriyor; R-1 ve AC-2 daraltıldı) |
| Fix rounds | 1 (fix-1: review round 1 F-1, bağlayıcı hataları gövde reddine çevriliyordu; re-review ve VERIFY temiz) |
| Review findings: real / noise / deferred | 1 / 5 / 1 (B-27) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique
Boşluklar ve kararlar (onay: Nilay Cezik, 2026-12-10, genel onay: PR aşamasına kadar):
- **G-1 400 mü, 413 mü.** Backlog önerisi "413 ya da 400" diyordu. Karar: 400. Bozuk çerçeve "gövde büyük" demek değil, "gövde
  geçersiz" demektir; 413'ü yeniden kullanmak istemciye yanlış sebep söyler ve 413 ölçütlerini (R-2) bulandırır. Yeni bir kararlı
  kod `requestBodyInvalid` (yalnızca bu yanıtta, mevcut kodlar değişmez).
- **G-2 Hangi bozuk çerçeveler.** Kestrel her bozuk çerçeveyi okuma hatası olarak vermeyebilir (bazıları bağlantıyı doğrudan
  kapatır). Ölçmeden hepsini vaat etmek yanlış olur; bu yüzden AC-2 ölçüme bağlandı ve çıkarılanlar planda gerekçelenir.
- **G-3 Hata türü ve istemci kopması.** Bozuk çerçeve ile istemci bağlantı kopması aynı okuma hatası ailesinden gelebilir; ikisini
  ayırmak çözüm ayrıntısıdır (plan ölçer). Spec yalnızca davranışı sabitler: bozuk çerçeve 400, kopma bugünkü gibi (R-5, AC-6).
  Ayırt edilemiyorsa plan durur ve bildirir (R-07), tahminle yazmaz.
- **G-4 Üretimde değer.** Bugün ham gövde okuyan üretim uç noktası yok; bu iş önleyici bir sertleştirmedir ve küçüktür (tek
  ara katman dalı). Kabul edilen kapsam: yeni uç nokta eklenmez, test uç noktaları yalnızca test projesinde.
- **G-5 Günlük.** 413 yolu gibi 400 yolu da istisna metnini günlüğe yazmaz; yalnızca ayrıntısız bir yanıt. Bir sayaç ya da uyarı
  günlüğü istenirse ayrı bir kararla eklenir (kapsam dışı).
