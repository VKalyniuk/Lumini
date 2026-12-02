using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB15's UI strings in Ukrainian, both tabs (Smile and Paths), written by the recipe with the
/// glossary (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated
/// and the citation kept as published (DEC-445); symbols and numbers stay as in English, and a noun
/// after a count agrees with it. The spot chart's y title is "Ціна S", as on LAB08's and LAB10's
/// price paths; the volatility and variance y titles are "Імпліцитна волатильн." and "Дисп. v" to
/// fit three lines at 320 px (DEC-443).
/// </summary>
public sealed class Lab15TextUk : Lab15Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Дозвольте волатильності рухатися випадково й подивіться, як з’являється усмішка імпліцитної волатильності: "
        + "змінюйте кореляцію, волатильність волатильності та повернення до середнього і дивіться, що кожен параметр "
        + "робить з усмішкою, її строковою структурою та всією поверхнею.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Наприкінці 1980-х років трейдери знали, що формулі Блека–Шоулза (Black–Scholes) чогось бракує. Після краху "
        + "1987 року опціони на ту саму акцію з різними цінами виконання торгувалися за різних імпліцитних "
        + "волатильностей - перекіс, якого одна стала волатильність дати не може. Дозволити волатильності рухатися "
        + "випадково було очевидним виправленням, але попередні моделі або не мали ціни в замкненому вигляді, або "
        + "дозволяли волатильності рухатися незалежно від акції, тож перекосу дати не могли.",
        "Стаття Стівена Гестона (Steven Heston) 1993 року дала модель стохастичної волатильності з формулою ціни. "
        + "Дисперсія йде за процесом квадратного кореня з поверненням до середнього, і її випадкові шоки можуть "
        + "корелювати з шоками акції. Гестон записав ціну опціону кол, як у Блека–Шоулза, - акція, помножена на одну "
        + "ймовірність, мінус дисконтована ціна виконання, помножена на іншу, - знайшов у замкненому вигляді "
        + "характеристичні функції, що стоять за двома ймовірностями, і відновив кожну ймовірність одним чисельним "
        + "інтегралом. Кореляція дала перекіс; волатильність дисперсії - кривину усмішки.",
        "Стаття застосувала той самий метод до опціонів на облігації та на валюту, але найтриваліший слід вона "
        + "залишила в похідних інструментах на акції: модель Гестона стала стандартним першим кроком за межі "
        + "Блека–Шоулза й еталоном для калібрування. Її характеристична функція - також причина, чому прижилося "
        + "ціноутворення через перетворення Фур’є: метод, який Карр (Carr) і Мадан (Madan) шість років потому "
        + "перетворили на FFT, в останній лабораторії цієї групи.",
    ];

    /// <inheritdoc />
    public override string TheoryDynamics =>
        "За ризик-нейтральною мірою акція та її дисперсія рухаються разом: dS = r S dt + √v S dW^S, "
        + "dv = κ(θ − v) dt + ξ √v dW^v, з кореляцією ρ між двома шоками.";

    /// <inheritdoc />
    public override string TheoryParameters =>
        "v₀ - сьогоднішня дисперсія, а θ - довгострокова дисперсія, до якої її притягує зі швидкістю κ; ξ, "
        + "волатильність волатильності, задає, наскільки рухається сама дисперсія.";

    /// <inheritdoc />
    public override string TheorySkewTitle => "ρ задає перекіс.";

    /// <inheritdoc />
    public override string TheorySkew =>
        "При ρ < 0 дисперсія зростає, коли акція падає, тож низькі ціни виконання коштують більше, ніж каже формула "
        + "Блека–Шоулза, і усмішка спадає. При ρ > 0 вона зростає; при ρ = 0 вона симетрична.";

    /// <inheritdoc />
    public override string TheoryCurvatureTitle => "ξ задає кривину.";

    /// <inheritdoc />
    public override string TheoryCurvature =>
        "Більша волатильність волатильності робить обидва хвости розподілу акції важчими й поглиблює усмішку; коли ξ "
        + "наближається до 0, дисперсія йде фіксованою траєкторією, і усмішка вирівнюється за ціною виконання, як у "
        + "Блека–Шоулза.";

    /// <inheritdoc />
    public override string TheoryTermStructureTitle => "κ і θ задають строкову структуру.";

    /// <inheritdoc />
    public override string TheoryTermStructure =>
        "Волатильність при грошах починається біля √v₀ і рухається до √θ; велике κ доводить її туди швидко, а довші "
        + "строки до погашення мають менші усмішки, бо дисперсія встигає усереднитися.";

    /// <inheritdoc />
    public override string TheoryFellerTitle => "Умова Феллера";

    /// <inheritdoc />
    public override string TheoryFeller =>
        "2κθ ≥ ξ² тримає дисперсію подалі від 0. Реалістичні параметри часто її порушують; модель усе одно дає ціни, "
        + "але змодельована дисперсія торкається 0 (вкладка «Траєкторії»).";

    /// <inheritdoc />
    public override string TheoryPricingTitle => "Як обчислюються ціни.";

    /// <inheritdoc />
    public override string TheoryPricing =>
        "Характеристична функція ln S_T відома в замкненому вигляді; один чисельний інтеграл від неї дає кожну ціну "
        + "опціону кол, а обернення формули Блека–Шоулза дає імпліцитну волатильність. Саме цю характеристичну функцію "
        + "обертає FFT Карра–Мадана в LAB12, одразу для цілої серії цін виконання.";

    /// <inheritdoc />
    public override string PriceFormulaNote =>
        "P₁, P₂: імовірності, відновлені з характеристичної функції (Гестон 1993)";

    /// <inheritdoc />
    public override string LewisFormulaLead => "Тут обчислюється одним інтегралом (Льюїс):";

    /// <inheritdoc />
    public override IReadOnlyList<string> WhatYouSee { get; } =
    [
        "Графік усмішки показує імпліцитну волатильність залежно від відношення ціни виконання до спот-ціни для трьох "
        + "строків до погашення: T (суцільна), T/2 (пунктирна) і T/4 (крапкова), кожна з підписом на правому кінці.",
        "Строкова структура показує волатильність при грошах від сьогодні до T, з √θ у вигляді пунктирної лінії.",
        "Поверхня показує імпліцитну волатильність за ціною виконання і строком до погашення; заштрихована комірка має "
        + "надто малу ціну, щоб дати волатильність.",
    ];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Європейські опціони кол на одну акцію без дивідендів і зі сталою процентною ставкою; модель задано лише за "
        + "мірою Q.",
        "Імпліцитна волатильність потребує ціни з часовою вартістю, яку можна точно обчислити: коли опціон поза "
        + "грошима коштує менше за 10⁻⁹ спот-ціни (далеко від грошей на коротких строках), ціна замала для точності "
        + "обчислення (дуже мала дисперсія з великою волатильністю волатильності) або жодна волатильність не відтворює "
        + "її, показник показує —, а комірку поверхні заштриховано (DEC-533).",
        "Порушена умова Феллера не зупиняє ціноутворення: формула справджується в будь-якому разі, і жоден параметр не "
        + "обрізається.",
        "Ціни та імпліцитні волатильності не залежать від зерна.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "equity-skew" => "Перекіс ринку акцій",
        "symmetric-smile" => "Симетрична усмішка",
        "near-black-scholes" => "Майже Блек–Шоулз",
        "rising-term" => "Зростаюча строкова структура",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-flip-skew" => "Переверніть перекіс",
        "try-vol-of-vol" => "Більше волатильності волатильності",
        "try-fast-reversion" => "Швидке повернення до середнього",
        "try-falling-term" => "Спадна строкова структура",
        "try-black-scholes" => "Назад до Блека–Шоулза",
        "try-variance-hits-zero" => "Дисперсія досягає нуля",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-flip-skew" => "Установіть ρ = +0.6: тепер усмішка зростає. ρ задає знак перекосу.",
        "try-vol-of-vol" =>
            "Підніміть ξ до 1.2: усмішка вигинається сильніше, і при ρ = −0.7 найбільше зростають низькі ціни виконання.",
        "try-fast-reversion" =>
            "Установіть κ = 8: строкова структура майже одразу досягає √θ, а довгі усмішки вирівнюються.",
        "try-falling-term" =>
            "Почніть з v₀ = 0.09: волатильність при грошах спадає приблизно з 30 % до 20 %.",
        "try-black-scholes" => "Установіть ξ = 0.01 і ρ = 0: майже пласка усмішка на рівні 20 %.",
        "try-variance-hits-zero" =>
            "Установіть ξ = 1 і κ = 1: умову Феллера порушено (2κθ = 0.08 < ξ² = 1), виділені траєкторії показують, як "
            + "дисперсія торкається 0, а показник частки зростає.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "Спот-ціна S₀",
        Lab15.RateId => "Процентна ставка r",
        Lab15.InitialVarianceId => "Початкова дисперсія v₀",
        Lab15.LongRunVarianceId => "Довгострокова дисперсія θ",
        Lab15.MeanReversionId => "Повернення до середнього κ",
        Lab15.VolOfVolId => "Волатильність волатильності ξ",
        Lab15.CorrelationId => "Кореляція ρ",
        Lab15.MaturityId => "Найдовший строк до погашення T",
        Lab15.TabId => "Вкладка",
        Lab15.CheckMoneynessId => "Контрольна ціна виконання K/S₀",
        Lab15.PathsId => "Траєкторії Монте-Карло",
        Lab15.StepsId => "Кроки на рік",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "S₀",
        Lab15.RateId => "r",
        Lab15.InitialVarianceId => "v₀",
        Lab15.LongRunVarianceId => "θ",
        Lab15.MeanReversionId => "κ",
        Lab15.VolOfVolId => "ξ",
        Lab15.CorrelationId => "ρ",
        Lab15.MaturityId => "T",
        Lab15.CheckMoneynessId => "K/S₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ApproximateVolatility(double variance) => $"≈ {RootPercent(variance)} % волатильн.";

    /// <inheritdoc />
    public override string AtmVolatility => "Імпліцитна волатильність при грошах (T)";

    /// <inheritdoc />
    public override string Skew => "Перекіс при T: IV(0.9 S₀) − IV(1.1 S₀)";

    /// <inheritdoc />
    public override string SkewUnit => "в. п.";

    /// <inheritdoc />
    public override string FellerComparisonTemplate => "2κθ = {0} проти ξ² = {1}";

    /// <inheritdoc />
    public override string FellerComparison(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return string.Format(CultureInfo.InvariantCulture, FellerComparisonTemplate, left, right);
    }

    /// <inheritdoc />
    public override string FellerHolds => "Умова Феллера виконується";

    /// <inheritdoc />
    public override string FellerViolated => "Умову Феллера порушено: дисперсія може досягти 0";

    /// <inheritdoc />
    public override string NoImpliedVolatilityReason => "Для цієї ціни немає імпліцитної волатильності.";

    /// <inheritdoc />
    public override string NoData => "Для цих параметрів немає імпліцитної волатильності.";

    /// <inheritdoc />
    public override string NeedsOnePath => "Потрібна щонайменше 1 траєкторія.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Потрібні щонайменше 2 траєкторії.";

    /// <inheritdoc />
    public override string PayoffsNoSpread =>
        "Дисконтовані виплати не мають розкиду: кожна траєкторія виплачує те саме.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoImpliedVolatility => NoImpliedVolatilityReason,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string SharedModelLine(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "Ціни європейських опціонів кол · модель Гестона за мірою Q, без дивідендів · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(parameters.Rate)} % · "
            + $"v₀ = {Plain(parameters.InitialVariance)} · θ = {Plain(parameters.LongRunVariance)} · "
            + $"κ = {Plain(parameters.MeanReversion)} · ξ = {Plain(parameters.VolOfVol)} · "
            + $"ρ = {Plain(parameters.Correlation)} · "
            + $"T = {Plain(parameters.Maturity)} {Years(parameters.Maturity)}";
    }

    /// <inheritdoc />
    public override string StrikeAxisX => "Ціна виконання / спот (K/S₀)";

    /// <inheritdoc />
    public override string VolatilityAxisY => "Імпліцитна волатильн.";

    /// <inheritdoc />
    public override string MaturityAxis => "Строк до погашення T (роки)";

    /// <inheritdoc />
    public override string TermHeading => "Волатильність при грошах за строком до погашення";

    /// <inheritdoc />
    public override string SurfaceHeading => "Поверхня імпліцитної волатильності";

    /// <inheritdoc />
    public override string AtmLabel => "при грошах";

    /// <inheritdoc />
    public override string MaturityLabelTemplate => "T = {0}";

    /// <inheritdoc />
    public override string MaturityLabel(double maturity) =>
        string.Format(CultureInfo.InvariantCulture, MaturityLabelTemplate, Plain(maturity));

    /// <inheritdoc />
    public override string RootThetaLabel => "√θ довгостроково";

    /// <inheritdoc />
    public override string RootV0Label => "√v₀";

    /// <inheritdoc />
    public override string UndefinedCaptionTemplate => "Комірок без імпліцитної волатильності: {0}";

    /// <inheritdoc />
    public override string UndefinedCaptionOne => "1 комірка без імпліцитної волатильності";

    /// <inheritdoc />
    public override string? UndefinedCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => UndefinedCaptionOne,
            _ => string.Format(CultureInfo.InvariantCulture, UndefinedCaptionTemplate, NumberFormat.Prose.Integer(count)),
        };
    }

    /// <inheritdoc />
    public override string SurfaceHeldTagWide => "Поверхня оновиться, коли відпустите";

    /// <inheritdoc />
    public override string SmileHeldTagWide => "Усмішка оновиться, коли відпустите";

    /// <inheritdoc />
    public override string TermHeldTagWide => "Строкова структура оновиться, коли відпустите";

    /// <inheritdoc />
    public override string HeldTagNarrow => "Оновиться, коли відпустите";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Імпліцитна волатильність залежно від ціни виконання для трьох строків до погашення";

    /// <inheritdoc />
    public override string TermChartLabel => "Імпліцитна волатильність при грошах залежно від строку до погашення";

    /// <inheritdoc />
    public override string SurfaceChartLabel =>
        "Теплова карта імпліцитної волатильності за ціною виконання і строком до погашення";

    /// <inheritdoc />
    public override string CanvasLabel => "Усмішка, строкова структура і поверхня імпліцитної волатильності";

    /// <inheritdoc />
    public override string Summary(Lab15Parameters parameters, long undefinedCells)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        var maturity = Plain(parameters.Maturity);
        return "Імпліцитна волатильність залежно від відношення ціни виконання до спот-ціни від 0.7 до 1.4 у моделі "
            + $"Гестона (ризик-нейтральна міра, Q) з S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, "
            + $"v₀ = {Plain(parameters.InitialVariance)}, θ = {Plain(parameters.LongRunVariance)}, "
            + $"κ = {Plain(parameters.MeanReversion)}, ξ = {Plain(parameters.VolOfVol)} і ρ = {Plain(parameters.Correlation)}, "
            + $"на строках до погашення T = {maturity}, {Plain(Fraction(parameters.Maturity, 2))} і "
            + $"{Plain(Fraction(parameters.Maturity, 4))}. Ліворуч - волатильність при грошах за строком до погашення до "
            + $"T = {maturity}, що починається з √v₀ = {RootPercent(parameters.InitialVariance)} % і в довгостроковій "
            + $"перспективі рухається до √θ = {RootPercent(parameters.LongRunVariance)} %. Праворуч - поверхня "
            + "імпліцитної волатильності за ціною виконання і строком до погашення; "
            + $"{NumberFormat.Prose.Integer(undefinedCells)} з {NumberFormat.Prose.Integer(SurfaceCellCount)} комірок "
            + $"{HaveNo(undefinedCells)} імпліцитної волатильності.";
    }

    /// <inheritdoc />
    public override string Announcement(
        double maturity, string? atmVolatility, string? skew, bool fellerHolds, long undefinedCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        return $"При T = {Plain(maturity)} імпліцитна волатильність при грошах {atmVolatility ?? NoImpliedVolatilityReason}, "
            + $"перекіс {skew ?? NoImpliedVolatilityReason}. {FellerLine(fellerHolds)}. "
            + $"{NumberFormat.Prose.Integer(undefinedCells)} з {NumberFormat.Prose.Integer(SurfaceCellCount)} комірок "
            + $"{HaveNo(undefinedCells)} імпліцитної волатильності.";
    }

    /// <inheritdoc />
    public override string LegendSmileGroup => "Усмішка";

    /// <inheritdoc />
    public override string LegendSmileSolidTemplate => "T = {0} (суцільна)";

    /// <inheritdoc />
    public override string LegendSmileDashedTemplate => "T = {0} (пунктирна)";

    /// <inheritdoc />
    public override string LegendSmileDottedTemplate => "T = {0} (крапкова)";

    /// <inheritdoc />
    public override IReadOnlyList<string> LegendSmiles(double maturity) =>
    [
        string.Format(CultureInfo.InvariantCulture, LegendSmileSolidTemplate, Plain(maturity)),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDashedTemplate, Plain(Fraction(maturity, 2))),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDottedTemplate, Plain(Fraction(maturity, 4))),
    ];

    /// <inheritdoc />
    public override string LegendAtTheMoney => "При грошах (пунктирна лінія)";

    /// <inheritdoc />
    public override string LegendSkewPoints => "Точки перекосу при 0.9 і 1.1 (точки)";

    /// <inheritdoc />
    public override string LegendTermGroup => "Строкова структура";

    /// <inheritdoc />
    public override string LegendTermLine => "Волатильність при грошах (лінія)";

    /// <inheritdoc />
    public override string LegendRootTheta => "√θ довгостроково (пунктирна лінія)";

    /// <inheritdoc />
    public override string LegendRootV0 => "√v₀ (точка)";

    /// <inheritdoc />
    public override string LegendSurfaceGroup => "Поверхня";

    /// <inheritdoc />
    public override string LegendColourScale => "Шкала кольорів";

    /// <inheritdoc />
    public override string LegendNoImpliedVolatility => "Немає імпліцитної волатильності (заштриховано)";

    /// <inheritdoc />
    public override string SmileTab => "Усмішка";

    /// <inheritdoc />
    public override string PathsTab => "Траєкторії";

    /// <inheritdoc />
    public override string TabLabel(Lab15Tab tab) => tab switch
    {
        Lab15Tab.Smile => SmileTab,
        Lab15Tab.Paths => PathsTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> PathsWhatYouSee { get; } =
    [
        "Верхній графік показує перші 50 змодельованих траєкторій ціни акції за ризик-нейтральною мірою; траєкторія, "
        + "намальована кольором виділення, мала дисперсію, що десь досягла 0.",
        "Середній графік показує дисперсію тих самих траєкторій, яку притягує до θ (пунктир). Дисперсію ніколи не "
        + "показано нижче 0: моделювання використовує лише її додатну частину. Навіть коли умова Феллера виконується, "
        + "кілька траєкторій можуть торкнутися 0: точний процес цього не зробив би, але крок у часі може проскочити. "
        + "Частка траєкторій, що досягають 0, залежить від кількості кроків на рік і зменшується, коли їх стає більше.",
        "Нижній графік порівнює розподіл ln S_T за всіма траєкторіями з нормальною кривою, яку дала б формула "
        + "Блека–Шоулза з імпліцитною волатильністю при грошах. При ρ < 0 лівий хвіст важчий; при великому ξ - обидва.",
        "Перевірка оцінює один опціон кол з ціною виконання K моделюванням і в напівзамкненому вигляді. Похибка "
        + "моделювання зменшується як 1/√(кількість траєкторій); напівзамкнений вигляд не залежить від зерна.",
    ];

    /// <inheritdoc />
    public override string CheckStrikeTemplate => "K = {0}";

    /// <inheritdoc />
    public override string CheckStrikePrice(double strike) =>
        string.Format(CultureInfo.InvariantCulture, CheckStrikeTemplate, Plain(strike));

    /// <inheritdoc />
    public override string? StepsRungName(int stepsPerYear) => stepsPerYear switch
    {
        12 => "12 · щомісяця",
        52 => "52 · щотижня",
        126 => "126 · кожні 2 дні",
        252 => "252 · щодня",
        504 => "504 · двічі на день",
        _ => null,
    };

    /// <inheritdoc />
    public override string PathsWorkWarning(long paths, long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);
        var total = paths * stepCount;
        return $"{NumberFormat.Prose.WorkTotal(paths)} {Work(paths, "траєкторія", "траєкторії", "траєкторій")} × "
            + $"{NumberFormat.Prose.WorkTotal(stepCount)} {Work(stepCount, "крок", "кроки", "кроків")} = "
            + $"{NumberFormat.Prose.WorkTotal(total)} {Work(total, "крок", "кроки", "кроків")} траєкторій";
    }

    /// <inheritdoc />
    public override string PathsProgress(long k, long n) => NumberFormat.Progress(k, n) + " " + PathsWord(n);

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} траєкторій";

    /// <inheritdoc />
    public override string MonteCarloPrice => "Ціна Монте-Карло при K";

    /// <inheritdoc />
    public override string PlusMinusStandardError => "± SE";

    /// <inheritdoc />
    public override string SemiClosedPrice => "Ціна в напівзамкненому вигляді при K";

    /// <inheritdoc />
    public override string ErrorInStandardErrors => "Похибка у стандартних похибках";

    /// <inheritdoc />
    public override string ZeroShare => "Траєкторії, дисперсія яких досягла 0";

    /// <inheritdoc />
    public override string QuadratureBoundTemplate => "Похибка квадратури не більше {0}";

    /// <inheritdoc />
    public override string QuadratureBound(string bound)
    {
        ArgumentNullException.ThrowIfNull(bound);
        return string.Format(CultureInfo.InvariantCulture, QuadratureBoundTemplate, bound);
    }

    /// <inheritdoc />
    public override string MonteCarloPriceTooltip =>
        "Середня дисконтована виплата опціону кол з ціною виконання K за траєкторіями на цей момент, ± одна "
        + "стандартна похибка.";

    /// <inheritdoc />
    public override string SemiClosedPriceTooltip =>
        "Ціна Гестона для того самого опціону кол, обчислена одним інтегралом; не залежить від зерна.";

    /// <inheritdoc />
    public override string ErrorInStandardErrorsTooltip =>
        "|Монте-Карло − напівзамкнений вигляд|, поділене на стандартну похибку; зазвичай менше за 2.";

    /// <inheritdoc />
    public override string ZeroShareTooltip =>
        "Частка траєкторій на цей момент, змодельована дисперсія яких на якомусь кроці в часі була не більшою за 0.";

    /// <inheritdoc />
    public override string TimeAxisX => "Час t (роки)";

    /// <inheritdoc />
    public override string SpotAxisY => "Ціна S";

    /// <inheritdoc />
    public override string VarianceHeading => "Дисперсія v за мірою Q";

    /// <inheritdoc />
    public override string VarianceAxisY => "Дисп. v";

    /// <inheritdoc />
    public override string ThetaLabel => "θ довгостроково";

    /// <inheritdoc />
    public override string TerminalHeading => "ln S_T порівняно з Блеком–Шоулзом";

    /// <inheritdoc />
    public override string TerminalAxisX => "ln S_T";

    /// <inheritdoc />
    public override string StrikeLabel => "K";

    /// <inheritdoc />
    public override string StrikeBelowLabel => "◂ K";

    /// <inheritdoc />
    public override string StrikeAboveLabel => "K ▸";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) =>
        string.Format(CultureInfo.InvariantCulture, BelowTemplate, NumberFormat.Prose.Integer(below));

    /// <inheritdoc />
    public override string AboveTemplate => "вище {0} ▸";

    /// <inheritdoc />
    public override string Above(long above) =>
        string.Format(CultureInfo.InvariantCulture, AboveTemplate, NumberFormat.Prose.Integer(above));

    /// <inheritdoc />
    public override string PathsChartLabel =>
        "Змодельовані траєкторії ціни акції в часі, перші 50, з виділеними траєкторіями, дисперсія яких досягла 0";

    /// <inheritdoc />
    public override string VarianceChartLabel => "Дисперсія тих самих траєкторій у часі з довгостроковим рівнем θ";

    /// <inheritdoc />
    public override string TerminalChartLabel =>
        "Розподіл ln S_T за всіма траєкторіями порівняно з нормальною кривою Блека–Шоулза з імпліцитною волатильністю "
        + "при грошах, з контрольною ціною виконання K";

    /// <inheritdoc />
    public override string PathsCanvasLabel => "Траєкторії ціни акції в моделі Гестона, їхня дисперсія і розподіл ln S_T";

    /// <inheritdoc />
    public override string PathsSummary(Lab15Parameters parameters, Lab15Snapshot snapshot, long drawnZeroCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnZeroCount);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var k = paths.Prefix;
        var model = ModelList(parameters);
        var theta = Plain(parameters.LongRunVariance);
        var strike = Plain(CheckStrike(parameters));
        var semiClosed = NumberFormat.Prose.Real(paths.CheckPrice);
        if (k < 1)
        {
            return $"Ще жодної з {NumberFormat.Prose.Integer(parameters.Paths)} {OfPaths(parameters.Paths)} у моделі Гестона "
                + $"(ризик-нейтральна міра, Q) з {model}. Показано: довгострокову лінію θ = {theta}, нормальну криву "
                + $"Блека–Шоулза і контрольну ціну виконання K = {strike}; ціна в напівзамкненому вигляді при K дорівнює "
                + $"{semiClosed}.";
        }

        var zero = (long)Math.Round(paths.ZeroVarianceShare.Value * k);
        var below = paths.LogTerminal.Below;
        var above = paths.LogTerminal.Above;
        var volatility = (paths.ReferenceVolatility.Value * 100).ToString("0.0", CultureInfo.InvariantCulture);
        return $"{NumberFormat.Prose.Progress(k, parameters.Paths)} "
            + $"{Agree(parameters.Paths, "змодельована траєкторія", "змодельовані траєкторії", "змодельованих траєкторій")} "
            + $"ціни акції у моделі Гестона (ризик-нейтральна міра, Q) з {model}"
            + (k > Lab15.DrawnPathCount ? $"; намальовано перші {Lab15.DrawnPathCount}" : string.Empty)
            + ". "
            + $"У {NumberFormat.Prose.Integer(zero)} з {NumberFormat.Prose.Integer(k)} {OfPaths(k)} дисперсія досягла 0"
            + (drawnZeroCount > 0 ? $", з намальованих виділено {NumberFormat.Prose.Integer(drawnZeroCount)}" : string.Empty)
            + $". Нижче - дисперсія намальованих траєкторій порівняно з довгостроковим θ = {theta} і розподіл ln S_T за "
            + "всіма траєкторіями порівняно з нормальною кривою Блека–Шоулза з імпліцитною волатильністю при грошах "
            + $"{volatility} %"
            + (below + above > 0
                ? $"; {NumberFormat.Prose.Integer(below)} "
                    + $"{Agree(below, "траєкторія лежить", "траєкторії лежать", "траєкторій лежить")} нижче і "
                    + $"{NumberFormat.Prose.Integer(above)} вище її діапазону"
                : string.Empty)
            + $". При K = {strike} ціна Монте-Карло дорівнює {NumberFormat.Estimate(paths.CheckEstimate)} зі стандартною "
            + $"похибкою {NumberFormat.Estimate(paths.CheckStandardError)}, порівняно з ціною в напівзамкненому вигляді "
            + $"{semiClosed}.";
    }

    /// <inheritdoc />
    public override string PathsAboveLevelSummary(Lab15Parameters parameters, Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var steps = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
        return "Забагато кроків траєкторій, щоб обчислити їх заздалегідь: "
            + $"{NumberFormat.Prose.Integer(parameters.Paths)} {PathsWord(parameters.Paths)} по "
            + $"{NumberFormat.Prose.Integer(steps)} {Agree(steps, "крок", "кроки", "кроків")} обчислюються у вашому "
            + $"браузері. Тим часом показано: довгострокову лінію θ = {Plain(parameters.LongRunVariance)}, нормальну криву "
            + "Блека–Шоулза з імпліцитною волатильністю при грошах, контрольну ціну виконання "
            + $"K = {Plain(CheckStrike(parameters))} та її ціну в напівзамкненому вигляді "
            + $"{NumberFormat.Prose.Real(theory.CheckPrice)}.";
    }

    /// <inheritdoc />
    public override string PathsAnnouncement(Lab15Snapshot snapshot, Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var share = paths.ZeroVarianceShare.IsDefined
            ? NumberFormat.RealSpoken(paths.ZeroVarianceShare.Value * 100, Powers)
            : NumberFormat.Undefined;
        var error = paths.CheckErrorInStandardErrors.IsDefined
            ? $" Похибка {NumberFormat.EstimateSpoken(paths.CheckErrorInStandardErrors, Powers)} у стандартних похибках."
            : string.Empty;
        return $"{NumberFormat.Prose.Progress(paths.Progress, parameters.Paths)} {PathsWord(parameters.Paths)}. Ціна "
            + $"Монте-Карло при K = {Plain(CheckStrike(parameters))} {NumberFormat.EstimateSpoken(paths.CheckEstimate, Powers)}, "
            + $"стандартна похибка {NumberFormat.EstimateSpoken(paths.CheckStandardError, Powers)}. Ціна в напівзамкненому "
            + $"вигляді {NumberFormat.RealSpoken(paths.CheckPrice, Powers)}.{error} Дисперсія досягла 0 на {share} % "
            + $"траєкторій. {FellerLine(snapshot.Theory.FellerHolds)}.";
    }

    /// <inheritdoc />
    public override string LegendSpotGroup => "Траєкторії ціни";

    /// <inheritdoc />
    public override string LegendSimulatedPaths => "Змодельовані траєкторії (перші 50)";

    /// <inheritdoc />
    public override string LegendVarianceReachedZero => "Дисперсія досягла 0";

    /// <inheritdoc />
    public override string LegendVarianceGroup => VarianceHeading;

    /// <inheritdoc />
    public override string LegendVariancePaths => "Дисперсія намальованих траєкторій (лінії)";

    /// <inheritdoc />
    public override string LegendTheta => "θ довгостроково (пунктирна лінія)";

    /// <inheritdoc />
    public override string LegendTerminalGroup => TerminalHeading;

    /// <inheritdoc />
    public override string LegendTerminalBars => "Траєкторії за кожним ln S_T (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendBlackScholesDensity => "Блек–Шоулз з імпліцитною волатильністю при грошах (пунктир)";

    /// <inheritdoc />
    public override string LegendCheckStrike => "Контрольна ціна виконання K (вертикальна лінія)";

    // The model in the Paths summaries: "S₀ = {s0}, r = {r} %, v₀ = {v0}, θ = {theta}, κ = {kappa},
    // ξ = {xi} і ρ = {rho}, на горизонті T = {T} років з {steps} кроками на рік".
    private static string ModelList(Lab15Parameters parameters) =>
        $"S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, v₀ = {Plain(parameters.InitialVariance)}, "
        + $"θ = {Plain(parameters.LongRunVariance)}, κ = {Plain(parameters.MeanReversion)}, ξ = {Plain(parameters.VolOfVol)} "
        + $"і ρ = {Plain(parameters.Correlation)}, на горизонті T = {Plain(parameters.Maturity)} {Years(parameters.Maturity)} з "
        + $"{NumberFormat.Prose.Integer(parameters.StepsPerYear)} {(IsOne(parameters.StepsPerYear) ? "кроком" : "кроками")} на рік";

    // "{n} з 580 комірок не має / не мають": the verb agrees with the count.
    private static string HaveNo(long count) => IsOne(count) ? "не має" : "не мають";

    // "з N траєкторії" after a count ending in 1 (not 11), else "з N траєкторій": the genitive after "з".
    private static string OfPaths(long count) => IsOne(count) ? "траєкторії" : "траєкторій";

    private static string PathsWord(long count) => Agree(count, "траєкторія", "траєкторії", "траєкторій");

    // A noun after a work total: from 1 000 000 the total is in millions ("1.0 M"), and the noun
    // follows "M" in the genitive plural.
    private static string Work(long count, string one, string few, string many) =>
        count >= 1_000_000 ? many : Agree(count, one, few, many);

    // "рік", "роки", "років" after a whole number of years; "року" after a fraction.
    private static string Years(double maturity) =>
        maturity != Math.Floor(maturity) ? "року" : Agree((long)maturity, "рік", "роки", "років");

    private static bool IsOne(long count) => count % 10 == 1 && count % 100 != 11;

    // Whether a count takes the "few" form: ends in 2-4, not in 12-14.
    private static bool IsFew(long count) => count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14;

    // The noun's form after a whole count: one (1, 21, ...), few (2-4, 22-24, ...) or many.
    private static string Agree(long count, string one, string few, string many) =>
        IsOne(count) ? one : IsFew(count) ? few : many;

    // √v · 100 with one decimal: the approximate volatility of a variance, in percent.
    private static string RootPercent(double variance) =>
        (Math.Sqrt(variance) * 100).ToString("0.0", CultureInfo.InvariantCulture);

    // A rate stored as a fraction, shown in percent as its control shows it.
    private static string Percent(double fraction) =>
        Plain(Lab15Controls.Spec(Lab15.RateId).ToDisplay(fraction));

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
