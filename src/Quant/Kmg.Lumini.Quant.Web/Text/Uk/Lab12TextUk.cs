using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB12's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols, units and numbers stay as in English. A count agrees with its noun; a
/// canvas template, which the stage module fills with any count, uses a form that needs no
/// agreement or the genitive plural, and the matching method picks the form for its count.
/// </summary>
public sealed class Lab12TextUk : Lab12Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Оцініть цілу серію опціонів кол одним швидким перетворенням Фур’є, порівняйте результат із формулою "
        + "Блека–Шоулза і методом Монте-Карло та подивіться, як сітка, демпфування і квадратура визначають його "
        + "точність.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "У 1990-ті роки багато моделей уже вийшли за межі моделі Блека–Шоулза: стохастична волатильність Стівена "
        + "Гестона (Steven Heston) 1993 року, дисперсійно-гамма процес Діліпа Мадана (Dilip Madan) та його "
        + "співавторів, моделі зі стрибками. Більшість із них не мала ціни опціону в замкненому вигляді, але для "
        + "кожної була точно відома характеристична функція логарифма ціни - перетворення Фур’є її розподілу. Гестон "
        + "оцінював опціони за допомогою чисельних інтегралів Фур’є, по одному на кожну ціну виконання, а це повільно, коли "
        + "модель калібрують за сотнями котирувань.",
        "Пітер Карр (Peter Carr) і Діліп Мадан у Journal of Computational Finance 1999 року оцінили одразу цілу серію "
        + "цін виконання. Ціна опціону кол як функція логарифма ціни виконання k не згасає, коли ціна виконання зменшується, тож вони "
        + "помножили її на демпфувальний множник e^{ak}; демпфована ціна має перетворення Фур’є в замкненому вигляді, "
        + "і одне швидке перетворення Фур’є довжини N - алгоритм Кулі (Cooley) і Тьюкі (Tukey) 1965 року - повертає "
        + "його до цін при N цінах виконання приблизно за N log N кроків.",
        "Метод зробив ціноутворення через перетворення Фур’є звичайним інструментом калібрування таких моделей за "
        + "ринковими цінами, а подальші праці його вдосконалили, серед них метод COS Фан Фан (Fang Fang) і Корнеліса "
        + "Остерлі (Cornelis Oosterlee) 2008 року. Його параметри й досі мають значення: демпфування a має тримати "
        + "перетворення скінченним, а сітка пов’язує крок цін виконання з кроком інтегрування, тож подрібнення одного "
        + "робить грубішим інше. Лабораторія застосовує метод у моделі Блека–Шоулза, де точна ціна відома, тож видно, "
        + "як змінюється його похибка зі зміною N і демпфування a.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Великий графік оцінює європейські опціони кол на діапазоні цін виконання трьома способами в одній моделі: "
        + "формулою Блека–Шоулза (пунктир), сіткою цін виконання FFT (точки) і методом Монте-Карло при семи цінах виконання (ромби "
        + "з інтервалами 95 %). Під ним - похибка кожного методу відносно формули в логарифмічній шкалі та функція, яку "
        + "FFT інтегрує для однієї ціни виконання, з точкою, де сітка її обрізає.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "За ризик-нейтральною мірою Q ціна опціону кол - це дисконтоване математичне сподівання. Карр (Carr) і Мадан "
        + "(Madan) записують її як інтеграл за частотами v від характеристичної функції φ, демпфованої параметром "
        + "a > 0, щоб інтеграл існував, і обчислюють цей інтеграл на рівномірній сітці з N частот v_j = jη. FFT "
        + "обчислює суму одразу для N логарифмів цін виконання з кроком λ = 2π/(Nη): дрібніший крок за частотою розсуває "
        + "ціни виконання далі одну від одної, а більше N водночас зменшує їхній крок і продовжує інтеграл далі.";

    /// <inheritdoc />
    public override string TheoryMomentCondition =>
        "Демпфування потребує a > 0 і E_Q[S_T^{a+1}] < ∞: демпфована ціна має лишатися інтегровною. За геометричного "
        + "броунівського руху всі моменти скінченні, тож підходить будь-яке a > 0; для моделей із важкими хвостами ця "
        + "умова обмежує a.";

    /// <inheritdoc />
    public override string TheoryAccuracy =>
        "Похибку визначають чотири чинники. Крок за частотою η: якщо він завеликий, підінтегральну функцію беруть у "
        + "надто рідких точках. Усічення Nη: якщо воно замале, інтеграл обривається, перш ніж підінтегральна функція "
        + "встигне згаснути. Демпфування a: якщо воно замале, підінтегральна функція має високий вузький пік у v = 0, "
        + "який сітка відтворює погано; якщо завелике, множник e^{−ak} підсилює похибки округлення. Квадратурна "
        + "формула: оскільки підінтегральна функція гладка й симетрична відносно v = 0, проста формула трапецій тут "
        + "уже дуже точна, а формула Сімпсона не краща. Між цінами виконання сітки ціну інтерполюють, і це додає власну "
        + "похибку.";

    /// <inheritdoc />
    public override string TheoryOneMethod =>
        "FFT - це спосіб обчислити ціни для заданої моделі, а не інша модель: зі згущенням сітки її ціни збігаються до "
        + "формули Блека–Шоулза, і ціни Монте-Карло теж збігаються, з похибкою, що спадає як 1/√(кількість "
        + "траєкторій).";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMomentCondition, TheoryAccuracy, TheoryOneMethod];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Час вимірюється в цьому браузері на цьому пристрої; він змінюється від запуску до запуску і не обіцяє жодної "
            + "переваги у швидкості.",
        "Малюється щонайбільше 241 ціна виконання сітки; показники похибки враховують усі ціни виконання сітки у вікні.",
        "Похибки, менші за 10⁻¹², показано як < 10⁻¹² і намальовано на нижній межі графіка: за такої величини це "
            + "округлення, а не похибка методу.",
        "Монте-Карло - єдина частина, що залежить від зерна.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "standard" => "Стандартний (σ = 20 %, T = 1)",
        "short-dated" => "Короткий строк (T = 0.05)",
        "long-dated" => "Довгий строк (T = 3)",
        "high-volatility" => "Висока волатильність (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-coarse-grid" => "Замало цін виконання",
        "try-coarse-frequency" => "Завеликий крок за частотою",
        "try-weak-damping" => "Замале демпфування",
        "try-trapezoid" => "Тут виграє простіша формула",
        "try-linear" => "Лінійна інтерполяція",
        "try-few-paths" => "Мало траєкторій Монте-Карло",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-coarse-grid" =>
            "За N = 64 ціни виконання сітки в зоні «при грошах» розташовані приблизно через 50: ціни у вузлах ще близькі, "
            + "але інтерпольовані ціни між ними відхиляються приблизно на 1.",
        "try-coarse-frequency" =>
            "За η = 1 підінтегральну функцію беруть у надто рідких точках: ціна в кожному вузлі відхиляється "
            + "приблизно на 0.3. Стежте за точками на підінтегральній функції.",
        "try-weak-damping" =>
            "За a = 0.1 демпфована підінтегральна функція має високий вузький пік у v = 0, за яким частотна сітка не "
            + "встигає, і похибки у вузлах зростають приблизно до 1.",
        "try-trapezoid" =>
            "Перемкніться на формулу трапецій: похибки у вузлах спадають приблизно з 2 × 10⁻⁷ до менше ніж 10⁻¹². "
            + "Ваги Сімпсона домішують суму за кожною другою частотою, а вона бере підінтегральну функцію вдвічі "
            + "рідше.",
        "try-linear" =>
            "Ціни у вузлах не змінюються, але прямі між ними відхиляються від кривої аж приблизно на 7 × 10⁻⁴.",
        "try-few-paths" =>
            "З 1" + Nbsp + "000 траєкторій інтервали Монте-Карло приблизно в сім разів ширші, ніж з 50" + Nbsp
            + "000.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "Спот-ціна S₀",
        Lab12.RateId => "Процентна ставка r (%)",
        Lab12.VolatilityId => "Волатильність σ (%)",
        Lab12.MaturityId => "Строк до погашення T (роки)",
        Lab12.GridExponentId => "Розмір сітки N",
        Lab12.FrequencyStepId => "Крок за частотою η",
        Lab12.DampingId => "Демпфування a",
        Lab12.QuadratureId => "Квадратура",
        Lab12.InterpolationId => "Інтерполяція",
        Lab12.PathsId => "Траєкторії Монте-Карло",
        Lab12.IntegrandStrikeId => "Ціна виконання для підінтегральної функції K* (× S₀)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "S₀",
        Lab12.RateId => "r",
        Lab12.VolatilityId => "σ",
        Lab12.MaturityId => "T",
        Lab12.GridExponentId => "N",
        Lab12.FrequencyStepId => "η",
        Lab12.DampingId => "a",
        Lab12.IntegrandStrikeId => "K*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string QuadratureLabel(Lab12Quadrature quadrature) => quadrature switch
    {
        Lab12Quadrature.Simpson => "Формула Сімпсона",
        Lab12Quadrature.Trapezoid => "Формула трапецій",
        _ => throw Unknown(nameof(quadrature), quadrature),
    };

    /// <inheritdoc />
    public override string InterpolationLabel(Lab12Interpolation interpolation) => interpolation switch
    {
        Lab12Interpolation.Cubic => "Кубічна",
        Lab12Interpolation.Linear => "Лінійна",
        _ => throw Unknown(nameof(interpolation), interpolation),
    };

    /// <inheritdoc />
    public override string IntegrandStrikePrice(double strike) => "= " + Plain(strike);

    /// <inheritdoc />
    public override string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);

        // From 1 000 000 the total is in millions ("1.0 M"): the noun follows "M" in the genitive plural.
        var noun = paths >= 1_000_000 ? "траєкторій" : Agree(paths, "траєкторія", "траєкторії", "траєкторій");
        return $"{NumberFormat.Prose.WorkTotal(paths)} {noun} Монте-Карло";
    }

    /// <inheritdoc />
    public override string GridWarning(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return $"N = {NumberFormat.Prose.Integer(gridSize)} {Agree(gridSize, "точка", "точки", "точок")} сітки";
    }

    /// <inheritdoc />
    public override string GridSizeMessage =>
        $"N має бути степенем двійки від {Plain(Lab12Controls.GridSizeLadder[0])} до "
        + $"{Plain(Lab12Controls.GridSizeLadder[^1])}.";

    /// <inheritdoc />
    public override string MaxNodeError => "Макс. похибка при цінах виконання сітки";

    /// <inheritdoc />
    public override string MaxNodeErrorStrikes(long strikes) =>
        $"{NumberFormat.Integer(strikes)} {Agree(strikes, "ціна виконання", "ціни виконання", "цін виконання")} у 0.7–1.4 × S₀";

    /// <inheritdoc />
    public override string MaxNodeErrorTooltip => "Найбільше значення |FFT − формула| при цінах виконання сітки у вікні точності.";

    /// <inheritdoc />
    public override string MaxInterpolatedError => "Макс. похибка після інтерполяції";

    /// <inheritdoc />
    public override string MaxInterpolatedErrorTooltip =>
        "Найбільше значення |інтерпольована FFT − формула| при 141 ціні виконання у вікні.";

    /// <inheritdoc />
    public override string AtKStarTemplate => "При K* = {0}";

    /// <inheritdoc />
    public override string AtKStar(double strike) =>
        string.Format(CultureInfo.InvariantCulture, AtKStarTemplate, Plain(strike));

    /// <inheritdoc />
    public override string Formula => "Формула";

    /// <inheritdoc />
    public override string FftInterpolated => "FFT (інтерпольована)";

    /// <inheritdoc />
    public override string Difference => "Різниця";

    /// <inheritdoc />
    public override string MonteCarloAtMoney => "Монте-Карло при K = S₀";

    /// <inheritdoc />
    public override string MonteCarloValue(string price, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(price);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"{price} ± {halfWidth}";
    }

    /// <inheritdoc />
    public override string MonteCarloAtMoneyTooltip =>
        "Середня дисконтована виплата за всіма траєкторіями з півшириною інтервалу 95 %.";

    /// <inheritdoc />
    public override string FormulaPerStrike => "Формула, на одну ціну виконання";

    /// <inheritdoc />
    public override string FftWholeStripTemplate => "FFT, уся серія (цін виконання: {0})";

    /// <inheritdoc />
    public override string FftWholeStrip(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return string.Format(CultureInfo.InvariantCulture, FftWholeStripTemplate, NumberFormat.Integer(gridSize));
    }

    /// <inheritdoc />
    public override string FftPerStrike => "FFT, на одну ціну виконання";

    /// <inheritdoc />
    public override string MonteCarloPerStrike => "Монте-Карло, на одну ціну виконання";

    /// <inheritdoc />
    public override string MonteCarloPerStrikeTooltip =>
        "Час на генерування траєкторій і усереднення виплат при семи цінах виконання, поділений на сім; виміряно на цьому "
        + "пристрої.";

    /// <inheritdoc />
    public override string TimingsNote => "Виміряно на цьому пристрої; перевага у швидкості не гарантується.";

    /// <inheritdoc />
    public override string Nanoseconds => "ns";

    /// <inheritdoc />
    public override string Microseconds => "µs";

    /// <inheritdoc />
    public override string Milliseconds => "ms";

    /// <inheritdoc />
    public override string Seconds => "s";

    /// <inheritdoc />
    public override string NanosecondsSpoken => "наносекунди";

    /// <inheritdoc />
    public override string MicrosecondsSpoken => "мікросекунди";

    /// <inheritdoc />
    public override string MillisecondsSpoken => "мілісекунди";

    /// <inheritdoc />
    public override string SecondsSpoken => "секунди";

    /// <inheritdoc />
    public override string TimingValue(double nanoseconds)
    {
        var (number, unit, _) = ScaledTiming(nanoseconds);
        return number + " " + unit;
    }

    /// <inheritdoc />
    public override string TimingValueSpoken(double nanoseconds)
    {
        var (number, _, spoken) = ScaledTiming(nanoseconds);
        return number + " " + SpokenUnit(number, spoken);
    }

    /// <inheritdoc />
    public override string NeedsOnePath => "Потрібна щонайменше 1 траєкторія.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Потрібні щонайменше 2 траєкторії.";

    /// <inheritdoc />
    public override string NonFiniteGridPriceReason => "Ціна сітки поблизу цієї ціни виконання не є скінченною.";

    /// <inheritdoc />
    public override string TimingSettleReason => "Буде виміряно, коли вигляд усталиться.";

    /// <inheritdoc />
    public override string TimingBrowserReason => "Вимірюється у вашому браузері.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NonFiniteGridPrice => NonFiniteGridPriceReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string GridFactGridSize => "Розмір сітки N";

    /// <inheritdoc />
    public override string GridFactFrequencyStep => "Крок за частотою η";

    /// <inheritdoc />
    public override string GridFactStrikeSpacing => "Крок цін виконання λ = Δk";

    /// <inheritdoc />
    public override string GridFactStrikeSpacingNote => "у логарифмі ціни виконання";

    /// <inheritdoc />
    public override string GridFactStrikeGap => "Відстань між цінами виконання «при грошах»";

    /// <inheritdoc />
    public override string GridFactStrikeRange => "Діапазон цін виконання";

    /// <inheritdoc />
    public override string StrikeRange(string low, string high)
    {
        ArgumentNullException.ThrowIfNull(low);
        ArgumentNullException.ThrowIfNull(high);
        return $"від {low} до {high}";
    }

    /// <inheritdoc />
    public override string GridFactTruncation => "Усічення Nη";

    /// <inheritdoc />
    public override string GridFactWindowStrikes => "Ціни виконання сітки в 0.5–2 × S₀";

    /// <inheritdoc />
    public override string GridFactQuadrature => "Квадратура";

    /// <inheritdoc />
    public override string GridFactInterpolation => "Інтерполяція";

    /// <inheritdoc />
    public override string StripMaxNodeError => "Макс. похибка у вузлах";

    /// <inheritdoc />
    public override string StripKStar => "При K*: FFT | формула";

    /// <inheritdoc />
    public override string StripMonteCarlo => "МК при S₀ | формула";

    /// <inheritdoc />
    public override string SharedModelLine(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "Ціна європейського опціону кол · геометричний броунівський рух, без дивідендів · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(Lab12.RateId, parameters.Rate)} % · "
            + $"σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % · "
            + $"T = {Plain(parameters.Maturity)} {Years(parameters.Maturity)}";
    }

    /// <inheritdoc />
    public override string PriceAxisX => "Ціна виконання K";

    /// <inheritdoc />
    public override string PriceAxisY => "Ціна опціону кол";

    /// <inheritdoc />
    public override string NodeSubsetCaptionTemplate => "Показано {0} з {1} вузлів сітки";

    /// <inheritdoc />
    public override string NodeSubsetCaption(long drawn, long count) => Fill(NodeSubsetCaptionTemplate, drawn, count);

    /// <inheritdoc />
    public override string OffChartCaptionTemplate => "{0} вузлів поза графіком";

    /// <inheritdoc />
    public override string OffChartCaptionOne => "1 вузол поза графіком";

    /// <inheritdoc />
    public override string OffChartCaption(long count) => count switch
    {
        1 => OffChartCaptionOne,
        _ when IsFew(count) => Fill("{0} вузли поза графіком", count),
        _ when count % 10 == 1 && count % 100 != 11 => Fill("{0} вузол поза графіком", count),
        _ => Fill(OffChartCaptionTemplate, count),
    };

    /// <inheritdoc />
    public override string ErrorHeading => "Похибка відносно аналітичної ціни";

    /// <inheritdoc />
    public override string ErrorAxisX => PriceAxisX;

    /// <inheritdoc />
    public override string ErrorAxisY => "Абсолютна похибка";

    /// <inheritdoc />
    public override string AccuracyWindowLabel => "вікно точності";

    /// <inheritdoc />
    public override string FloorCaptionTemplate => "{0} похибок сітки нижче 10⁻¹² показано на рівні 10⁻¹²";

    /// <inheritdoc />
    public override string FloorCaptionOne => "1 похибку сітки нижче 10⁻¹² показано на рівні 10⁻¹²";

    /// <inheritdoc />
    public override string? FloorCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => FloorCaptionOne,
            _ when IsFew(count) => Fill("{0} похибки сітки нижче 10⁻¹² показано на рівні 10⁻¹²", count),
            _ when count % 10 == 1 && count % 100 != 11 => Fill("{0} похибку сітки нижче 10⁻¹² показано на рівні 10⁻¹²", count),
            _ => Fill(FloorCaptionTemplate, count),
        };
    }

    /// <inheritdoc />
    public override string IntegrandHeadingTemplate => "Підінтегральна функція при K* = {0}";

    /// <inheritdoc />
    public override string IntegrandHeading(double strike) =>
        string.Format(CultureInfo.InvariantCulture, IntegrandHeadingTemplate, Plain(strike));

    /// <inheritdoc />
    public override string IntegrandAxisX => "Частота v";

    /// <inheritdoc />
    public override string TruncationBeyond(double truncation) =>
        string.Format(CultureInfo.InvariantCulture, TruncationBeyondTemplate, Plain(truncation));

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Ціни опціону кол залежно від ціни виконання: формула, сітка FFT і Монте-Карло";

    /// <inheritdoc />
    public override string ErrorChartLabel => "Абсолютні похибки відносно формули в логарифмічній шкалі";

    /// <inheritdoc />
    public override string IntegrandChartLabel =>
        "Підінтегральна функція формули ціноутворення через перетворення Фур’є при обраній ціні виконання";

    /// <inheritdoc />
    public override string CanvasLabel => "Графіки ціноутворення через перетворення Фур’є";

    /// <inheritdoc />
    public override string Summary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Монте-Карло з {NumberFormat.Prose.Integer(parameters.Paths)} {PathsWith(parameters.Paths)} при семи "
            + $"цінах виконання. Найбільша похибка FFT при цінах виконання сітки у вікні точності - {largestError}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Монте-Карло з {NumberFormat.Prose.Integer(parameters.Paths)} {PathsWith(parameters.Paths)} при семи "
            + "цінах виконання обчислюється у вашому браузері; тим часом показано формулу і FFT. Найбільша похибка FFT при "
            + $"цінах виконання сітки у вікні точності - {largestError}.";
    }

    /// <inheritdoc />
    public override string Announcement(
        string largestError, double strike, string fft, string formula, string monteCarlo, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(fft);
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(monteCarlo);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"Максимальна похибка при цінах виконання сітки: {largestError}. При K* = {Plain(strike)}: FFT {fft}, формула "
            + $"{formula}. Монте-Карло при S₀: {monteCarlo} ± {halfWidth}.";
    }

    /// <inheritdoc />
    public override string LegendPricesGroup => "Ціни";

    /// <inheritdoc />
    public override string LegendFormula => "Формула Блека–Шоулза (пунктир)";

    /// <inheritdoc />
    public override string LegendNodes => "Ціни виконання сітки FFT (точки)";

    /// <inheritdoc />
    public override string LegendMonteCarlo => "Монте-Карло ± 1.96 SE (ромби)";

    /// <inheritdoc />
    public override string LegendKStar => "K* (пунктирна лінія)";

    /// <inheritdoc />
    public override string LegendErrorGroup => "Похибка";

    /// <inheritdoc />
    public override string LegendNodeErrors => "FFT при цінах виконання сітки (точки)";

    /// <inheritdoc />
    public override string LegendInterpolatedError => "Інтерпольована FFT (лінія)";

    /// <inheritdoc />
    public override string LegendMonteCarloStandardError => "Стандартна похибка Монте-Карло (ромби)";

    /// <inheritdoc />
    public override string LegendAccuracyWindow => "Вікно точності (затінене)";

    /// <inheritdoc />
    public override string LegendIntegrandGroup => "Підінтегральна функція";

    /// <inheritdoc />
    public override string LegendIntegrand => "Re[e^{−ivk} ψ(v)] (пунктир)";

    /// <inheritdoc />
    public override string LegendGridFrequencies => "Частоти сітки (точки)";

    /// <inheritdoc />
    public override string LegendTruncation => "Усічення N·η (лінія)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // Whether a count takes the "few" form: ends in 2-4, not in 12-14.
    private static bool IsFew(long count) => count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14;

    // The noun's form after a whole count: one (1, 21, ...), few (2-4, 22-24, ...) or many.
    private static string Agree(long count, string one, string few, string many) =>
        count % 10 == 1 && count % 100 != 11 ? one : IsFew(count) ? few : many;

    // "з N траєкторією / траєкторіями": the instrumental after "з".
    private static string PathsWith(long count) =>
        count % 10 == 1 && count % 100 != 11 ? "траєкторією" : "траєкторіями";

    // "рік", "роки", "років" after a whole number of years; "року" after a fraction.
    private static string Years(double maturity) =>
        maturity != Math.Floor(maturity) ? "року" : Agree((long)maturity, "рік", "роки", "років");

    // A spoken unit after its number: the genitive singular (the property's form) after a fraction,
    // else agreeing with the whole number: "1.23 мікросекунди", "123 наносекунди", "457 мікросекунд".
    private string SpokenUnit(string number, string spoken)
    {
        if (number.Contains('.', StringComparison.Ordinal)
            || !long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var whole))
        {
            return spoken;
        }

        var stem = spoken[..^1];
        return Agree(whole, stem + "а", spoken, stem);
    }

    // The units from the largest down: nanoseconds per unit, the unit, the unit as it is read.
    private (double Scale, string Unit, string Spoken)[] TimingUnits() =>
    [
        (1e9, Seconds, SecondsSpoken),
        (1e6, Milliseconds, MillisecondsSpoken),
        (1e3, Microseconds, MicrosecondsSpoken),
        (1, Nanoseconds, NanosecondsSpoken),
    ];

    // The number of a timing in its unit, the unit and its word, as English's.
    private (string Number, string Unit, string Spoken) ScaledTiming(double nanoseconds)
    {
        foreach (var (scale, unit, spoken) in TimingUnits())
        {
            var value = nanoseconds / scale;
            var number = NumberFormat.Real(value, TimingDigits);
            if (value >= 1 || (NumberFormat.TryParse(number, out var rounded) && rounded >= 1))
            {
                return (number, unit, spoken);
            }
        }

        var (_, last, lastSpoken) = TimingUnits()[^1];
        return (NumberFormat.Real(nanoseconds, TimingDigits), last, lastSpoken);
    }

    // The summary up to its Monte Carlo clause.
    private static string SummaryStart(Lab12Parameters parameters, long gridStrikes, long drawnNodes)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(gridStrikes);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnNodes);
        var low = (double)((decimal)Lab12.WindowLow * (decimal)parameters.Spot);
        var high = (double)((decimal)Lab12.WindowHigh * (decimal)parameters.Spot);
        var drawn = gridStrikes > DrawnNodeLimit
            ? $", з них намальовано {NumberFormat.Prose.Integer(drawnNodes)}"
            : string.Empty;
        return $"Ціни опціону кол при цінах виконання від {Plain(low)} до {Plain(high)} за геометричного броунівського руху "
            + $"(ризик-нейтральна міра, Q) з S₀ = {Plain(parameters.Spot)}, "
            + $"r = {Percent(Lab12.RateId, parameters.Rate)} %, σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % "
            + $"і T = {Plain(parameters.Maturity)}: формула Блека–Шоулза, "
            + $"{NumberFormat.Prose.Integer(gridStrikes)} {Agree(gridStrikes, "ціна виконання", "ціни виконання", "цін виконання")} FFT "
            + $"із сітки N = {NumberFormat.Prose.Integer(parameters.GridSize)}{drawn} і ";
    }

    // A rate or volatility stored as a fraction, shown in percent as its control shows it.
    private static string Percent(string parameterId, double fraction) =>
        Plain(Lab12Controls.Spec(parameterId).ToDisplay(fraction));

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
