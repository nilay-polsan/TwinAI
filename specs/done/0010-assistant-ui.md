# Spec 0010 — Asistan arayüzü

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0010-plan.md`
- Self-critique: done

## Intent
Spec 0009 ile asistan sunucuda hazır: kayıtlı bir senaryo hakkında tek bir soruya, senaryonun kendi sayılarına dayanan
bir yanıt veriyor. Yönetici bunu bugün kullanamıyor, çünkü ekranda soru soracağı bir yer yok. Başarı: yönetici kayıtlı bir
senaryoyu açınca altında soru yazıp yanıtı görebilir; yanıtın örnek (sahte sağlayıcıdan gelen) ve sentetik veri olduğu her
seferinde açıkça yazar; sunucu bir şey reddederse ya da yanıt veremezse kullanıcı ne olduğunu Türkçe öğrenir. Bilinçli
olarak yapılmayanlar: sunucu davranışında değişiklik, gerçek LLM sağlayıcısı, soru geçmişi, sohbet (çok turlu konuşma),
birden çok senaryo hakkında soru, gerçek veri.

## Requirements
- R-1 — Kayıtlı bir senaryo açıldığında sonuç tablosunun altında "Asistana sor" bölümü görünür: soru kutusu, karakter
  sayacı ve "Sor" düğmesi. Henüz kaydedilmemiş bir hesaplama için ya da hiç sonuç yokken bölüm görünmez; asistan yalnızca
  kayıtlı bir senaryo hakkında sorulur.
- R-2 — "Sor" ile soru, açılmış senaryo hakkında sunucuya gider; sunucunun yanıtı şu biçimde gösterilir: sorulan soru,
  yanıt metni, yanıtın dayandığı referanslar (yıl, rakam adı, değer), verinin kaynağı ve sağlayıcının türü. Sağlayıcı
  sahte (`fake`) ise yanıtın üstünde "Örnek yanıt (sahte sağlayıcı)" etiketi, kaynak `Synthetic` ise "Sentetik (ÖRNEK VERİ)"
  etiketi görünür (BR-7); başka bir sağlayıcıda sağlayıcının adı "Sağlayıcı: <ad>" olarak yazılır, kaynak her durumda
  gösterilir (`Real` için "Gerçek"). Arayüz hiçbir sayı üretmez, hesaplamaz ve yanıt metnini değiştirmez; referans değerleri sonuç
  tablosundaki para biçimiyle yazılır.
- R-3 — Sunucu "yanıtlayacak veri yok" derse (referanssız, sabit metin) bu metin olduğu gibi gösterilir, referans listesi
  boştur ve hata gibi gösterilmez.
- R-4 — Karakter sayacı sunucunun saydığı gibi, baştaki ve sondaki boşluklar atılmış soruyu sayar ("n / 500"). 500'ü
  aşınca sayaç uyarı biçimine geçer ve kısaltma uyarısı yazar; gönderme yine de engellenmez, soru uzunluğunu ve boşluğu
  yargılamak sunucunun işidir ve sunucunun mesajı soru kutusunun altında gösterilir (boş soru: "Soru boş bırakılamaz.";
  501 karakter: "Soru en çok 500 karakter olabilir.").
- R-5 — Sunucu isteği başka nedenle geri çevirirse ya da hiç yanıt vermezse kullanıcı sabit Türkçe bir mesaj görür ve
  sorusu kutuda kalır: senaryo bulunamadı (404) "Senaryo bulunamadı."; gerçek veri (409) "Asistan gerçek veri için henüz
  kullanılamaz."; asistan yanıt veremiyor (503) "Asistan şu an yanıt veremiyor; daha sonra tekrar deneyin."; sunucuya
  ulaşılamadı mevcut ağ mesajını; başka bir hata mevcut "Beklenmeyen bir hata oluştu" mesajını verir. Sunucunun iç ayrıntısı
  hiçbir durumda gösterilmez. Oturum bitmişse (401) kullanıcı mevcut davranışla giriş ekranına döner.
- R-6 — Bir soru gönderilirken "Soruluyor…" durumu görünür ve düğme devre dışıdır; aynı anda en çok bir istek gider.
  Yeni bir soru gönderildiği anda önceki yanıt ve önceki hata ekrandan kalkar.
- R-7 — Soru ve yanıt yalnızca açık ekranda yaşar: adres satırına, tarayıcı depolamasına (localStorage, sessionStorage)
  yazılmaz ve sayfadan ayrılıp dönünce boştur. Başka bir senaryo açıldığında ya da sonuç, girdiler düzenlenerek gizlendiğinde
  soru, yanıt ve hata temizlenir (yanıt başka bir senaryoya ait görünmez).
- R-8 — Yanıt metni düz metin olarak gösterilir: içindeki `<`, `>` ya da etiket gibi görünen metin biçim olarak
  yorumlanmaz, aynen yazılır; satır sonları korunur.

## User experience
- **Akış:** Finansal Simülasyon sayfasında kayıtlı senaryolar listesinden bir senaryo "Aç" ile açılır → sonuç tablosunun
  altında "Asistana sor" bölümü belirir → kullanıcı soruyu yazar → "Sor" → yanıt kartı görünür; yeni soru eskisinin yerini
  alır.
- **Durumlar:** (1) bölüm yok (kayıtlı senaryo açık değil); (2) boş: soru kutusu, sayaç "0 / 500", yanıt yok; (3) soruluyor:
  "Soruluyor…", düğme devre dışı; (4) yanıt var: soru, metin, referanslar, etiketler; (5) yanıtlayacak veri yok: sabit metin,
  referans yok; (6) doğrulama hatası: kutunun altında sunucu mesajı, soru korunur; (7) hata: 404/409/503/ağ/beklenmeyen için
  sabit mesaj, soru korunur; (8) oturum bitti: giriş ekranı.
- **Tasarım referansı:** yok — yukarıdaki akış tasarımdır; mevcut sayfanın bölüm, düğme ve hata biçimleri kullanılır.
- **Erişilebilirlik:** Soru kutusunun görünür etiketi vardır ("Sorunuz"); sayaç kutuya bağlıdır; yanıt kartı ve "Soruluyor…"
  durumu `status`, hata mesajları `alert` olarak duyurulur; klavye yolu: soru kutusu → "Sor", düğme Enter ve Boşluk ile
  çalışır; odak çerçevesi diğer düğmelerdeki gibi görünür; renk tek başına anlam taşımaz (uyarıda metin de vardır).

## Constraints & out of scope
- Sensitive area: AI asistan yanıtları (docs/domain.md 3), Sentetik/gerçek veri ayrımı (2). Arayüz yanıtı sunucudan geldiği
  gibi gösterir, sayı üretmez ve etiketleri atlamaz.
- Yalnızca `web/` katmanı değişir; sunucu, API sözleşmesi ve veritabanı değişmez. Arayüz mevcut ucu (kayıtlı senaryo için tek
  soru) olduğu gibi kullanır.
- Kapsam dışı: soru geçmişi, çok turlu sohbet, yanıtı kopyala/paylaş/dışa aktar, yeni kaydedilmiş senaryo için doğrudan soru
  (önce "Aç" ile açılır), birden çok senaryo ya da karşılaştırma hakkında soru, yeniden deneme düğmesi, soru örnekleri,
  gerçek sağlayıcının yanıt biçimleri (B-18), gerçek veri.
- Split: önerilmedi; tek yetenek (asistana soru sormak), 9 ölçüt.

## Acceptance criteria
- [x] AC-1 — Kayıtlı bir senaryo açılınca "Asistana sor" bölümü (soru kutusu, "0 / 500" sayacı, "Sor") görünür; ilk açılışta,
  hiç sonuç yokken, yalnızca hesaplanıp kaydedilmemiş bir sonuçla ve girdiler değiştirilip sonuç gizlenince görünmez.
- [x] AC-2 — Geçerli bir soruda istek açılan senaryonun kimliğiyle gider ve gövdesinde yalnızca kırpılmış soru vardır (CSRF
  jetonu diğer çağrılardaki gibi eklenir); yanıtta sorulan soru, yanıt metni (değiştirilmeden), her referans için yıl, rakam
  adı (baz / aidat artışlı / fark) ve para biçiminde değer, "Sentetik (ÖRNEK VERİ)" ve sağlayıcı `fake` için "Örnek yanıt
  (sahte sağlayıcı)" etiketi gösterilir; sağlayıcı `fake` değilse "Sağlayıcı: <ad>" yazılır ve "Örnek yanıt" etiketi görünmez.
- [x] AC-3 — Sunucu `hasData: false` ve boş referansla yanıt verirse sunucunun sabit metni olduğu gibi gösterilir, referans
  listesi yoktur, etiketler yine görünür ve `alert` rolünde bir hata gösterilmez.
- [x] AC-4 — Sayaç kırpılmış soruyu sayar: 500 karakter "500 / 500" (normal), 501 karakter "501 / 500" ve uyarı metni;
  baştaki/sondaki boşluklar sayılmaz (500 karakter + sondaki boşluk "500 / 500"); 501 karakterlik soru yine gönderilir ve
  sunucunun "Soru en çok 500 karakter olabilir." mesajı kutunun altında görünür, soru kutuda kalır.
- [x] AC-5 — Boş ya da yalnızca boşluktan oluşan soru gönderilir ve sunucunun "Soru boş bırakılamaz." mesajı kutunun
  altında görünür; yanıt kartı oluşmaz.
- [x] AC-6 — 404, 409 ve 503 yanıtlarında sırasıyla "Senaryo bulunamadı.", "Asistan gerçek veri için henüz kullanılamaz." ve
  "Asistan şu an yanıt veremiyor; daha sonra tekrar deneyin." mesajları `alert` olarak görünür; ağ hatasında mevcut ağ mesajı,
  500'de mevcut beklenmeyen hata mesajı görünür; her durumda soru kutuda kalır, yanıt kartı yoktur ve sunucunun gövdesindeki
  ayrıntı ekranda görünmez. Oturum bitmişken (401) giriş ekranı açılır.
- [x] AC-7 — Yanıt beklenirken "Soruluyor…" görünür ve "Sor" devre dışıdır; art arda iki tıklama tek istek gönderir. Yeni soru
  gönderilince önceki yanıt ve önceki hata kalkar; yanıt gelince yeni yanıt yazılır.
- [x] AC-8 — Soru ve yanıt adres satırına, localStorage'a ve sessionStorage'a yazılmaz; sayfadan ayrılıp dönünce bölüm boştur;
  başka bir senaryo açılınca ya da sonuç gizlenince soru, yanıt ve hata temizlenir.
- [x] AC-9 — Yanıt metni `<b>12</b> & <script>` gibi bir metin içerse bile düz metin olarak aynen görünür (etiket
  yorumlanmaz); metindeki satır sonları korunur.
- [x] AC-10 — Erişilebilirlik: kutunun "Sorunuz" etiketi vardır ve sayaç `aria-describedby` ile kutuya bağlıdır; yanıt kartı
  ve "Soruluyor…" `status`, hatalar `alert` rolündedir; "Sor" klavyeyle (Tab, Enter, Boşluk) çalışır.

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
| Fix rounds | 2 (fix-1 one line of code and two tests, fix-2 test-only) |
| Review findings: real / noise / deferred | 5 / 6 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 |

## Self-critique (hostile reader) — kapanan boşluklar
- G-1 (sayaç ve sunucu uyuşmazlığı): sunucu kırpılmış soruyu 500 ile karşılaştırır; sayaç ham metni sayarsa "501" gösterip
  sunucunun kabul ettiği soruyu uyarırdı. Karar: sayaç kırpılmış soruyu sayar (R-4, AC-4).
- G-2 (boş soru ve sınırın arayüzde engellenmesi): `maxLength` ile yazmayı kesmek ya da boşken düğmeyi kapatmak sunucu
  mesajlarını (`required`, `questionTooLong`) görünmez kılar ve diğer ekranların kalıbına aykırıdır (girdiyi yargılamak
  sunucunun işidir). Karar: gönderme engellenmez, sunucu mesajı gösterilir (R-4, AC-4, AC-5).
- G-3 (mesajın kaynağı): 409 ve 503 sunucu başlığında zaten Türkçe mesaj taşıyor ama kodu `code` uzantısında; arayüz mevcut
  istek katmanında bu alanı okumuyor. Karar: bu hatalar için arayüz kendi sabit Türkçe mesajını durum koduna göre gösterir,
  sunucu gövdesinden yalnızca 400 alan mesajı okunur; sunucu ayrıntısı ekrana sızmaz (R-5, AC-6).
- G-4 (kaydedilir kaydedilmez soru): yeni kaydedilen senaryonun kimliği ekranda var ama bölüm "Aç" ile açılmış senaryoya
  bağlı. Karar: bu dilimde kapsam dışı, bir tıkla açılır; sorun olursa küçük bir sonraki spec (Constraints).
- G-5 (yanıtın hangi senaryoya ait olduğu): açık senaryo değişince eski yanıt kalırsa başka senaryonun sayısı gibi okunurdu.
  Karar: senaryo değişince ya da sonuç gizlenince temizlenir (R-7, AC-8); yanıt kartı sorulan soruyu da gösterir (R-2).
- G-6 (yanıt metninde HTML): gerçek sağlayıcı düz metin yerine biçimli metin döndürebilir; arayüz hiçbir zaman HTML olarak
  yorumlamaz (R-8, AC-9). Biçimlendirme (liste, kalın) desteği kapsam dışı.
- G-7 (etiket çıkarılması): "Örnek yanıt" etiketi yalnızca sağlayıcı `fake` iken görünür; sağlayıcı başka bir ad döndürürse
  arayüz o adı olduğu gibi "Sağlayıcı: <ad>" yazar, etiketi atlamaz ve kaynağı (`Synthetic`/`Real`) her durumda gösterir. Gerçek
  sağlayıcı geldiğinde etiket metni ayrı bir spec konusudur.

Evidence notes: CHECK GREEN (full, 8 steps, 132 s) at fix-2 @afe9118 (Web 122, Application 133, Architecture 80, Simulation 33, Web integration 95); the commits since touch only the plan. A first run of that check failed in one integration test with a database connection timeout (other worktrees' containers at the same time, unrelated to the change) and was green when re-run alone. The diff is only web/, docs/security.md and specs/. VERIFY broke the panel on purpose in a copy outside the repo (30 mutations: sample and source labels, late reply, double submit, server detail in errors, storage and address writes, HTML rendering, counter, scenario gating, accessibility roles, 401) and 28 were red; the gaps (writes outside the router and Storage.prototype, markup in the echoed question, a 400 on another field) were closed in fix-2. The panel is a screen for the fake provider only; the real provider, comparison questions and real data are separate specs.
