# ADR 0002 — Gerçek veri aşamasında kimlik, yetki ve denetim izi

- Status: Accepted
- Date: 2026-12-08

## Context
Bugün uygulama ASP.NET Core Identity ile yerel kullanıcı (tek yönetici hesabı), çerez oturumu ve
5 hatalı denemede 15 dakika kilit kullanır (docs/security.md). Veri yalnızca sentetiktir. Gerçek POLSAN
verisi geldiğinde şu sorun çıkar: parola ve hesap yaşam döngüsünü (işten ayrılan, parola sıfırlama, MFA)
kendimiz yönetmek kurumsal veri için zayıftır. Yerel girişin iki bilinen zayıflığı da vardır: aynı
kullanıcı adına yapılan hatalı denemelerle hesabın kilitlenebilmesi (docs/security.md) ve yanlış parola
yolunun yanıt süresinin var olan kullanıcıyı var olmayandan ayırt ettirebilmesi (B-14).
Bilmediklerimiz: POLSAN'ın kimlik sağlayıcısı ve OIDC desteği, KVKK sorumlusunun görüşü, gerçek verinin
hangi kaynaktan ve hangi ayrıntıda geleceği. Bu ADR'ın kapsamı yalnızca kimlik, yetki ve denetim izidir;
veri kaynağı ve KVKK ayrı karardır.

## Decision
Gerçek veri için kimlik kurumsal OIDC'den gelir; yerel giriş yalnızca `Development` ve test ortamında
açıktır, üretimde yapılandırmayla kapalıdır ve bunu bir test kanıtlar. Yetki sunucuda uygulanır: IdP grup
talepleri rollere (`Executive`, `Finance`, `Admin`) eşlenir, varsayılan reddet kalır. Gerçek veri
ekranları ve uç noktaları için bir denetim izi tutulur (kim, ne zaman, hangi kaynağı açtı); kişisel veri
ve girdi değerleri yazılmaz.

## Consequences
- (+) Parola, kilit ve hesap yaşam döngüsü kurumun IdP'sine geçer; MFA ve işten ayrılanın erişiminin
  kesilmesi bizim işimiz olmaktan çıkar.
- (+) Üretimde yerel giriş kapalı olduğu için hesap kilitleme DoS riski ve B-14 (yanıt süresi farkı) üretim
  için ortadan kalkar; sabit süreli yanıt yazmaya gerek kalmaz.
- (+) Sentetik aşama ve bugünkü testler yerel girişle aynen sürer; geçiş geliştirmeyi bloklamaz.
- (−) POLSAN BT'nin OIDC erişimi ve onayı şart; bu bizim kontrolümüzde değil ve takvimi belirsiz.
- (−) İki kod yolu (OIDC ve yerel) kalır. Yerel yolun üretimde kazara açık kalması bir risktir; bu yüzden
  yapılandırma ve test zorunludur.
- (−) Geliştirme ve testte sahte bir OIDC sağlayıcısı gerekir; IdP grup-rol eşlemesi ayrıca tasarlanıp
  test edilir.
- (−) Denetim izi yeni bir tablo ve saklama kuralı demektir; saklama süresi KVKK kararına bağlıdır ve
  bu ADR'da belirlenmedi.
- (−) B-14 ve kilit DoS riski sentetik/dev aşamada yerel girişte olduğu gibi kalır; yalnızca üretimde
  kapanır.

## Alternatives considered
- **A. Yalnızca kurumsal OIDC, yerel giriş hiç yok:** en sade ve en güvenli son durum, ama geliştirme ve
  testte sahte IdP olmadan çalışmaz ve POLSAN onayı gelene kadar uygulamayı bloklar. Hibrit aynı sonucu
  üretimde verir, bloklamaz.
- **C. Yerel Identity kalsın, MFA ve IP sınırı eklensin:** kurum bağımlılığı yok, hızlı. Ama parola
  yaşam döngüsü, kilit DoS riski ve B-14 bizde kalır; kurumsal gerçek veri için yetersiz bulundu.
- **D. Kararı ertele:** bilmediğimize yatırım yapmaz, ama gerçek veri geldiği gün karar baskı altında
  verilir ve kimlik tasarımı veri tasarımıyla çakışır.

## Revisit triggers
- POLSAN BT'nin OIDC'yi desteklememesi (yalnızca SAML ya da ADFS): protokol seçimi yeniden açılır.
- Gerçek verinin uygulama içinden hiç erişilmemesi (yalnızca dışa aktarılmış toplu dosya): kimlik kararı
  küçülür.
- KVKK sorumlusunun bireysel kayıt gerektirmesi: ayrı ADR yazılır, denetim izi kapsamı ve saklama süresi
  genişler.
- Birden fazla uygulama örneğine geçiş: kilit sayacı, oturum ve denetim yazımı yeniden değerlendirilir.
- Kimlik sağlayıcısının belli olması: uygulama spec'i yazılırken bu ADR'a bağlı bir eşleme tasarımı çıkar.
