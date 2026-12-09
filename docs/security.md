# Security

> Bootstrap 2026-11-26 röportajıyla dolduruldu. Her plan ve review'da uyulacak temel kurallar.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Bağlantı dizeleri ve API anahtarları: geliştirmede `dotnet user-secrets`, dağıtımda ortam değişkenleri.
- Bir sır commit'lenirse **döndürülür (rotate)**; geçmişten silmek yetmez.

## Input & output
- Tüm giriş **sunucu tarafında** doğrulanır; parametre aralıkları motorun `Result<T>` doğrulamasındadır. İstemciye güvenilmez.
- Parametreli sorgu (EF Core varsayılanı); ham SQL birleştirme yasak.
- Hata yanıtları ProblemDetails; iç ayrıntı, yığın izi, bağlantı dizesi sızdırmaz.
- Loglarda finansal parametre değerleri ve kullanıcı girdileri maskelenir veya yazılmaz.
- HTTPS zorunlu; güvenlik başlıkları (CSP, HSTS, X-Content-Type-Options); CORS yalnızca bilinen kaynaklara açık.

## AuthN / AuthZ
- Anonim erişim yok: ilk sürümden itibaren gerçek giriş (ASP.NET Core Identity veya OIDC).
- Rol modeli baştan **rol bazlı** (`Executive`, `Finance`, `Admin`); ilk sürümde yalnızca bir rol aktif. Varsayılan: **reddet (default-deny)**.
- Yetki kontrolü sunucuda uygulanır; frontend gizlemesi güvenlik sayılmaz.
- Gerçek veri için kimlik kurumsal OIDC'den gelir, yerel giriş üretimde kapalıdır, yetki sunucuda rol eşlemesiyle, gerçek veri erişimi denetim iziyle izlenir: [ADR 0002](decisions/0002-identity-and-real-data-access.md). Henüz uygulanmadı; uygulama ayrı spec'tir. KVKK ve veri kaynağı kararı ayrı ADR gerektirir.
- **Hatalı giriş sınırı:** aynı kullanıcı adıyla art arda 5 hatalı parola hesabı 15 dakika kilitler; süre dolunca kilit kendiliğinden kalkar, elle açma yoktur. Kilitliyken doğru parola da reddedilir; yanıt, hatalı parola ve var olmayan kullanıcıyla aynıdır (aynı durum kodu ve metin). Başarılı giriş sayacı sıfırlar. **Eşit iş (spec 0014, B-14):** hatalı bir giriş, kullanıcı adı var olmasa da, parola yanlış da olsa, hesap kilitli de olsa aynı işi yapar: yanıt verilene kadar aynı sayıda veritabanı komutu (var olmayan ad ve kilitli hesap için, yanlış parolanın sayaç yazmasının eşi olan, etkisiz bir güncelleme) ve tam bir parola doğrulaması; bu yüzden yanıt süresi gerçek bir kullanıcı adını uydurulmuştan ayırt ettirmez. Ölçü yapılan işin sayısıdır, ölçülen milisaniye değil: "sabit süre" vaadi yoktur (bir satırı gerçekten yazmakla hiçbir satırı etkilemeyen güncelleme arasındaki mikrosaniyelik fark ve aynı hesabın eşzamanlı denemelerinin kilit kapısında sıra beklemesi kalır; ikincisini yalnızca saldırganın kendi yükü gözlemler). Sayaç yazılamazsa yanıt yine aynı 401'dir; olay günlüğe hesap kimliğiyle (varsa) yazılır, hata ayrıntısı, parola ve girilen kullanıcı adı yazılmaz. Kilitleme açılmamış eski bir hesapta ilk denemede bir ek yazma olur (tohumlanan yönetici hesabı için bu açılışta yapılır). Bu koruma yalnızca yerel girişi sıkılaştırır; yerel giriş üretimde ADR 0002 ile kapanır. Kilit olayı günlüğe hesap kimliğiyle yazılır; parola ve girilen kullanıcı adı yazılmaz. Sınır kullanıcı adı başınadır; IP başına sınır yoktur. Bu yüzden kullanıcı adını bilen biri, her 15 dakikada 5 yanlış parola göndererek tek yönetici hesabını sürekli kilitli tutabilir (erişilebilirlik riski; gerçek veri öncesi IP sınırı ve elle açma kararı gerekir). Parola doğrulama ve sayaç, hesap başına tek tek çalışır (paralel denemeler sınırı aşamaz); bu sıralama uygulama örneği içindedir, birden fazla örnekle çalışırken sayaç veritabanında atomik güncellenmelidir.
- **Çerezler:** oturum (`twin.session`) ve CSRF (`twin.csrf`) çerezleri `HttpOnly`, `SameSite=Strict`; geliştirme dışında her zaman `Secure` (TLS'i sonlandıran proxy arkasında da). Dağıtım notu: ForwardedHeaders yapılandırılmadı (dağıtım kararı); `Secure` çerez her koşulda verildiği için proxy arkasında da çalışır.
- **Sunucu tarafı oturum iptali:** çerez kullanıcının güvenlik damgasını (security stamp) taşır ve her istekte kayıtlı damgayla karşılaştırılır. Çıkış ve parola değişimi damgayı yeniler: kopyalanmış eski çerez hemen 401 olur. Damga kullanıcı başınadır, yani bir cihazdan çıkış aynı kullanıcının diğer cihazlardaki oturumlarını da düşürür (tek oturumu iptal etmek oturum tablosu ister, kapsam dışı). Damgasız eski çerezler reddedilir.

## Veri ve gizlilik
- Sentetik aşamada kişisel veri yok, yalnızca toplu veri. Gerçek veri geldiğinde KVKK uyumu ayrı spec ve ADR ister.
- Gerçek POLSAN verisi repoya, test fixture'larına ve loglara **asla** girmez.

## AI asistan
- LLM'e yalnızca simülasyon çıktıları ve senaryo parametreleri gider; kişisel veri hiçbir zaman.
- Kullanıcı metni asla talimat olarak yorumlanmaz (prompt injection varsayımı); asistanın araç erişimi **salt okunurdur** (motoru çalıştırır, sonucu okur).
- Asistan bir port arkasındadır; testlerde sahte (fake) istemci kullanılır. LLM'e yalnızca `Synthetic` etiketli veri gider, `Real` etiketli veri hiçbir sağlayıcıya gitmez ([ADR 0003](decisions/0003-llm-provider-and-data-sent.md)). Sağlayıcı ürünü henüz seçilmedi; gerçek veriyi göndermek ayrı ADR ve POLSAN onayı ister.
- **Asistan ucu (spec 0009):** `POST /api/scenarios/{id}/assistant` (girişli, CSRF zorunlu) kayıtlı bir senaryo hakkında tek bir soruyu yanıtlar. Soru tek turdur, en çok 500 karakter, saklanmaz; soru ve yanıt metni veritabanına ve günlüğe yazılmaz. Sağlayıcıya yalnızca soru, senaryonun girdi değerleri ve kayıtlı motor sonuçları gider (ad, kimlik, kullanıcı gitmez). `Real` senaryo 409 ile reddedilir, sağlayıcı çağrılmaz.
- **Sayı denetimi:** yanıt metnindeki her sayı, senaryonun girdi değerlerinden ya da kayıtlı sonuçlarından birine **değer olarak** eşit olmalıdır (yazım farkı önemsiz); türetilmiş sayı (fark, oran, artış yüzdesi) geçersizdir. Alıntılar kayıtlı sonuçlarla aynı olmalıdır. Her rakam dizisi bir sayıdır, yanındaki harf ya da simge fark etmez (`999999999TRY` denetlenir; üstel yazım ve `²`, `½` gibi rakam olmayan sayı karakterleri reddedilir). `5.000` gibi tam üç rakamlı kesir yalnızca bin ayracı okunur (`0.200` bu yüzden 200 sayılır, oran 0,2 olarak tanınmaz; güvenli yönde aşırı ret). Herhangi bir boşluk karakteri (ince, sabit, dar boşluk dahil), kesme işareti ya da alt çizgiyle bölünmüş sayı (`3 200`) tek sayıdır, görünmez biçim karakterleri (sıfır genişlikli boşluk) yok sayılır, matematiksel kalın rakamlar gibi temel düzlem dışı rakamlar reddedilir; iki sayı arasında tek bir işlem işareti karakteri bulunan ifade (`1/3`, `3+5`, `5-3`) ve baştaki noktalı sayı (`.5`) reddedilir; etiket ayırıcı olarak kullanılan tek `:` ya da `-` de (`Yıl 3: 820.000.000 TRY`) işlem sayılıp reddedilir (güvenli yönde aşırı ret, B-18). İşlem işareti listesi sonludur (kesir eğik çizgisi, em dash, tam genişlikli `/ + *` gibi karakterler listede yok) ve görünmez ayraçlar (sekme, satır sonu, birleştirici işaretler) rakamları düz boşluk gibi ayırır: bunlar en iyi çabayla ele alınır ve gerçek sağlayıcı spec'inde beyaz liste yaklaşımıyla yeniden ele alınır (B-18). Denetim yalnızca **rakamları** kapsar: sözcükle yazılmış sayılar ("yüz milyon"), niteliksel iddialar ve işareti ters çevrilmiş sayı (işaret yok sayılır) denetlenemez (backlog B-18). Denetimden geçmeyen, alıntısız ya da 4000 karakteri aşan yanıt yerine sabit "veri yok" yanıtı gider. Sağlayıcı hatası ve zaman aşımı (`Assistant:TimeoutSeconds`, varsayılan 10; belirteci dinlemeyen sağlayıcı da süre sonunda kesilir) iç ayrıntısız 503 olur.
- **Sağlayıcı adı:** her yanıt `provider` alanında sağlayıcının adını taşır. Şu an tek sağlayıcı çevrimdışı `fake`tir; gerçek bir analiz değildir, arayüz bunu etiketlemelidir.
- **Asistan arayüzü (spec 0010):** ekran yanıt metnini ve referansları sunucudan geldiği gibi, düz metin olarak gösterir; sayı üretmez, etiketleri ("Örnek yanıt (sahte sağlayıcı)", veri kaynağı) atlamaz. Soru ve yanıt yalnızca açık ekranda yaşar: adrese, `localStorage` ya da `sessionStorage`'a yazılmaz. Sunucunun hata ayrıntısı gösterilmez, sabit Türkçe mesaj verilir.

## Dependencies
- Yeni NuGet/npm paketi spec veya plan'da gerekçelendirilerek eklenir; insan plan onayında karar verir.
- Ölçüt: **güncel kararlı sürüm, aktif bakım, kabul edilebilir lisans (MIT/Apache/BSD)**. Lisansı belirsiz veya bakımı bırakılmış paket kullanılmaz.
- Sürümler kilitlenir. `scripts/audit` (npm ve .NET, geçişli paketler dahil) CI'da her push ve PR'da çalışır; High veya Critical açık ya da yapılamayan denetim ("denetim yapılamadı") CI'yı kırmızı yapar, düşük ve orta dereceler listelenir ama kırmaz. Denetim ağ gerektirdiği ve sonucu koddan bağımsız değiştiği için `scripts/check`'in parçası değildir; aynı nedenle NuGet'in restore sırasındaki kendi denetimi `Directory.Build.props` içinde kapalıdır (`NuGetAudit=false`), açık eşiğini yalnızca `scripts/audit` uygular.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
