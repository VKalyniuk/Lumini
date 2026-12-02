using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB01's UI strings in Ukrainian (spec Q-060, R8): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab01TextUk : Lab01Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Візьміть вибірку з розподілу і подивіться, як вона наближається до форми розподілу.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Наприкінці XIX століття нормальну криву вважали формою майже будь-якого набору вимірювань - від зросту "
        + "солдатів до похибок астрономів. Біологи, які збирали дані про еволюцію, як-от Волтер Велдон (Walter "
        + "Weldon) зі своїми вимірюваннями крабів із Неаполітанської затоки, раз у раз отримували підрахунки, "
        + "перекошені або з двома горбами, яких нормальна крива описати не могла. Карл Пірсон (Karl Pearson), "
        + "математик з Університетського коледжу Лондона, взявся за цю задачу в серії мемуарів про "
        + "математичну теорію еволюції.",
        "Другий мемуар, 1895 року, запропонував сімейство кривих, достатньо широке, щоб описувати як симетричні, "
        + "так і асиметричні дані. Кожну криву обирають, прирівнюючи кілька підсумкових чисел вибірки - її "
        + "середнє, розкид і асиметрію, - а Пірсон поділив криві на типи за формами, яких вони набувають. Він "
        + "підганяв їх до спостережених таблиць частот, зображених стовпцями над інтервалами, і порівнював кожну "
        + "криву з її стовпцями. У примітці він пояснив, що ввів слово «гістограма» на своїх лекціях саме для "
        + "такого графіка.",
        "Криві Пірсона швидко поширилися в біології, а згодом і в економіці, а метод моментів, яким він їх "
        + "добирав, використовували ще десятиліттями, хоча Рональд Фішер (Ronald Fisher) пізніше показав, що "
        + "метод максимальної правдоподібності зазвичай краще обирає параметри. Глибше питання - наскільки "
        + "близько стовпці вибірки повторюють криву - привело Пірсона 1900 року до критерію узгодженості "
        + "хі-квадрат. У лабораторії більша вибірка з обраного розподілу показує, як стовпці гістограми "
        + "лягають на криву, накреслену над ними.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Лабораторія бере спостереження одне за одним з обраного вами розподілу, і кожне потрапляє у свій стовпець "
        + "гістограми. Поверх неї накреслено теорію: пунктирну криву щільності для неперервного розподілу або "
        + "контурні маркери ймовірності кожного значення для дискретного. Коли на осі Y щільність, площі стовпців "
        + "можна порівнювати з площею під кривою; коли відносна частота, кожен стовпець - це частка спостережень у "
        + "ньому. Значення поза накресленим діапазоном зараховуються до «нижче» і «вище», а не відкидаються. Смуга "
        + "під графіком показує останні 60 спостережень на числовій прямій, найновіше виділено. Праворуч кожна "
        + "вибіркова статистика стоїть поруч зі значенням, яке передбачає теорія.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Кожне спостереження береться незалежно з того самого розподілу. Вибіркові статистики праворуч оцінюють "
        + "середнє і дисперсію розподілу та наближаються до них, коли вибірка зростає.";

    /// <inheritdoc />
    public override string Theory(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal =>
            "Дзвоноподібна крива: значення симетрично скупчуються навколо середнього μ з розкидом σ. Вона з’являється "
            + "щоразу, коли додається багато малих незалежних впливів.",
        Lab01Distribution.Uniform =>
            "Кожне значення між a і b однаково ймовірне; поза цим відрізком нічого статися не може.",
        Lab01Distribution.Exponential =>
            "Час очікування до наступної події, коли події відбуваються зі сталою середньою інтенсивністю λ. Короткі "
            + "очікування найчастіші, але трапляються й довгі, тому форма скошена праворуч.",
        Lab01Distribution.Binomial =>
            "Кількість успіхів у m незалежних випробуваннях, кожне з яких успішне з імовірністю p - наприклад, "
            + "кількість гербів у m підкиданнях монети.",
        Lab01Distribution.Poisson =>
            "Кількість рідкісних незалежних подій за фіксований проміжок, коли вони відбуваються із середньою "
            + "інтенсивністю λ - наприклад, дзвінки за хвилину.",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-small-sample" => "Малі вибірки шумні",
        "try-large-sample" => "Більше даних - точніший збіг",
        "try-bins" => "Інтервали змінюють картину",
        "try-shift-scale" => "Ті самі значення, нові параметри",
        "try-binomial-shape" => "Кількість, схожа на нормальний розподіл",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-small-sample" =>
            "Натисніть «Нове зерно» кілька разів: форма стрибає від вибірки до вибірки, хоча розподіл не змінюється.",
        "try-large-sample" =>
            "Відтворіть на 64x і подивіться, як стовпці лягають на криву, а різниця між x̄ і E[X] зменшується.",
        "try-bins" =>
            "Потягніть «Інтервали» від 10 до 100: ті самі дані виглядають гладкими, потім зубчастими - змінився лише малюнок, не вибірка.",
        "try-shift-scale" =>
            "Потягніть μ - і вся гістограма зсувається, не змінюючи форми; потягніть σ - і вона розтягується навколо μ "
            + "- кожне спостереження - те саме значення, лише перемасштабоване.",
        "try-binomial-shape" =>
            "Тепер потягніть p до 0.02 і подивіться, як симетричний дзвін стає скошеним і скупчується біля 0.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Скінченна вибірка ніколи точно не збігається з кривою. Розбіжності великі для малих вибірок і зменшуються "
        + "приблизно як 1/√n, тож повністю не зникають ніколи.",
        "Картина залежить від інтервалів: замало - і форма ховається, забагато - і шум здається структурою. Дані при "
        + "цьому ті самі.",
        "Стовпці не завжди охоплюють увесь розподіл. Де розподіл має жорстку межу, стовпці зупиняються на ній: 0 для "
        + "експоненційного, a і b для рівномірного. Деінде вони зупиняються на точках 0.1% і 99.9%. Тож стовпці "
        + "охоплюють центральні 99.8% нормального розподілу, увесь рівномірний і 99.9% експоненційного. Для "
        + "дискретного розподілу є по одному стовпцю на кожне значення від його точки 0.05% до точки 99.95%, що "
        + "охоплює щонайменше 99.9% імовірності. Спостереження поза стовпцями не відкидаються: їх зараховано до "
        + "«◂ Нижче діапазону» і «Вище діапазону ▸», і вони враховуються в підсумках.",
        "Числа дає генератор псевдовипадкових чисел: вони поводяться як випадкові значення, але те саме зерно завжди "
        + "дає ту саму вибірку, і саме тому посилання відтворюване.",
        "Реальні дані рідко точно відповідають будь-якому з цих п’яти розподілів; це моделі, а не описи світу.",
    ];

    /// <inheritdoc />
    public override string DistributionName(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal => "Нормальний",
        Lab01Distribution.Uniform => "Рівномірний",
        Lab01Distribution.Exponential => "Експоненційний",
        Lab01Distribution.Binomial => "Біноміальний",
        Lab01Distribution.Poisson => "Пуассонівський",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab01.DistributionId => "Розподіл",
        Lab01.MuId => "Середнє μ",
        Lab01.SigmaId => "Станд. відхилення σ",
        Lab01.AId => "Нижня межа a",
        Lab01.BId => "Верхня межа b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "Інтенсивність λ",
        Lab01.TrialsId => "Випробування m",
        Lab01.ProbabilityId => "Імовірність успіху p",
        Lab01.SampleSizeId => "Обсяг вибірки n",
        Lab01.BinsId => "Інтервали",
        Lab01.YAxisId => "Вісь Y",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab01.MuId => "μ",
        Lab01.SigmaId => "σ",
        Lab01.AId => "a",
        Lab01.BId => "b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "λ",
        Lab01.TrialsId => "m",
        Lab01.ProbabilityId => "p",
        Lab01.SampleSizeId => "n",
        Lab01.BinsId => "Кількість інтервалів",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string YAxisDensity => "Щільність";

    /// <inheritdoc />
    public override string YAxisFrequency => "Відносна частота";

    /// <inheritdoc />
    public override string YAxisProbabilityMass => "Імовірність";

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Дзвоноподібна крива",
        "flat" => "Рівна",
        "waiting-times" => "Час очікування",
        "coin-flips" => "Підкидання монети",
        "rare-events" => "Рідкісні події",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string Observations => "Спостереження";

    /// <inheritdoc />
    public override string ObservationsTooltip => "Скільки спостережень уже взято з обсягу вибірки n.";

    /// <inheritdoc />
    public override string SampleMean => "Вибіркове середнє x̄";

    /// <inheritdoc />
    public override string SampleMeanTooltip => "Середнє спостережень, узятих досі.";

    /// <inheritdoc />
    public override string Mean => "Середнє E[X]";

    /// <inheritdoc />
    public override string MeanTooltip => "Середнє, яке передбачає розподіл, - довгострокове середнє.";

    /// <inheritdoc />
    public override string SampleVariance => "Вибіркова дисперсія s²";

    /// <inheritdoc />
    public override string SampleVarianceTooltip => "Середній квадрат відстані від x̄, з діленням на k − 1.";

    /// <inheritdoc />
    public override string Variance => "Дисперсія Var[X]";

    /// <inheritdoc />
    public override string VarianceTooltip => "Розкид, який передбачає розподіл.";

    /// <inheritdoc />
    public override string SampleStandardDeviation => "Вибіркове станд. відхилення s";

    /// <inheritdoc />
    public override string StandardDeviation => "Станд. відхилення √Var[X]";

    /// <inheritdoc />
    public override string StandardDeviationTooltip => "Квадратний корінь із дисперсії, у тих самих одиницях, що й дані.";

    /// <inheritdoc />
    public override string BelowRange => "Нижче діапазону";

    /// <inheritdoc />
    public override string BelowRangeTooltip =>
        "Спостереження, менші за перший стовпець. Вони враховуються в кожній частці, але не малюються.";

    /// <inheritdoc />
    public override string ProbabilityBelowRange => "P(X нижче діапазону)";

    /// <inheritdoc />
    public override string ProbabilityBelowRangeTooltip => "Імовірність, що значення потрапить нижче першого стовпця.";

    /// <inheritdoc />
    public override string AboveRange => "Вище діапазону";

    /// <inheritdoc />
    public override string AboveRangeTooltip =>
        "Спостереження, більші за останній стовпець. Вони враховуються в кожній частці, але не малюються.";

    /// <inheritdoc />
    public override string ProbabilityAboveRange => "P(X вище діапазону)";

    /// <inheritdoc />
    public override string ProbabilityAboveRangeTooltip => "Імовірність, що значення потрапить вище останнього стовпця.";

    /// <inheritdoc />
    public override string ObservationsProgress(long k, long n) => NumberFormat.Progress(k, n) + " " + ObservationsWord(n);

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab01Snapshot snapshot, long sampleSize)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var statistics = snapshot.Statistics;
        var theory = snapshot.Theory;
        return $"{ObservationsProgress(snapshot.Progress, sampleSize)}. "
            + $"{SampleMean} {NumberFormat.EstimateSpoken(statistics.Mean, Powers)}, {Mean} {NumberFormat.RealSpoken(theory.Mean, Powers)}. "
            + $"{SampleVariance} {NumberFormat.EstimateSpoken(statistics.Variance, Powers)}, {Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}.";
    }

    /// <inheritdoc />
    public override string ChartSummary(Lab01Distribution distribution, long k, long n)
    {
        var theory = distribution is Lab01Distribution.Binomial or Lab01Distribution.Poisson
            ? "контурними маркерами ймовірності кожного значення"
            : "пунктирною кривою щільності";
        return $"Гістограма {NumberFormat.Prose.Progress(k, n)} {ObservationsWord(n)} з розподілу «{DistributionName(distribution)}»: "
            + $"вибірка - заповненими стовпцями, теорія - {theory}.";
    }

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} спостережень";

    // "спостереження" after a count ending in 1-4 (not 11-14), "спостережень" otherwise.
    private static string ObservationsWord(long count) =>
        count % 10 is >= 1 and <= 4 && count % 100 is < 11 or > 14 ? "спостереження" : "спостережень";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
