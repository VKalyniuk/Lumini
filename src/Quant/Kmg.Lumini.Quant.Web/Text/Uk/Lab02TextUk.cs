using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB02's UI strings in Ukrainian (spec Q-060, R8): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab02TextUk : Lab02Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Подивіться, як поточні середні випадкових значень наближаються до справжнього середнього, як швидко "
        + "зменшується похибка, і познайомтеся з розподілом, для якого вони ніколи не стабілізуються.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Азартні ігри дали теорії ймовірностей перші розрахунки в XVII столітті завдяки Паскалю (Pascal), Ферма "
        + "(Fermat) і Гюйгенсу (Huygens), але в грі шанси відомі заздалегідь: правильний гральний кубик випадає "
        + "кожною гранню однаково часто. Якоб Бернуллі (Jakob Bernoulli), професор математики в Базелі, поставив "
        + "зворотне питання, важливе майже для всього поза іграми: коли шанси невідомі, як-от для погоди чи "
        + "тривалості життя, чи можна дізнатися їх з того, як часто щось траплялося раніше?",
        "Його відповідь, яку, за його словами, він обмірковував двадцять років, з’явилася в книзі Ars conjectandi "
        + "(Мистецтво припущень), надрукованій 1713 року, через вісім років після його смерті; до друку її "
        + "підготував його племінник Ніколаус (Nicolaus). Її четверта частина доводить, що зі зростанням кількості "
        + "випробувань частка успіхів як завгодно близько наближається до справжньої ймовірності з імовірністю, як "
        + "завгодно близькою до достовірності. Бернуллі не зупинився на границі: він обчислив, скільки випробувань "
        + "достатньо для заданих точності й достовірності, і виявив, що це число незручно велике.",
        "Пуассон (Poisson) назвав цей результат законом великих чисел у 1830-х роках, а Чебишов (Chebyshev), "
        + "Марков (Markov) і Колмогоров (Kolmogorov) згодом довели його за дедалі слабших умов. Саме завдяки цьому "
        + "закону середньому багатьох значень узагалі можна довіряти, і через нього ж воно може підвести: закон "
        + "вимагає, щоб розподіл мав середнє, а розподіл Коші (Cauchy) його не має. Лабораторія показує поточні "
        + "середні багатьох послідовностей значень, тож видно, як смуга звужується навколо середнього, а середні "
        + "для розподілу Коші так і не стабілізуються.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "латиною";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна лінія - одна послідовність незалежних значень з обраного вами розподілу. На кожному кроці k вона "
        + "показує середнє перших k значень. Горизонтальна пунктирна лінія - це середнє E[X], яке передбачає розподіл, "
        + "а затінена смуга навколо неї звужується як 1.96·σ/√k: для нормального джерела близько 95 % середніх лежать "
        + "у ній за будь-якого k. Першу послідовність виділено; її числа - праворуч. Менший графік нижче показує, "
        + "наскільки кожне середнє віддалене від E[X], у подвійній логарифмічній шкалі, поруч з опорною лінією "
        + "σ/√k.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Якщо значення незалежні й походять з одного розподілу зі скінченним середнім, їхнє поточне середнє "
        + "збігається до цього середнього зі зростанням k - це закон великих чисел. Про окремий крок він нічого не "
        + "каже: похибка може якийсь час зростати, перш ніж знову зменшитися. Якщо скінченна ще й дисперсія, типова "
        + "похибка спадає як σ/√k, тож учетверо більше значень зменшують її вдвічі.";

    /// <inheritdoc />
    public override string CauchyMomentsUndefined => "E[X] і σ не визначені.";

    /// <inheritdoc />
    public override string CauchyText =>
        "Розподіл Коші (Cauchy) не має скінченного середнього, тож закон великих чисел не діє: одне екстремальне "
        + "значення може зрушити середнє будь-коли, скільки б значень не було до нього. Середнє k значень з розподілу "
        + "Коші має той самий розподіл, що й одне значення, яким би не було k.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal or Lab02Distribution.Uniform or Lab02Distribution.Exponential
            or Lab02Distribution.Binomial or Lab02Distribution.Poisson => [],
        Lab02Distribution.Cauchy => [CauchyMomentsUndefined, CauchyText],
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Смуга - це нормальне наближення: для асиметричного чи дискретного джерела її справжнє покриття за малого k "
        + "не дорівнює точно 95 %.",
        "Частка всередині смуги змінюється від запуску до запуску; за 50 послідовностей вона зазвичай відрізняється "
        + "від 95 % на кілька пунктів, а не дорівнює рівно 95 %.",
        "Логарифмічна вісь x розтягує ранні кроки, де середні змінюються найбільше.",
        "Смуга стосується середніх за одного k, а не цілих траєкторій: за довгий запуск більшість траєкторій у якийсь "
        + "момент виходять за її межі.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Дзвоноподібна крива",
        "waiting-times" => "Час очікування",
        "coin-flips" => "Підкидання монети",
        "rare-events" => "Рідкісні події",
        "heavy-tails" => "Важкі хвости",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-more-sequences" => "Більшість траєкторій лишаються в смузі",
        "try-long-run" => "Довгий запуск",
        "try-no-noise" => "Немає розкиду - немає смуги",
        "try-cauchy" => "Середні, що ніколи не стабілізуються",
        "try-one-sequence" => "Одна траєкторія блукає",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-more-sequences" =>
            "Близько 95 % з 50 середніх опиняються наприкінці в смузі. Натисніть «Нове зерно» кілька разів: частка "
            + "змінюється, але лишається біля 0.95.",
        "try-long-run" =>
            "На графіку похибок похибки спадають приблизно вздовж лінії σ/√k: удесятеро більше значень зменшують їх "
            + "приблизно втричі.",
        "try-no-noise" =>
            "За p = 1 кожне значення дорівнює 20: смуга стягується в лінію, і кожне середнє дорівнює E[X].",
        "try-cauchy" =>
            "Прокрутіть запуск повзунком прогресу: час від часу одне екстремальне значення збиває середнє, навіть "
            + "наприкінці запуску.",
        "try-one-sequence" =>
            "Прокрутіть запуск повзунком прогресу: середнє не наближається на кожному кроці - воно може якийсь час "
            + "віддалятися, перш ніж повернутися. Натисніть «Нове зерно», щоб побачити іншу траєкторію.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DistributionName(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal => "Нормальний",
        Lab02Distribution.Uniform => "Рівномірний",
        Lab02Distribution.Exponential => "Експоненційний",
        Lab02Distribution.Binomial => "Біноміальний",
        Lab02Distribution.Poisson => "Пуассонівський",
        Lab02Distribution.Cauchy => "Коші",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab02.DistributionId => "Розподіл",
        Lab02.MuId => "Середнє μ",
        Lab02.SigmaId => "Станд. відхилення σ",
        Lab02.AId => "Нижня межа a",
        Lab02.BId => "Верхня межа b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "Інтенсивність λ",
        Lab02.TrialsId => "Випробування m",
        Lab02.ProbabilityId => "Імовірність успіху p",
        Lab02.CauchyLocationId => "Зсув x₀",
        Lab02.CauchyScaleId => "Масштаб γ",
        Lab02.ObservationsId => "Спостереження n",
        Lab02.SequencesId => "Послідовності M",
        Lab02.XAxisId => "Вісь x поточних середніх",
        Lab02.BandId => "Показати смугу",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab02.MuId => "μ",
        Lab02.SigmaId => "σ",
        Lab02.AId => "a",
        Lab02.BId => "b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "λ",
        Lab02.TrialsId => "m",
        Lab02.ProbabilityId => "p",
        Lab02.CauchyLocationId => "x₀",
        Lab02.CauchyScaleId => "γ",
        Lab02.ObservationsId => "n",
        Lab02.SequencesId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string XAxisLog => "Логарифмічна";

    /// <inheritdoc />
    public override string XAxisLinear => "Лінійна";

    /// <inheritdoc />
    public override string XAxisName(Lab02XAxis axis) => axis switch
    {
        Lab02XAxis.Log => XAxisLog,
        Lab02XAxis.Linear => XAxisLinear,
        _ => throw Unknown(nameof(axis), axis),
    };

    /// <inheritdoc />
    public override string BandUnavailable => "Смуги немає: розподіл Коші не має скінченного середнього.";

    /// <inheritdoc />
    public override string WorkWarning(long observations, long sequences)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(sequences);
        var total = observations * sequences;
        return $"n × M = {NumberFormat.Prose.WorkTotal(total)} {(total < 1_000_000 ? ValuesWord(total) : "значень")}";
    }

    /// <inheritdoc />
    public override string ErrorAllZero => "Усі похибки дорівнюють 0: у логарифмічній шкалі нічого показувати.";

    /// <inheritdoc />
    public override string TooFewObservations => "Потрібно щонайменше 2 спостереження, щоб показати тенденцію.";

    /// <inheritdoc />
    public override string LegendHighlight => "Послідовність 1";

    /// <inheritdoc />
    public override string LegendOthers => "Інші послідовності";

    /// <inheritdoc />
    public override string LegendBand => "Смуга ≈ 95 % (нормальне наближення)";

    /// <inheritdoc />
    public override string LegendReference => "Типова похибка σ/√k";

    /// <inheritdoc />
    public override string Observations => "Спостереження";

    /// <inheritdoc />
    public override string ObservationsTooltip => "Скільки спостережень із n уже взято в кожній послідовності.";

    /// <inheritdoc />
    public override string RunningMean => "Поточне середнє x̄ₖ";

    /// <inheritdoc />
    public override string RunningMeanTooltip => "Середнє перших k значень послідовності 1.";

    /// <inheritdoc />
    public override string Mean => "Середнє E[X]";

    /// <inheritdoc />
    public override string MeanTooltip => "Середнє, яке передбачає розподіл, - довгострокове середнє.";

    /// <inheritdoc />
    public override string Error => "Похибка |x̄ₖ − E[X]|";

    /// <inheritdoc />
    public override string ErrorTooltip => "Наскільки поточне середнє послідовності 1 віддалене від E[X].";

    /// <inheritdoc />
    public override string StandardError => "Стандартна похибка σ/√k";

    /// <inheritdoc />
    public override string StandardErrorTooltip => "Типова похибка середнього k значень: σ, поділене на √k.";

    /// <inheritdoc />
    public override string InsideBand => "У смузі";

    /// <inheritdoc />
    public override string InsideBandTooltip =>
        "Частка послідовностей, чиє поточне середнє за цього k лежить у смузі, включно з її межами.";

    /// <inheritdoc />
    public override string ObservationsProgress(long k, long n) => NumberFormat.Progress(k, n) + " " + ObservationsWord(n);

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab02Snapshot snapshot, long observations)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $"{ObservationsProgress(snapshot.Progress, observations)}. "
            + $"{RunningMean} {Announced(Lab02Readout.RunningMean, snapshot)}, {Mean} {Announced(Lab02Readout.Mean, snapshot)}. "
            + $"{Error} {Announced(Lab02Readout.Error, snapshot)}, {StandardError} {Announced(Lab02Readout.StandardError, snapshot)}. "
            + $"{InsideBand} {Announced(Lab02Readout.InsideBandShare, snapshot)}.";
    }

    /// <inheritdoc />
    public override string RunningMeansAxisX => "Спостереження k";

    /// <inheritdoc />
    public override string RunningMeansAxisY => "Поточне середнє x̄ₖ";

    /// <inheritdoc />
    public override string ErrorAxisX => "Спостереження k";

    /// <inheritdoc />
    public override string ErrorAxisY => "Похибка |x̄ₖ − E[X]|";

    /// <inheritdoc />
    public override string RunningMeansChartLabel => "Поточні середні послідовностей";

    /// <inheritdoc />
    public override string ErrorChartLabel => "Похибки поточних середніх у подвійній логарифмічній шкалі";

    /// <inheritdoc />
    public override string StageChartsLabel =>
        RunningMeansChartLabel + ", а нижче - " + char.ToLowerInvariant(ErrorChartLabel[0]) + ErrorChartLabel[1..];

    /// <inheritdoc />
    public override string ChartSummary(
        Lab02Distribution distribution, long k, long n, int sequences, bool showBand, double sigma, Lab02ErrorMessage errorMessage)
    {
        // "Поточні середні" of the sequences: the genitive, singular after a count ending in 1 (not 11).
        var paths = $"{NumberFormat.Prose.Integer(sequences)} "
            + (sequences % 10 == 1 && sequences % 100 != 11 ? "послідовності" : "послідовностей");
        var cauchy = distribution == Lab02Distribution.Cauchy;
        var tooFew = n == 1 && !cauchy;
        var band = showBand && sigma > 0;
        var allZero = !cauchy && !tooFew && k > 0 && errorMessage == Lab02ErrorMessage.AllZero;
        var theory = cauchy
            ? "без лінії середнього і без смуги, бо розподіл Коші не має скінченного середнього"
            : tooFew
                ? band
                    ? "середнє E[X] - пунктирною лінією, яку при k = 1 перетинає смуга ≈ 95 %, накреслена вертикальною рискою"
                    : "середнє E[X] - пунктирною лінією"
                : band
                    ? "середнє E[X] - пунктирною лінією всередині затіненої смуги ≈ 95 %"
                    : "середнє E[X] - пунктирною лінією";
        var errors = cauchy
            ? "похибок немає, бо немає середнього, від якого їх відраховувати"
            : tooFew
                ? "графік похибок порожній: щоб показати тенденцію, потрібно щонайменше 2 спостереження"
                : allZero
                    ? sigma > 0
                        ? "поки що всі похибки дорівнюють 0, чого логарифмічна шкала показати не може, тож накреслено лише типову похибку σ/√k"
                        : "графік похибок порожній: усі похибки дорівнюють 0, тож у логарифмічній шкалі нічого показувати"
                    : "похибка кожної послідовності в подвійній логарифмічній шкалі поруч із типовою похибкою σ/√k";
        return $"Поточні середні {paths} за {NumberFormat.Prose.Progress(k, n)} {ObservationsWord(n)} "
            + $"з розподілу «{DistributionName(distribution)}»: послідовність 1 виділено, {theory}; нижче - {errors}.";
    }

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} спостережень";

    // "спостереження" after a count ending in 1-4 (not 11-14), "спостережень" otherwise.
    private static string ObservationsWord(long count) =>
        count % 10 is >= 1 and <= 4 && count % 100 is < 11 or > 14 ? "спостереження" : "спостережень";

    // "значення" after a count ending in 1-4 (not 11-14), "значень" otherwise.
    private static string ValuesWord(long count) =>
        count % 10 is >= 1 and <= 4 && count % 100 is < 11 or > 14 ? "значення" : "значень";

    private string Announced(Lab02Readout readout, Lab02Snapshot snapshot) =>
        Lab02ReadoutRoll.TargetOf(readout, snapshot) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
