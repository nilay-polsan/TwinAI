# Spec 0045 — Borçlanma ekranı: ödeme planı simülasyonu (mini)

- Status: Approved
- Mode: lite
- Plan: `specs/plans/0045-plan.md`
- Self-critique: done
- Source: kullanıcı isteği (Nilay Cezik, 2026-12-21): yeni "Borçlanma" alanı, borçlanma simülasyonu için yeni ekran; "10000 borcunu şu faizle verirsem ne olur". Arayüz dili: önceki üç tur (0030–0042: aurora arka plan, cam kartlar, renkli ama okunaklı).
- Supersedes: yok
- Depends on: spec 0044 (`POST /api/loan/schedule`); bu dal 0044'ün üstüne kuruludur, 0044 önce birleşir.

## Intent
Yönetici Sandık'ın bir borcu verirken ya da alırken ne olacağını tek ekranda görsün: tutar, faiz, vade, yöntem ve taraf girilir; taksit, faiz ve anapara dağılımı, kalan borç ve toplamlar görünür. Ekran hesap yapmaz (mimari kural 4), 0044 API'sini çağırır.

## Changed behavior
- [ ] CB-1 — Menüde yeni **Borçlanma** girişi ve `/borrowing` rotası (oturum zorunlu, mevcut `Layout` altında; diğer sayfalar gibi).
- [ ] CB-2 — Form: **Taraf** ("Sandık borç veriyor" / "Sandık borç alıyor"), **Anapara (TRY)**, **Faiz oranı** (yüzde girilir, API'ye oran biçiminde gider) ve **Faiz dönemi** (aylık / yıllık), **Vade (ay)**, **Geri ödeme yöntemi** (Eşit taksit / Eşit anapara / Tek ödemeli). Yıllık seçilince "Yıllık oran nominal sayılır, aylık = yıllık / 12" notu görünür. Alan hataları, sunucunun Türkçe iletisiyle (`errors`) alanın altında gösterilir; mevcut `SimulationPage` ile aynı kalıp, kodlar (`codes`) bu ekranda kullanılmaz (review O-1).
- [ ] CB-3 — Sonuç: özet kutuları (aylık/ilk taksit, toplam faiz, toplam ödeme; etiketler tarafa göre: veren için "faiz geliri / toplam tahsilat", alan için "faiz gideri / toplam ödeme"), kalan borcun aya göre **SVG çizgi grafiği** (mevcut `ProjectionChart` kalıbı, `userSpaceOnUse` gradyan) ve ay ay **ödeme planı tablosu** (ay, taksit, faiz, anapara, kalan). Tablo yatay kaydırmada okunur kalır, sayılar `tr-TR` biçimli.
- [ ] CB-4 — Her sonuç "ÖRNEK VERİ" ve "varsayıma dayalı projeksiyon" ibaresini taşır (BR-7, BR-8). Renk yalnızca süs ve kimliktir; iyi/kötü, kırmızı-yeşil anlamı yok (spec 0002 tarafsızlık kuralı).
- [ ] CB-5 — Görünüm: 0039 aurora kabuğu ve cam kartlar üzerine kurulu; kart içi metinler opak/beyaz yüzeyde, çıplak metin en az `slate-700`, hata metni en az `rose-900`; sayfa içi büyük bulanık renk lekesi yok (0041 dersi). 1024–1280 px'de de okunur.

## Preserved behavior
- [ ] PB-1 — Mevcut sayfalar, rotalar ve testler (assert'ler) aynen kalır; mevcut web testleri geçer (şu an 159+). **Tek, gerekçeli istisna:** menü testi (`App.test.tsx`) "tam 1 bağlantı" diyordu; CB-1 ikinci bir bağlantı eklediği için artık iki bağlantıyı adlarıyla ve sırasıyla doğruluyor (güçlendirme; ölü bağlantı hâlâ yakalanır).
- [ ] PB-2 — Arayüz finansal sayı üretmez: gösterilen her tutar API yanıtından gelir; yalnızca biçimlendirme yapılır.

## Out of scope
- Gecikme yaşlandırması (spec 0046), kaydetme, karşılaştırma, asistan, dışa aktarma, API/motor değişikliği.

## Definition of Done
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md` (kullanıcı kararıyla; B-95..B-97 aralığı ayrıldı, giriş açılmadı)
- [ ] Criterion ↔ evidence table complete for CB-* **and** PB-*
- [ ] Spec moved to `specs/done/` (immutable there)
