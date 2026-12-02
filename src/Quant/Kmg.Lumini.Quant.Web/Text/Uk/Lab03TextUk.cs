using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB03's UI strings in Ukrainian (spec Q-060, R11): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English. The discrete Source chart's y title is
/// the notation "P(X = x)", so it fits the lab's title column (DEC-443).
/// </summary>
public sealed class Lab03TextUk : Lab03Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Усереднюйте кілька значень майже з будь-якого розподілу знову і знову й дивіться, як середні складаються в "
        + "дзвоноподібну криву - для одних вихідних розподілів швидше, ніж для інших.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Абрахам де Муавр (Abraham de Moivre), французький протестант, який оселився в Лондоні, залишивши Францію, "
        + "заробляв на життя уроками математики та розв’язуванням задач для гравців і страховиків і написав трактат про "
        + "теорію шансів, що став основною англомовною книгою з теорії ймовірностей. Одна задача йому не піддавалася: "
        + "імовірність того, що за кількох тисяч підкидань монети кількість гербів потрапить у певні межі довкола "
        + "половини, вимагає додати тисячі величезних біноміальних доданків - далеко поза можливостями ручних "
        + "обчислень. Він повертався до неї з перервами понад десять років.",
        "У 1733 році він надрукував коротку латинську статтю про наближення суми членів бінома і роздав її друзям. "
        + "Вона показувала, що за великої кількості випробувань біноміальні ймовірності лягають на гладку "
        + "дзвоноподібну криву - ту, яку тепер називають нормальною, - ширина якої зростає як квадратний корінь із "
        + "кількості випробувань, тож сума багатьох доданків стає площею під кривою. Англійською він додав цей "
        + "результат до видання своєї книги 1738 року.",
        "Близько 1810 року Лаплас (Laplace) поширив результат із підкидань монети на суми майже будь-яких незалежних "
        + "величин; Ляпунов (Lyapunov) у 1901 році та Ліндеберг (Lindeberg) у 1922 році довели його за загальних "
        + "умов, а Пойа (Pólya) назвав його центральною граничною теоремою 1920 року. Саме тому середні дуже різних "
        + "розподілів виглядають нормальними, щойно значень достатньо. Лабораторія усереднює значення з вибраного "
        + "вихідного розподілу, тож можна спостерігати, як скошений чи рівномірний розподіл перетворюється на дзвін зі "
        + "зростанням кількості спостережень на повторення.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "латиною";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожне повторення бере n спостережень із вибраного вами вихідного розподілу та усереднює їх. Велика гістограма "
        + "збирає по одному значенню на повторення: його середнє, стандартизоване як Z = √n·(x̄ − μ)/σ, тож усі вихідні "
        + "розподіли та всі n мають спільну шкалу. Пунктирна крива - це щільність стандартного нормального розподілу "
        + "φ(z), яку передбачає центральна гранична теорема. Виберіть «Сирі середні», щоб побачити самі середні x̄ на "
        + "тлі нормальної кривої N(μ, σ²/n): ті самі повторення, інша шкала. Менший графік нижче - це сам вихідний "
        + "розподіл, тож можна порівняти те, що входить, із тим, що виходить. Праворуч форма повторень стоїть поряд "
        + "із теорією.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Візьміть n незалежних значень з одного розподілу із середнім μ і скінченним стандартним відхиленням σ > 0 та "
        + "усередніть їх. Після стандартизації Z = √n·(x̄ − μ)/σ середнє має середнє 0 і стандартне відхилення 1 для "
        + "будь-якого вихідного розподілу і будь-якого n. Центральна гранична теорема стверджує більше: зі зростанням "
        + "n розподіл Z наближається до стандартного нормального N(0, 1).";

    /// <inheritdoc />
    public override string TheorySpeed =>
        "Як швидко Z стає схожим на нормальний, залежить від вихідного розподілу і від n. Симетричний розподіл, як-от "
        + "рівномірний, виглядає дзвоноподібним уже після кількох значень. Скошеному, як-от експоненційному чи "
        + "пуассонівському з малою інтенсивністю, потрібно значно більше: його асиметрія згасає лише як 1/√n. За n = 1 "
        + "нічого не усереднюється, і гістограма - це сам стандартизований вихідний розподіл.";

    /// <inheritdoc />
    public override string TheoryNoExactPromise =>
        "Теорема описує границю. За будь-якого скінченного n нормальна крива - лише наближення, а не точна "
        + "відповідність, - крім нормального вихідного розподілу, середні якого нормальні за будь-якого n.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheorySpeed, TheoryNoExactPromise];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Навіть коли Z дуже близький до нормального, стовпці коливаються навколо кривої: R повторень - це скінченна "
        + "вибірка, і коливання зменшуються лише як 1/√R.",
        "Дискретний вихідний розподіл дає ґратку можливих середніх. Стовпці стоять на цій ґратці й ніколи не стають "
        + "гладкою кривою, хоча їхній контур наближається до φ(z).",
        "Хвости підлаштовуються останніми. Далеко від 0 середні скошеного розподілу лишаються перекошеними ще довго "
        + "після того, як центр уже виглядає нормальним.",
        "Гістограма охоплює Z приблизно від −4 до 4. Повторення за її межами зараховуються до «◂ нижче» і «вище ▸» та "
        + "до всіх показників, а не відкидаються.",
        "Z і «Сирі середні» показують ті самі повторення. Перемикач змінює шкалу, а не дані.",
    ];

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
    public override string TryThisTitle(string id) => id switch
    {
        "try-drag-n" => "Від скошеного до дзвона",
        "try-normal-in" => "Нормальне на вході - нормальне на виході",
        "try-uniform-fast" => "Рівномірний швидко стає дзвоном",
        "try-rare-events" => "n = 30 вистачає не завжди",
        "try-raw-means" => "Середні звужуються",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-drag-n" =>
            "Повільно потягніть n від 1 до 50. Скошена гістограма експоненційного розподілу нахиляється дедалі менше й "
            + "осідає поблизу кривої. Кожне повторення зберігає свої значення й лише додає нові.",
        "try-normal-in" =>
            "З нормальним вихідним розподілом гістограма йде за кривою вже за n = 1. Потягніть n: асиметрія та ексцес, "
            + "які передбачає теорія, лишаються 0, бо середні нормальних значень нормальні за будь-якого n.",
        "try-uniform-fast" =>
            "Потягніть n вгору від 1. Симетричний розподіл без довгого хвоста виглядає дзвоноподібним уже після кількох "
            + "значень на повторення - набагато раніше, ніж експоненційний.",
        "try-rare-events" =>
            "Кожне повторення - це 30 підкидань монети, що випадає гербом 1 раз зі 100, тож більшість середніх дорівнює "
            + "0 або 1/30. Стовпці стоять на грубій ґратці й сильно нахилені вправо. Асиметрія, яку передбачає теорія, "
            + "γ₁/√n, усе ще близько 1.8 за n = 30 - далеко від 0 нормального розподілу.",
        "try-raw-means" =>
            "Перемикайтеся між Z і «Сирі середні», поки n зростає. Сирі середні дедалі щільніше скупчуються навколо μ із "
            + "розкидом σ/√n, тоді як Z зберігає ту саму ширину. Саме стандартизація робить форми порівнянними.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DistributionName(Lab03Distribution distribution) => distribution switch
    {
        Lab03Distribution.Normal => "Нормальний",
        Lab03Distribution.Uniform => "Рівномірний",
        Lab03Distribution.Exponential => "Експоненційний",
        Lab03Distribution.Binomial => "Біноміальний",
        Lab03Distribution.Poisson => "Пуассонівський",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab03.DistributionId => "Розподіл",
        Lab03.MuId => "Середнє μ",
        Lab03.SigmaId => "Станд. відхилення σ",
        Lab03.AId => "Нижня межа a",
        Lab03.BId => "Верхня межа b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "Інтенсивність λ",
        Lab03.TrialsId => "Випробування m",
        Lab03.ProbabilityId => "Імовірність успіху p",
        Lab03.ObservationsId => "Спостереження на повторення n",
        Lab03.ReplicatesId => "Повторення R",
        Lab03.ShowId => "Гістограма показує",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab03.MuId => "μ",
        Lab03.SigmaId => "σ",
        Lab03.AId => "a",
        Lab03.BId => "b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "λ",
        Lab03.TrialsId => "m",
        Lab03.ProbabilityId => "p",
        Lab03.ObservationsId => "n",
        Lab03.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ShowMean => "Сирі середні";

    /// <inheritdoc />
    public override string ShowName(Lab03Show show) => show switch
    {
        Lab03Show.Z => ShowZ,
        Lab03Show.Mean => ShowMean,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R має бути не більше ніж {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: за R = {NumberFormat.Prose.Integer(replicates)} "
        + $"n може бути щонайбільше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R має бути не більше ніж {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: за n = {NumberFormat.Prose.Integer(observations)} "
        + $"R може бути щонайбільше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab03.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab03.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        var total = observations * replicates;
        var values = total < 1_000_000 && total % 10 is >= 1 and <= 4 && total % 100 is < 11 or > 14
            ? "значення"
            : "значень";
        return $"n × R = {NumberFormat.Prose.WorkTotal(total)} {values}";
    }

    /// <inheritdoc />
    public override string NoSpreadReason => "Не визначено - усі середні повторень однакові.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Потрібне щонайменше 1 повторення.",
        NeedsAtLeastObservations needs =>
            $"Потрібно щонайменше {NumberFormat.Prose.Integer(needs.Count)} {ReplicatesWord(needs.Count)}.",
        NoSpread => NoSpreadReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string LegendZBars => "Стандартизовані середні Z (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendZCurve => "Нормальна крива φ(z) (пунктир)";

    /// <inheritdoc />
    public override string LegendRawBars => "Середні повторень x̄ (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendRawCurve => "Нормальна крива N(μ, σ²/n) (пунктир)";

    /// <inheritdoc />
    public override string LegendSourceDensity => "Щільність вихідного розподілу (пунктир)";

    /// <inheritdoc />
    public override string LegendSourceMass => "Імовірності вихідного розподілу (контурні маркери)";

    /// <inheritdoc />
    public override string LegendBars(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZBars,
        Lab03Show.Mean => LegendRawBars,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string LegendCurve(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZCurve,
        Lab03Show.Mean => LegendRawCurve,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string LegendSource(bool isDiscrete) => isDiscrete ? LegendSourceMass : LegendSourceDensity;

    /// <inheritdoc />
    public override string ZChartLabel => "Гістограма стандартизованих середніх Z з нормальною кривою";

    /// <inheritdoc />
    public override string RawChartLabel => "Гістограма середніх повторень x̄ з нормальною кривою";

    /// <inheritdoc />
    public override string SourceDensityChartLabel => "Щільність вихідного розподілу";

    /// <inheritdoc />
    public override string SourceMassChartLabel => "Імовірності вихідного розподілу";

    /// <inheritdoc />
    public override string CanvasLabel => "Гістограма середніх повторень і вихідний розподіл";

    /// <inheritdoc />
    public override string HistogramChartLabel(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZChartLabel,
        Lab03Show.Mean => RawChartLabel,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string SourceChartLabel(bool isDiscrete) => isDiscrete ? SourceMassChartLabel : SourceDensityChartLabel;

    /// <inheritdoc />
    public override string ChartSummary(Lab03Distribution distribution, long r, long replicates, long n, Lab03Show show)
    {
        var draws = n == 1 ? "кожне - одне значення" : $"кожне - середнє {NumberFormat.Prose.Integer(n)} {ValuesGenitive(n)}";
        var bars = show == Lab03Show.Mean ? "середні повторень x̄" : "стандартизовані середні Z";
        var curve = show == Lab03Show.Mean
            ? "нормальна щільність N(μ, σ²/n)"
            : "щільність стандартного нормального розподілу φ(z)";
        var source = IsDiscrete(distribution)
            ? "імовірності вихідного розподілу - контурними маркерами"
            : "щільність вихідного розподілу - пунктирною кривою";
        return $"Гістограма {NumberFormat.Prose.Progress(r, replicates)} {ReplicatesGenitive(replicates)}, {draws}, "
            + $"з розподілу «{DistributionName(distribution)}»: {bars} - заповненими стовпцями, {curve} - пунктирною "
            + $"кривою; нижче {source}.";
    }

    /// <inheritdoc />
    public override string StripZStandardDeviation => "СВ Z | 1";

    /// <inheritdoc />
    public override string StripZSkewness => "Асим. Z | γ₁/√n";

    /// <inheritdoc />
    public override string StripRawStandardDeviation => "СВ x̄ | σ/√n";

    /// <inheritdoc />
    public override string StripRawSkewness => "Асим. x̄ | γ₁/√n";

    /// <inheritdoc />
    public override string StripStandardDeviation(Lab03Show show) =>
        show == Lab03Show.Mean ? StripRawStandardDeviation : StripZStandardDeviation;

    /// <inheritdoc />
    public override string StripSkewness(Lab03Show show) => show == Lab03Show.Mean ? StripRawSkewness : StripZSkewness;

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab03Snapshot snapshot, long replicates, Lab03Show show)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var raw = show == Lab03Show.Mean;
        string Spoken(Lab03Readout readout) =>
            Lab03ReadoutRoll.TargetOf(readout, snapshot, show) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{(raw ? RawMean : ZMean)} {Spoken(Lab03Readout.Mean)}, "
            + $"{(raw ? RawMeanTheory : ZMeanTheory)} {Spoken(Lab03Readout.MeanTheory)}. "
            + $"{(raw ? RawStandardDeviation : ZStandardDeviation)} {Spoken(Lab03Readout.StandardDeviation)}, "
            + $"{(raw ? RawStandardDeviationTheory : ZStandardDeviationTheory)} {Spoken(Lab03Readout.StandardDeviationTheory)}. "
            + $"{(raw ? RawSkewness : ZSkewness)} {Spoken(Lab03Readout.Skewness)}, {SkewnessTheory} {Spoken(Lab03Readout.SkewnessTheory)}. "
            + $"{(raw ? RawExcessKurtosis : ZExcessKurtosis)} {Spoken(Lab03Readout.ExcessKurtosis)}, "
            + $"{ExcessKurtosisTheory} {Spoken(Lab03Readout.ExcessKurtosisTheory)}.";
    }

    /// <inheritdoc />
    public override string Replicates => "Повторення";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Повторення, обчислені досі, із загальних R. Кожне - середнє n значень.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + " " + ReplicatesWord(total);

    /// <inheritdoc />
    public override string ZMean => "Середнє Z";

    /// <inheritdoc />
    public override string ZMeanTooltip => "Середнє значень Z, отриманих досі.";

    /// <inheritdoc />
    public override string ZMeanTheoryTooltip =>
        "Z стандартизовано, тож його середнє дорівнює 0 для будь-якого вихідного розподілу і будь-якого n.";

    /// <inheritdoc />
    public override string ZStandardDeviation => "Станд. відхилення Z";

    /// <inheritdoc />
    public override string ZStandardDeviationTooltip => "Розкид значень Z, отриманих досі, з діленням на r − 1.";

    /// <inheritdoc />
    public override string ZStandardDeviationTheoryTooltip => "Z стандартизовано, тож його стандартне відхилення дорівнює 1.";

    /// <inheritdoc />
    public override string ZSkewness => "Асиметрія Z";

    /// <inheritdoc />
    public override string ZSkewnessTooltip =>
        "Міра перекосу значень Z: 0 для симетричної форми, додатна, коли правий хвіст довший.";

    /// <inheritdoc />
    public override string ZExcessKurtosis => "Ексцес Z";

    /// <inheritdoc />
    public override string ZExcessKurtosisTooltip =>
        "Наскільки важкі хвости значень Z порівняно з нормальним розподілом, для якого ексцес дорівнює 0.";

    /// <inheritdoc />
    public override string SkewnessTheoryTooltip =>
        "Асиметрія вихідного розподілу, поділена на √n: точна асиметрія Z, що зменшується до 0 нормального розподілу.";

    /// <inheritdoc />
    public override string ExcessKurtosisTheoryTooltip =>
        "Ексцес вихідного розподілу, поділений на n: точне значення для Z, що зменшується до 0 нормального розподілу.";

    /// <inheritdoc />
    public override string RawMean => "Середнє x̄";

    /// <inheritdoc />
    public override string RawMeanTooltip => "Середнє середніх повторень x̄, отриманих досі.";

    /// <inheritdoc />
    public override string RawMeanTheory => "Середнє E[X]";

    /// <inheritdoc />
    public override string RawMeanTheoryTooltip => "Середнє, яке передбачає розподіл, - довгострокове середнє.";

    /// <inheritdoc />
    public override string RawStandardDeviation => "Станд. відхилення x̄";

    /// <inheritdoc />
    public override string RawStandardDeviationTooltip =>
        "Розкид середніх повторень x̄, отриманих досі, з діленням на r − 1.";

    /// <inheritdoc />
    public override string RawStandardDeviationTheory => "Стандартна похибка σ/√n";

    /// <inheritdoc />
    public override string RawStandardDeviationTheoryTooltip =>
        "σ вихідного розподілу, поділене на √n: типовий розкид середнього n значень.";

    /// <inheritdoc />
    public override string RawSkewness => "Асиметрія x̄";

    /// <inheritdoc />
    public override string RawSkewnessTooltip =>
        "Міра перекосу середніх повторень x̄: 0 для симетричної форми, додатна, коли правий хвіст довший. "
        + "Стандартизація не змінює форми, тож асиметрія та сама, що й у Z.";

    /// <inheritdoc />
    public override string RawExcessKurtosis => "Ексцес x̄";

    /// <inheritdoc />
    public override string RawExcessKurtosisTooltip =>
        "Наскільки важкі хвости середніх повторень x̄ порівняно з нормальним розподілом, для якого ексцес дорівнює 0. "
        + "Стандартизація не змінює форми, тож ексцес той самий, що й у Z.";

    /// <inheritdoc />
    public override string BelowRange => "Нижче діапазону";

    /// <inheritdoc />
    public override string BelowRangeTooltip =>
        "Повторення ліворуч від першого стовпця. Вони враховуються в кожному показнику, але не малюються.";

    /// <inheritdoc />
    public override string AboveRange => "Вище діапазону";

    /// <inheritdoc />
    public override string AboveRangeTooltip =>
        "Повторення праворуч від останнього стовпця. Вони враховуються в кожному показнику, але не малюються.";

    /// <inheritdoc />
    public override string ZAxisX => "Стандартизоване середнє Z";

    /// <inheritdoc />
    public override string RawAxisX => "Середнє повторення x̄";

    /// <inheritdoc />
    public override string HistogramAxisY => "Щільність";

    /// <inheritdoc />
    public override string SourceAxisX => "Значення x";

    /// <inheritdoc />
    public override string SourceAxisYDensity => "Щільність";

    /// <inheritdoc />
    public override string SourceAxisYProbabilityMass => "P(X = x)";

    /// <inheritdoc />
    public override string HistogramAxisX(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZAxisX,
        Lab03Show.Mean => RawAxisX,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string SourceAxisY(bool isDiscrete) => isDiscrete ? SourceAxisYProbabilityMass : SourceAxisYDensity;

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} повторень";

    // After a count: "повторення" after 1 and 2-4, "повторень" otherwise (11-14 too).
    private static string ReplicatesWord(long count) => (count % 10, count % 100) switch
    {
        (_, >= 11 and <= 14) => "повторень",
        (>= 1 and <= 4, _) => "повторення",
        _ => "повторень",
    };

    // "Гістограма N ...": "повторення" after a count ending in 1 (not 11), "повторень" otherwise.
    private static string ReplicatesGenitive(long count) =>
        count % 10 == 1 && count % 100 != 11 ? "повторення" : "повторень";

    // "середнє N ...": "значення" after a count ending in 1 (not 11), "значень" otherwise.
    private static string ValuesGenitive(long count) =>
        count % 10 == 1 && count % 100 != 11 ? "значення" : "значень";

    private static bool IsDiscrete(Lab03Distribution distribution) =>
        distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson;

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
