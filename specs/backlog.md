# Backlog — deferred findings

Findings a human triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Gönderilebilecek veri kararlaştırıldı (ADR 0003: yalnızca `Synthetic`, port arkasında); kalan: sağlayıcı ürünü, fiyat ve veri konumu POLSAN'dan öğrenilecek, `Real` veri gönderimi ayrı ADR; asistan portu, sahte istemci (spec 0009) ve arayüz (spec 0010) var, kalan: gerçek sağlayıcı — Source: bootstrap 2026-11-26, ADR 0003 2026-12-08, spec 0009 2026-12-09 — Severity: decision
  — Recommendation: AI asistan spec'inden önce sağlayıcıyı ve gönderilebilecek veriyi (hassas alan 5) ADR ile karara bağla — Deferred by: nilay.cezik, 2026-11-26, öncelik sırasında AI en sonda
- **B-2** — Kimlik, yetki ve denetim izi kararı verildi (ADR 0002: üretimde kurumsal OIDC, yerel giriş yalnızca dev/test); kalan: uygulama spec'i (OIDC, grup-rol eşleme, denetim izi) ve KVKK/veri kaynağı için ayrı ADR; ikisi de POLSAN BT ve KVKK girdisi bekliyor — Source: bootstrap 2026-11-26, ADR 0002 2026-12-08 — Severity: decision
  — Recommendation: Gerçek veri entegrasyonu spec'inden önce ADR ve güvenlik spec'i yaz (hassas alan 6) — Deferred by: nilay.cezik, 2026-11-26, şimdilik yalnızca sentetik veri
- **B-18** — Asistan sayı denetiminin bilinen sınırları: sözcükle yazılmış sayılar ("yüz milyon") ve niteliksel iddialar denetlenmez; sayının işareti ters çevrilirse geçer; iki sayı arasındaki tek `:` ya da `-` etiket ayırıcısı işlem sayılıp reddedilir (`Yıl 3: 820.000.000 TRY`); işlem işareti listesi sonlu (kesir eğik çizgisi, em dash, tam genişlikli `/ + *`, görünmez çarpma) ve görünmez ayraçlar (sekme, satır sonu, birleştirici işaretler) rakamları boşluk gibi ayırır; `Yıl 3 200 üye` 3200 diye birleşip reddedilir; log testi yalnızca ILogger çıktısını görür (`Console` yazımı yakalanmaz); gerçek sağlayıcının yanıt biçimleri bilinmiyor — Source: spec 0009, review round 1 M-3 L-1, round 3 Low-1, round 4 Low-1 Low-2 Low-3, VERIFY Gap-1 (src/Twin.Application/AssistantNumbers.cs) — Severity: Low
  — Recommendation: gerçek sağlayıcı spec'inde gerçek yanıtlara bakıp beyaz liste yaklaşımını (izinli biçimler) değerlendir; sözcükle yazılmış sayı ve işaret için ya yapılandırılmış yanıt (yalnızca referanslı rakamlar) ya da ayrı denetim — Deferred by: Nilay Cezik, 2026-12-09, sahte istemci bu biçimleri üretmiyor, gerçek sağlayıcı ayrı spec
- **B-19** — Kayan nokta taramasının (spec 0011) bilinen sınırları: tür denetimi yalnızca çıplak `float`/`double`'a bakıyor, dizi, genel tür argümanı ve demetin içine girmiyor (`var l = items.Select(decimal.ToDouble).ToArray(); Consume(l);` yeşil, elemanlar skaler okunursa yakalanıyor); derleme tanılamaları denetlenmiyor, yalnızca hata türleri; yöntem grubunun doğal türü (`var f = decimal.ToDouble;`) kullanılınca yakalanıyor; ek testler: lambda içinde `float`, üçlü işleçli `var`, `nameof(Bogus)` — Source: spec 0011, review round 1 L-1 L-2 L-3 I1 (tests/Twin.Architecture.Tests/FloatingPointScan.cs) — Severity: Low
  — Recommendation: türü özyinelemeli aç (dizi öğesi, tür argümanları, demet öğeleri) ve `compilation.GetDiagnostics()` hatalarını bilinen `nameof` durumu dışında kırmızı say — Deferred by: Nilay Cezik, 2026-12-09, spec yalnızca "ifadenin türü float/double" diyor, pratik risk düşük
- **B-20** — İstek gövdesi sınırının (spec 0012) test edilemeyen iki yönü: sayaç akışının etrafındaki `catch` dalı sınanan hiçbir yolda çalışmıyor (413'ü sınır sonrası kontrol veriyor; ham `Request.Body` okuyan gelecekteki bir uç nokta sınanmıyor) ve Kestrel tavanı (sınırın 8 katı + 1024 bayt) test sunucusunda görünmüyor, yalnızca elle `curl` ile doğrulandı — Source: spec 0012, review round 1 L-2, VERIFY round 1 6a 6c 12 (src/Twin.Web/Api/RequestBodyLimit.cs) — Severity: Low
  — Recommendation: gerçek Kestrel'de çalışan bir test (parçalı çerçeve baytları dahil) ekle; ham gövde okuyan bir uç nokta eklendiğinde o yolu da sına — Deferred by: Nilay Cezik, 2026-12-09, bugün böyle bir uç nokta yok ve elle doğrulama kanıtta kayıtlı
- **B-21** — Kullanıcı adında NUL ya da başka bir denetim karakteri girişte 500 veriyor: Postgres `22021` hatası ve geliştirme ortamında iç ayrıntı (`exception` nesnesi); arama sorgusu 0014'ün kodundan önce çalışıyor, yanıt hesabın var olup olmamasına bağlı değil; üretim ortamında ayrıntının gizlendiği sınanmadı — Source: spec 0014, VERIFY round 1 (src/Twin.Web/Api/ApiEndpoints.cs) — Severity: Low
  — Recommendation: kullanıcı adında denetim karakterlerini girişten önce aynı genel 401 ile reddet ve üretim yapılandırmasında 500 gövdesinin ayrıntı taşımadığını bir testle doğrula — Deferred by: Nilay Cezik, 2026-12-10, eski davranış, kullanıcı varlığını sızdırmıyor, yerel giriş üretimde kapanacak (ADR 0002)
