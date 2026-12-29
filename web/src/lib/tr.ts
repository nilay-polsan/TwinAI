// All user-facing text (Turkish). Code, identifiers and logs stay English (docs/conventions.md).
export const tr = {
  appName: 'POLSAN Dijital İkiz',
  projectionNote: 'varsayıma dayalı projeksiyon',
  networkError:
    'Sunucuya ulaşılamadı. Girdileriniz korundu; bağlantınızı kontrol edip tekrar deneyin.',
  unexpectedError: 'Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.',
  loading: 'Yükleniyor…',
  nav: { label: 'Ana menü', simulation: 'Finansal Simülasyon', borrowing: 'Borçlanma' },
  logout: 'Çıkış',
  logoutFailed: 'Çıkış yapılamadı. Lütfen tekrar deneyin.',
  login: {
    title: 'Giriş',
    username: 'Kullanıcı adı',
    password: 'Parola',
    submit: 'Giriş yap',
    submitting: 'Giriş yapılıyor…',
    invalid: 'Kullanıcı adı veya parola hatalı.',
    tagline: 'Fonun geleceğini birlikte görün',
    pitch:
      'Aidat senaryolarını saniyeler içinde hesaplayın; 1., 3. ve 5. yıl sonundaki fon büyüklüğünü yan yana inceleyin.',
    cardFund: 'Fon büyüklüğü',
    cardMembers: 'Üye sayısı',
    cardDues: 'Aylık aidat',
  },
  money: {
    read: 'Okunan değer:',
    note: 'Binlik ayırıcı nokta kullanabilirsiniz; ondalık için virgül.',
  },
  sim: {
    title: 'Finansal Simülasyon',
    intro: 'Aidat artışının 1., 3. ve 5. yıl sonundaki fon büyüklüğüne etkisini hesaplayın.',
    fields: {
      initialFund: 'Başlangıç sandık gelir büyüklüğü (TRY)',
      memberCount: 'Üye sayısı',
      monthlyDues: 'Aylık aidat (TRY)',
      ratePercent: 'Aidat artış oranı (%)',
      name: 'Senaryo adı',
    },
    hints: {
      ratePercent: 'Örn. 20 veya 12,5; −50 ile 200 arası.',
      money: 'En çok 2 ondalık basamak.',
    },
    calculate: 'Hesapla',
    calculating: 'Hesaplanıyor…',
    empty: 'Henüz sonuç yok. Değerleri girip "Hesapla" düğmesine basın.',
    resultsTitle: 'Sonuç',
    scrollRegion: 'Sonuç tablosu (yatay kaydırılabilir)',
    columns: {
      year: 'Yıl',
      base: 'Baz (TRY)',
      scenario: 'Aidat artışlı (TRY)',
      difference: 'Fark (TRY)',
    },
    year: (n: number) => `${n}. yıl`,
    save: 'Kaydet',
    saving: 'Kaydediliyor…',
    saved: (name: string) => `“${name}” kaydedildi.`,
    opened: (name: string, when: string) => `Açılan senaryo: ${name} (kayıt: ${when})`,
    savedTitle: 'Kayıtlı senaryolar',
    savedEmpty: 'Kayıtlı senaryo yok. Bir sonucu hesaplayıp adıyla kaydedin.',
    savedLoadFailed: 'Kayıtlı senaryolar yüklenemedi.',
    open: (name: string) => `${name} senaryosunu aç`,
    openShort: 'Aç',
    opening: 'Açılıyor…',
    chart: {
      title: 'Fon büyüklüğü projeksiyonu (TRY)',
      label: (from: number, to: number) =>
        `Fon büyüklüğü projeksiyonu: ${String(from)}. yıl ile ${String(to)}. yıl arası, baz ve aidat artışlı senaryo`,
      legend: 'Gösterge',
      base: 'Baz',
      scenario: 'Aidat artışlı',
    },
    tiles: {
      label: 'Yıllara göre fon büyüklüğü özeti',
    },
  },
  assistant: {
    title: 'Asistana sor',
    intro:
      'Açılan kayıtlı senaryo hakkında tek bir soru sorun; yanıt yalnızca senaryonun kendi sayılarına dayanır.',
    questionLabel: 'Sorunuz',
    counter: (n: number) => `${String(n)} / 500`,
    tooLong: 'En çok 500 karakter olabilir; sorunuzu kısaltın.',
    examplesLabel: 'Örnek sorular',
    examples: [
      'Bu senaryonun 5. yıl sonundaki fon büyüklüğü nedir?',
      'Baz ile aidat artışlı fon arasındaki fark ne kadar?',
      'Bu senaryo hangi varsayımlara dayanıyor?',
    ],
    ask: 'Sor',
    asking: 'Soruluyor…',
    yourQuestion: 'Sorduğunuz soru',
    sampleAnswer: 'Örnek yanıt (sahte sağlayıcı)',
    provider: (name: string) => `Sağlayıcı: ${name}`,
    referencesTitle: 'Yanıtın dayandığı değerler',
    figures: {
      base: 'Baz (TRY)',
      scenario: 'Aidat artışlı (TRY)',
      difference: 'Fark (TRY)',
    } as Record<string, string>,
    notFound: 'Senaryo bulunamadı.',
    realData: 'Asistan gerçek veri için henüz kullanılamaz.',
    unavailable: 'Asistan şu an yanıt veremiyor; daha sonra tekrar deneyin.',
  },
  loan: {
    title: 'Borçlanma Simülasyonu',
    intro:
      'Sandık bir tutarı verilen faizle borç verirse, ay ay ne tahsil edileceğini ve kalan borcun nasıl eridiğini görün.',
    annualNote: 'Yıllık oran nominal sayılır, aylık = yıllık / 12.',
    /** Spec 0064: shown under every horizontally scrollable table on narrow screens. */
    scrollHint: 'Tabloyu yana kaydırarak tüm sütunları görebilirsiniz.',
    /** Spec 0075: the button that opens the browser's print dialog for the result on screen. */
    print: { button: 'Yazdır' },
    /** Spec 0080: the inputs a printed result was computed for (the form is hidden in print). */
    printSummary: {
      title: 'Girdi özeti',
      rate: 'Faiz oranı',
      annualNominal: 'Yıllık (nominal)',
      startDate: 'Başlangıç tarihi',
      lateRate: 'Gecikme faizi oranı',
    },
    fields: {
      principal: 'Anapara (TRY)',
      rate: 'Faiz oranı (%)',
      period: 'Faiz dönemi',
      term: 'Vade (ay)',
      method: 'Geri ödeme yöntemi',
      startDate: 'Başlangıç tarihi (isteğe bağlı)',
      interestKind: 'Faiz türü',
    },
    hints: {
      startDate:
        'Girerseniz her taksidin vade tarihi gösterilir. Girmezseniz her ay 30 gün sayılır.',
      principal: 'En çok 6 ondalık basamak.',
      rate: 'Örn. 2 veya 2,5; 0 ile 100 arası.',
      term: '1 ile 360 arası tam sayı.',
    },
    periods: { monthly: 'Aylık', annual: 'Yıllık' },
    methods: { annuity: 'Eşit taksit', equalPrincipal: 'Eşit anapara', bullet: 'Tek ödemeli' },
    /** Spec 0058: how interest runs. */
    kinds: { compound: 'Bileşik', simple: 'Basit' },
    kindHelp: {
      compound: 'Faiz her ay, o ay başındaki kalan borç üzerinden işler.',
      simple:
        'Faiz her ay yalnızca ilk anapara üzerinden işler; faize faiz eklenmez. Bu durumda eşit taksit ve eşit anapara aynı planı verir.',
    },
    simpleNotApplied: {
      effective: 'Basit faizde efektif yıllık faiz hesaplanmaz; bileşik faiz için tanımlıdır.',
      prepay: 'Basit faizde erken ödeme hesaplanmaz; hesaplamak için bileşik faizi seçin.',
    },
    methodHelp: {
      annuity:
        'Her ay aynı tutar ödenir; faiz payı ilk aylarda en yüksektir, anapara payı ay ay artar.',
      equalPrincipal:
        'Anapara her ay eşit bölünür; faiz kalan borca işlediği için taksit ay ay azalır.',
      bullet:
        'Faiz her ay ödenir; anapara vade sonunda tek seferde ödenir, bu yüzden son ay taksidi çok büyüktür.',
    },
    calculate: 'Hesapla',
    calculating: 'Hesaplanıyor…',
    empty: 'Henüz sonuç yok. Değerleri girip "Hesapla" düğmesine basın.',
    resultsTitle: 'Ödeme planı',
    tiles: {
      label: 'Borç özeti',
      installmentMonthly: 'Aylık taksit',
      installmentFirst: 'İlk taksit',
      interest: 'Faiz geliri',
      total: 'Toplam tahsilat',
    },
    chart: {
      title: 'Kalan borç (TRY)',
      label: (from: number, to: number) =>
        `Kalan borç: ${String(from)}. ay ile ${String(to)}. ay arası`,
      month: (n: number) => `${String(n)}. ay`,
    },
    splitChart: {
      title: 'Aylık ödemenin dağılımı (TRY)',
      interest: 'Faiz payı',
      principal: 'Anapara payı',
      /** One entry per month named in the label: "1. ay faiz 120,00 TRY, anapara 880,00 TRY". */
      month: (month: number, interest: string, principal: string) =>
        `${String(month)}. ay faiz ${interest} TRY, anapara ${principal} TRY`,
      label: (parts: string) => `Aylık ödemenin faiz ve anapara payı: ${parts}`,
      /** The one number on the chart: the highest instalment, so the dashed top line is not read as something else. */
      highest: (amount: string) => `En yüksek taksit: ${amount}`,
    },
    aging: {
      title: 'Alacak yaşlandırması',
      intro:
        'Bugünün kaçıncı ayın sonu olduğunu ve bugüne dek ne kadar ödendiğini girin; vadesi gelmiş ama ödenmemiş taksitler, ne kadar geciktiklerine göre dilimlere ayrılır.',
      introDated:
        'Başlangıç tarihi girildiği için bugünün tarihini ve bugüne dek ne kadar ödendiğini girin; vadesi gelmiş ama ödenmemiş taksitler, ne kadar geciktiklerine göre dilimlere ayrılır.',
      rule: 'Her ay 30 gün sayılır; ödemeler en eski taksitten başlayarak dağıtılır; ceza hesaplanmaz, gecikme faizi yalnızca oran girerseniz hesaplanır.',
      fields: {
        month: 'Kaçıncı ay (bugün)',
        asOfDate: 'Bugünün tarihi',
        paid: 'Bugüne dek ödenen (TRY)',
        lateRate: 'Gecikme faizi oranı (%, isteğe bağlı)',
        latePeriod: 'Gecikme faizi dönemi',
      },
      ruleDated:
        'Gecikme günü, vade tarihi ile bugünün tarihi arasındaki gerçek takvim günüdür; ödemeler en eski taksitten başlayarak dağıtılır; ceza hesaplanmaz, gecikme faizi yalnızca oran girerseniz hesaplanır.',
      hints: {
        asOfDate:
          'Başlangıç tarihinden önce olamaz; vadesi bugüne dek gelen taksitler gecikme sayılır.',
        month: '0 ile vade arası; o ayın sonu "bugün" sayılır.',
        paid: 'En çok 6 ondalık basamak.',
        paidRounding:
          'Planda gösterilen tutarı olduğu gibi yazabilirsiniz; yarım kuruşa kadar fark yoksayılır.',
        lateRate:
          "Boş bırakırsanız gecikme faizi hesaplanmaz. Basit faiz, ödenmemiş tutar üzerinden, gecikmiş ay sayısıyla; yıllık oran 12'ye bölünür.",
        lateRateDated:
          "Boş bırakırsanız gecikme faizi hesaplanmaz. Basit faiz, ödenmemiş tutar üzerinden; gecikme günü takvime göre bulunur ve aylık oranın gün / 30'u uygulanır; yıllık oran 12'ye bölünür.",
      },
      calculate: 'Yaşlandırmayı hesapla',
      calculating: 'Hesaplanıyor…',
      bands: {
        current: 'Güncel',
        days1To30: '1–30 gün',
        days31To60: '31–60 gün',
        days61To90: '61–90 gün',
        over90: '90+ gün',
      },
      totals: {
        label: 'Yaşlandırma özeti',
        overdue: 'Vadesi gelmiş, ödenmemiş',
        notYetDue: 'Vadesi gelmemiş',
        remaining: 'Plana göre kalan anapara',
        lateInterest: 'Gecikme faizi',
        dueWithLateInterest: 'Ödenmemiş tutar + gecikme faizi',
      },
      chart: {
        title: 'Dilimlere göre ödenmemiş tutar (TRY)',
        label: (parts: string) => `Dilimlere göre ödenmemiş tutar: ${parts}`,
      },
      table: {
        caption: 'Gecikme dilimleri',
        scrollRegion: 'Gecikme dilimleri tablosu (kaydırılabilir)',
        band: 'Dilim',
        count: 'Taksit sayısı',
        amount: 'Tutar (TRY)',
        lateInterest: 'Gecikme faizi (TRY)',
      },
    },
    compare: {
      title: 'Yöntem karşılaştırması',
      intro:
        'Formdaki tutar, faiz ve vade için üç geri ödeme yöntemini yan yana görün. Rakamlar sunucudan gelir; sıra ve renk bir değer yargısı taşımaz.',
      action: 'Yöntemleri karşılaştır',
      calculating: 'Karşılaştırılıyor…',
      /** Spec 0061: which interest kind the table was computed with, and why two rows can match. */
      kindLabel: (kind: string) => `Faiz türü: ${kind}`,
      simpleNote:
        'Basit faizde eşit taksit ve eşit anapara aynı planı verir; tablodaki bu iki satır bu yüzden aynıdır.',
      table: {
        caption: 'Yöntem karşılaştırması',
        scrollRegion: 'Yöntem karşılaştırma tablosu (kaydırılabilir)',
        method: 'Yöntem',
        first: 'İlk taksit (TRY)',
        last: 'Son taksit (TRY)',
        interest: 'Toplam faiz (TRY)',
        total: 'Toplam ödeme (TRY)',
      },
    },
    prepay: {
      title: 'Ek ödeme simülasyonu',
      intro:
        'Planın bir ayında fazladan anapara ödemesi yaparsanız kalan planın nasıl değiştiğini görün. Rakamlar sunucudan gelir.',
      rule: 'Ek ödeme o ayın sonunda, taksitten sonra yapılır ve yalnızca anaparayı düşürür; faiz kalan anaparadan işler. Ek ödeme toplam ödemeye dahildir.',
      fields: { month: 'Ek ödeme ayı (ay sonu)', amount: 'Ek ödeme tutarı (TRY)' },
      /** Spec 0083: the second and later extra payments carry their number; the first keeps the labels above. */
      nth: {
        month: (n: number) => `${String(n)}. ek ödeme ayı (ay sonu)`,
        amount: (n: number) => `${String(n)}. ek ödeme tutarı (TRY)`,
      },
      add: 'Ek ödeme ekle',
      remove: (n: number) => `${String(n)}. ek ödemeyi sil`,
      listHint:
        'Birden fazla ek ödeme ay sırasıyla uygulanır: her biri öncekinden sonraki plana yapılır. Ay sayıları artan olmalıdır; en çok 60 ek ödeme eklenebilir.',
      hints: {
        month: '1 ile vadenin bir eksiği arası.',
        monthNext: 'Bir önceki ek ödemeden sonraki ay.',
        amount: 'En çok 6 ondalık basamak; o ayın sonundaki kalan anaparayı geçemez.',
      },
      effect: {
        legend: 'Ek ödemenin etkisi',
        shorten: 'Süreyi kısalt',
        lower: 'Taksiti düşür',
        note: 'Süreyi kısaltırsanız taksit aynı kalır, borç daha erken biter. Taksiti düşürürseniz vade aynı kalır.',
        bullet:
          'Tek ödemeli borçta vade kısaltılamaz; ek ödeme yalnızca son ödemeyi ve faizi düşürür.',
      },
      calculate: 'Ek ödemeyi hesapla',
      calculating: 'Hesaplanıyor…',
      totals: {
        label: 'Ek ödeme özeti',
        monthsSaved: 'Kısalan ay sayısı',
        interestDifference: 'Toplam faiz farkı (özgün − yeni)',
        newInterest: 'Yeni toplam faiz',
        newPayment: 'Yeni toplam ödeme (ek ödeme dahil)',
      },
      table: {
        caption: 'Ek ödemeli ödeme planı',
        scrollRegion: 'Ek ödemeli ödeme planı tablosu (kaydırılabilir)',
        month: 'Ay',
        installment: 'Taksit (TRY)',
        interest: 'Faiz (TRY)',
        principal: 'Anapara (TRY)',
        extra: 'Ek ödeme (TRY)',
        remaining: 'Kalan (TRY)',
      },
    },
    table: {
      caption: 'Ay ay ödeme planı',
      scrollRegion: 'Ödeme planı tablosu (kaydırılabilir)',
      month: 'Ay',
      dueDate: 'Vade tarihi',
      installment: 'Taksit (TRY)',
      interest: 'Faiz (TRY)',
      principal: 'Anapara (TRY)',
      remaining: 'Kalan borç (TRY)',
    },
    /** Spec 0053: the effective yearly rate and the plan year by year. */
    effective: {
      label: 'Efektif yıllık faiz',
      note: 'Aylık bileşikleşmeyle yıllık maliyet; nominal yıllık orandan farklıdır. Komisyon ve masraf dahil değildir.',
    },
    yearly: {
      title: 'Yıllık özet',
      caption: 'Yıllık özet',
      scrollRegion: 'Yıllık özet tablosu (kaydırılabilir)',
      year: 'Yıl',
      months: 'Ay sayısı',
      interest: 'Faiz (TRY)',
      principal: 'Anapara (TRY)',
      payment: 'Ödeme (TRY)',
      ending: 'Dönem sonu kalan (TRY)',
    },
  },
  compare: {
    title: 'Senaryo Karşılaştırma',
    intro:
      'Seçilen senaryoları kayıt anındaki değerleriyle yan yana görün; farklar referans senaryoya göredir.',
    action: 'Karşılaştır',
    selectionHint: 'En az 2 senaryo seçin.',
    limit: 'En fazla 5 senaryo karşılaştırılabilir.',
    back: 'Listeye dön',
    retry: 'Yeniden dene',
    loading: 'Karşılaştırma yükleniyor…',
    invalid: 'Karşılaştırma yapılamadı:',
    referenceLabel: 'Referans senaryo',
    referenceMark: '(referans)',
    noDifference: '—',
    noDifferenceNote: 'referans',
    tableCaption: 'Seçilen senaryoların yan yana karşılaştırması',
    scrollRegion: 'Karşılaştırma tablosu (yatay kaydırılabilir)',
    rows: {
      source: 'Veri kaynağı',
      initialFund: 'Başlangıç sandık gelir büyüklüğü (TRY)',
      memberCount: 'Üye sayısı',
      monthlyDues: 'Aylık aidat (TRY)',
      rate: 'Aidat artış oranı (%)',
    },
    sourceName: (source: string) =>
      source === 'Synthetic' ? 'Sentetik' : source === 'Real' ? 'Gerçek' : source,
    yearBase: (n: number) => `${String(n)}. yıl · baz fon büyüklüğü (TRY)`,
    yearScenario: (n: number) => `${String(n)}. yıl · senaryo fon büyüklüğü (TRY)`,
    yearOwn: (n: number) => `${String(n)}. yıl · kendi farkı (TRY)`,
    yearToReference: (n: number) => `${String(n)}. yıl · referansa göre fark (TRY)`,
  },
  /** Spec 0050: the CSV files of the loan plan and aging, and the buttons that download them. */
  csv: {
    schedule: {
      button: 'Ödeme planını CSV olarak indir',
      interestKind: 'Faiz türü',
      totalInterest: 'Toplam faiz (TRY)',
      totalPayment: 'Toplam ödeme (TRY)',
    },
    aging: {
      button: 'Yaşlandırmayı CSV olarak indir',
      interestKind: 'Faiz türü',
      month: 'Kaçıncı ay (bugün)',
      dueCount: 'Vadesi gelen taksit sayısı',
      asOfDate: 'Bugünün tarihi',
      band: 'Dilim',
      amount: 'Tutar (TRY)',
      count: 'Taksit sayısı',
      lateInterest: 'Gecikme faizi (TRY)',
      totalLateInterest: 'Toplam gecikme faizi (TRY)',
      totalDueWithLateInterest: 'Gecikme faizi dahil toplam (TRY)',
    },
    yearly: {
      button: 'Yıllık özeti CSV olarak indir',
      interestKind: 'Faiz türü',
      effective: 'Efektif yıllık faiz (%)',
    },
    /** Spec 0074: the method comparison and the prepayment plan as files. */
    compare: {
      button: 'Yöntem karşılaştırmasını CSV olarak indir',
      interestKind: 'Faiz türü',
    },
    prepayment: {
      button: 'Ek ödemeli planı CSV olarak indir',
      method: 'Yöntem',
      effect: 'Ek ödemenin etkisi',
    },
    downloaded: 'Dosya indirildi.',
  },
};
