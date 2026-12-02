using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB06's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English. A noun after a count takes the form
/// Ukrainian gives that count.
/// </summary>
public sealed class Lab06TextUk : Lab06Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Простежте крок за кроком за сотнями блукань, побудованих на підкиданнях монети, порівняйте одне блукання з "
        + "натовпом і подивіться, як далеко відходить блукання: його розкид росте як квадратний корінь із кількості "
        + "кроків.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Улітку 1905 року Карл Пірсон (Karl Pearson), який досліджував, як комарі можуть переносити малярію лісом, "
        + "мав з’ясувати, як далеко відходить істота, що рухається навмання. Він поставив це питання читачам Nature "
        + "у короткому листі про задачу випадкового блукання: людина проходить фіксовану відстань, повертає у "
        + "випадковому напрямку, знову проходить ту саму відстань і так далі; яка імовірність того, що після багатьох "
        + "таких кроків вона перебуватиме в межах заданої відстані від місця, звідки вийшла?",
        "Лорд Релей (Lord Rayleigh) відповів у наступному номері, що розв’язав ту саму задачу ще 1880 року для "
        + "звукових хвиль однієї висоти з випадковою фазою: після багатьох кроків відстань від початку розподілена у "
        + "формі дзвона, ширина якого зростає як квадратний корінь із кількості кроків. Пірсон зробив висновок, що на "
        + "відкритій місцевості п’яницю, який ще тримається на ногах, найімовірніше знайти десь неподалік від місця, "
        + "звідки він вирушив.",
        "Випадкове блукання стало однією з центральних моделей теорії ймовірностей. Башельє (Bachelier) застосував "
        + "ту саму ідею до цін п’ятьма роками раніше, Ейнштейн (Einstein) - того ж року до частинок у рідині, а 1921 "
        + "року Дьордь Пойа (George Pólya) довів, що блукач на прямій або на плоскій ґратці напевно повернеться "
        + "додому, тоді як у трьох вимірах може й не повернутися. Лабораторія зсуває кожне блукання на один крок "
        + "угору чи вниз за раз, тож видно, як блукає окреме блукання, тоді як натовп блукань розходиться як "
        + "квадратний корінь із кількості кроків.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна траєкторія - це випадкове блукання: воно починається в 0 і на кожному кроці піднімається на 1 з "
        + "імовірністю p або опускається на 1 інакше. Великий графік крок за кроком малює до 200 блукань - перші 200, "
        + "коли їх більше, - з виділеною траєкторією 1, пунктирною лінією очікуваного положення k(2p − 1) і затіненою "
        + "смугою двох стандартних відхилень навколо неї. Нижче графік положень показує, де перебувають усі M блукань "
        + "на поточному кроці, порівняно з точними біноміальними імовірностями, а графік часу вище нуля показує для "
        + "кожного блукання частку його кроків вище 0. Поруч із графіками кожен показник стоїть біля своєї теорії.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Випадкове блукання додає незалежні кроки +1 і −1. За імовірності кроку вгору p крок має середнє 2p − 1 і "
        + "дисперсію 4p(1 − p), тож після k кроків положення Sₖ має середнє k(2p − 1) і дисперсію 4kp(1 − p). "
        + "Кількість кроків угору серед перших k має біноміальний розподіл Bin(k, p), а Sₖ дорівнює подвоєній цій "
        + "кількості мінус k, тож Sₖ завжди має ту саму парність, що й k.";

    /// <inheritdoc />
    public override string TheorySpread =>
        "Розкид росте як √k, а не як k. При p = 0.5 блукання не має дрейфу, і після 10 000 кроків стандартне "
        + "відхилення його положення дорівнює 100. При p ≠ 0.5 дрейф k(2p − 1) росте як k і зрештою переважає "
        + "розкид: при p = 0.55 очікуване положення після 5 000 кроків дорівнює 500, тоді як смуга сягає лише "
        + "приблизно ±140 навколо нього, тож уся смуга лежить значно вище 0.";

    /// <inheritdoc />
    public override string TheoryCrowd =>
        "Одне блукання проти натовпу. Окреме блукання непередбачуване: після багатьох кроків воно може опинитися "
        + "далеко вище або нижче 0 і може довго залишатися по один бік. Натовп передбачуваний: середнє M блукань "
        + "зазвичай близьке до k(2p − 1), їхня дисперсія - до 4kp(1 − p), а розподіл їхніх положень - до "
        + "біноміальних імовірностей. Кожен показник і обидва малі графіки використовують усі M блукань, а не лише "
        + "накреслені.";

    /// <inheritdoc />
    public override string TheoryArcsine =>
        "При p = 0.5 блукання в середньому так само часто перебуває вище 0, як і нижче, проте окреме блукання рідко "
        + "ділить свій час порівну. Для великих k частка часу вище 0 підпорядковується закону арксинуса зі щільністю "
        + "1/(π√(x(1 − x))): частки поблизу 0 і поблизу 1 найімовірніші, а рівний поділ - найменш імовірний. Крива - "
        + "це наближення для великих k. Крок, що закінчується точно в 0, не зараховується ні до вищих, ні до нижчих "
        + "за нуль.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheorySpread, TheoryCrowd, TheoryArcsine];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Показники усереднюють за M траєкторіями на одному кроці. При M = 200 і p = 0.5 середнє положення "
        + "коливається навколо 0 приблизно на √(k/M) - близько 1.6 при k = 500.",
        "Малюється не більше 200 блукань, щоб графік лишався читабельним; показники й обидва малі графіки "
        + "враховують кожне блукання.",
        "Більше кроків подовжують кожне блукання, не змінюючи його попередніх кроків, а більше блукань додають нові "
        + "в кінці. Зміна p відтворює кожне блукання з тих самих випадкових значень: крок іде вгору саме тоді, коли "
        + "його значення менше за p.",
        "Графік положень охоплює вказаний діапазон. Блукання поза ним зараховуються до «◂ нижче» і «вище ▸», а не "
        + "відкидаються.",
        "Біноміальні імовірності точні; крива арксинуса - це наближення для великої кількості кроків, і її показано "
        + "лише при p = 0.5.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "fair" => "Симетрична монета (p = 0.5)",
        "slight-drift" => "Слабкий дрейф (p = 0.55)",
        "drift-down" => "Дрейф униз (p = 0.45)",
        "strong-drift" => "Сильний дрейф (p = 0.75)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-vs-crowd" => "Одне блукання, потім натовп",
        "try-sqrt-spread" => "Розкид росте як √k",
        "try-drift-wins" => "Дрейф переважає розкид",
        "try-arcsine" => "Більшість блукань обирає бік",
        "try-certain" => "Без випадковості при p = 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-vs-crowd" =>
            "Одне симетричне блукання на 500 кроків. Воно блукає без жодної закономірності, яку можна передбачити, і може "
            + "залишатися вище чи нижче 0 сотні кроків поспіль. Тепер потягніть «Траєкторії M» до 200: кожне блукання "
            + "так само непередбачуване, але середнє положення тримається близько своєї теорії E[Sₖ] = 0, і на будь-якому "
            + "кроці приблизно 95 % блукань лежать усередині смуги.",
        "try-sqrt-spread" =>
            "50 симетричних блукань по 2 000 кроків. Смуга спочатку швидко розширюється, а потім дедалі повільніше: "
            + "учетверо більше кроків дають лише вдвічі більший розкид. Стежте, як показник дисперсії приблизно "
            + "повторює 4kp(1 − p), що тут дорівнює k.",
        "try-drift-wins" =>
            "При p = 0.55 кожен крок у середньому зміщує блукання вгору на 0.1. Спочатку розкид приховує дрейф, і "
            + "блукання буває нижче 0 майже так само часто, як вище; на кроці 5 000 очікуване положення дорівнює 500, "
            + "смуга сягає приблизно ±140 навколо нього, а P(Sₖ > 0) практично дорівнює 1.",
        "try-arcsine" =>
            "100 симетричних блукань по 1 000 кроків. Крива арксинуса висока на обох краях і низька посередині, а "
            + "стовпці часу вище нуля приблизно йдуть за нею: більшість блукань проводить більшу частину часу по один бік "
            + "від 0. Рівний поділ часу - найменш імовірний результат.",
        "try-certain" =>
            "При p = 1 кожен крок іде вгору: кожне блукання - це пряма Sₖ = k, показник дисперсії дорівнює 0, а смуга "
            + "стискається до прямої. Тепер зменште p до 0.9: блукання розходяться віялом, а смуга розкривається "
            + "навколо прямої k(2p − 1).",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "Імовірність кроку вгору p",
        Lab06.StepsId => "Кроки K",
        Lab06.PathsId => "Траєкторії M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "p",
        Lab06.StepsId => "K",
        Lab06.PathsId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string StepsLimitMessage(long paths, long max) =>
        $"K × M має бути не більше {NumberFormat.Prose.Integer(Lab06.WorkLimit)} кроків: при M = {NumberFormat.Prose.Integer(paths)} "
        + $"K може бути не більше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string PathsLimitMessage(long steps, long max) =>
        $"K × M має бути не більше {NumberFormat.Prose.Integer(Lab06.WorkLimit)} кроків: при K = {NumberFormat.Prose.Integer(steps)} "
        + $"M може бути не більше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab06.StepsId => StepsLimitMessage(otherSize, max),
        Lab06.PathsId => PathsLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long steps, long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"K × M = {NumberFormat.Prose.WorkTotal(steps * paths)} кроків";
    }

    /// <inheritdoc />
    public override string NeedsOneStep => "Потрібен щонайменше 1 крок.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Потрібно щонайменше 2 траєкторії.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneStep,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Steps => "Кроки";

    /// <inheritdoc />
    public override string StepsTooltip => "Скільки кроків із K уже зробило кожне блукання.";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + " " + Plural(total, "крок", "кроки", "кроків");

    /// <inheritdoc />
    public override string MeanPosition => "Середнє положення";

    /// <inheritdoc />
    public override string MeanPositionTooltip => "Середнє Sₖ за всіма M траєкторіями на поточному кроці.";

    /// <inheritdoc />
    public override string ExpectedPositionTooltip => "Очікуване положення k(2p − 1).";

    /// <inheritdoc />
    public override string VarianceOfPositions => "Дисперсія положень";

    /// <inheritdoc />
    public override string VarianceOfPositionsTooltip =>
        "Вибіркова дисперсія Sₖ за всіма M траєкторіями, з діленням на M − 1.";

    /// <inheritdoc />
    public override string PositionVarianceTooltip => "Дисперсія положення одного блукання, 4kp(1 − p).";

    /// <inheritdoc />
    public override string ShareAboveZero => "Частка вище 0";

    /// <inheritdoc />
    public override string ShareAboveZeroTooltip =>
        "Частка з M траєкторій, положення яких на поточному кроці вище 0.";

    /// <inheritdoc />
    public override string PathsAboveZero(long count, long paths) =>
        PathsProgress(count, paths) + " вище 0";

    /// <inheritdoc />
    public override string PositiveProbabilityTooltip =>
        "Імовірність того, що одне блукання після k кроків перебуває вище 0, за біноміальним розподілом.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab06Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.PositiveShare.IsDefined
            ? $", {PathsProgress(snapshot.PositiveCount, snapshot.Paths)}"
            : string.Empty;

        return $"{StepsProgress(k, theory.Steps)}. "
            + $"{MeanPosition} {NumberFormat.EstimateSpoken(snapshot.Mean, Powers)}, "
            + $"{ExpectedPosition} {NumberFormat.RealSpoken(theory.MeanAt(k), Powers)}. "
            + $"{VarianceOfPositions} {NumberFormat.EstimateSpoken(snapshot.Variance, Powers)}, "
            + $"{PositionVariance} {NumberFormat.RealSpoken(theory.VarianceAt(k), Powers)}. "
            + $"{ShareAboveZero} {NumberFormat.EstimateSpoken(snapshot.PositiveShare, Powers)}{counts}, "
            + $"{PositiveProbability} {NumberFormat.RealSpoken(theory.PositiveShareAt(k), Powers)}.";
    }

    /// <inheritdoc />
    public override string StripMean => "Середнє | теорія";

    /// <inheritdoc />
    public override string StripAboveZero => "Вище 0 | теорія";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Випадкові блукання за кроками, з очікуваним положенням і смугою двох стандартних відхилень";

    /// <inheritdoc />
    public override string PositionsChartLabel =>
        "Розподіл положень блукань на поточному кроці порівняно з біноміальними імовірностями";

    /// <inheritdoc />
    public override string TimeChartLabel => "Частка кроків, які кожне блукання провело вище 0";

    /// <inheritdoc />
    public override string CanvasLabel => "Випадкові блукання, їхні положення та час вище 0";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab06Parameters parameters, Lab06Theory theory, double mean, long aboveZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(k, parameters.Steps);
        var steps = Plural(parameters.Steps, "крок", "кроки", "кроків");
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var p = NumberFormat.Prose.Real(parameters.UpProbability);
        var one = parameters.Paths == 1;
        var walks = Plural(parameters.Paths, "випадкове блукання", "випадкові блукання", "випадкових блукань");

        if (k < 1)
        {
            return $"Кроків ще немає: {m} {walks} по {progress} {steps} з імовірністю кроку вгору p = {p}, "
                + $"{(one ? "у точці" : "усі в точці")} 0. Очікуване положення k(2p − 1) і його смугу накреслено для "
                + "наступних кроків.";
        }

        var drawn = parameters.Paths > DrawnPaths ? $"накреслено перші {NumberFormat.Prose.Integer(DrawnPaths)}, " : string.Empty;
        var arcsine = theory.IsFair ? " порівняно із законом арксинуса" : string.Empty;
        return $"{m} {walks} по {progress} {steps} з імовірністю кроку вгору p = {p}; {drawn}з очікуваним положенням "
            + $"k(2p − 1) і смугою двох стандартних відхилень. На кроці {NumberFormat.Prose.Integer(k)} "
            + $"{(one ? "його" : "їхнє")} середнє положення становить "
            + $"{NumberFormat.Prose.Real(mean)} проти {NumberFormat.Prose.Real(theory.MeanAt((int)k))} за теорією, і "
            + $"{NumberFormat.Prose.Integer(aboveZero)} з {m} {(one ? "перебуває" : "перебувають")} вище 0. Нижче - розподіл "
            + $"{(one ? "його положення" : "їхніх положень")} порівняно з біноміальними імовірностями та частка кроків, які "
            + $"{(one ? "воно провело" : "кожне блукання провело")} вище 0{arcsine}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab06Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        return $"Забагато кроків, щоб обчислити заздалегідь: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{Plural(parameters.Paths, "блукання", "блукання", "блукань")} по {NumberFormat.Prose.Integer(parameters.Steps)} "
            + $"{Plural(parameters.Steps, "крок", "кроки", "кроків")} з імовірністю кроку вгору p = "
            + $"{NumberFormat.Prose.Real(parameters.UpProbability)} {(one ? "обчислюється" : "обчислюються")} у вашому браузері. "
            + "Тим часом показано очікуване положення та його смугу, а також біноміальні імовірності на кроці "
            + $"{NumberFormat.Prose.Integer(k)}.";
    }

    /// <inheritdoc />
    public override string LegendPathsGroup => "Траєкторії";

    /// <inheritdoc />
    public override string LegendHighlight => "Траєкторія 1 (виділена)";

    /// <inheritdoc />
    public override string LegendOtherPaths => "Інші траєкторії";

    /// <inheritdoc />
    public override string LegendMeanLine => "Очікуване положення k(2p − 1) (пунктир)";

    /// <inheritdoc />
    public override string LegendBand => "Смуга ± 2 стандартні відхилення (затінена)";

    /// <inheritdoc />
    public override string LegendPositionsGroup => "Положення";

    /// <inheritdoc />
    public override string LegendPositionBars => "Блукання в кожному положенні (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendPositionMasses => "Біноміальна імовірність (контурні маркери)";

    /// <inheritdoc />
    public override string LegendTimeGroup => "Час вище 0";

    /// <inheritdoc />
    public override string LegendTimeBars => "Блукання за часткою кроків вище 0 (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendArcsine => "Закон арксинуса, лише при p = 0.5 (пунктир)";

    /// <inheritdoc />
    public override string StageAxisX => "Крок k";

    /// <inheritdoc />
    public override string StageAxisY => "Положення S";

    /// <inheritdoc />
    public override string PositionsAxisX => "Положення Sₖ";

    /// <inheritdoc />
    public override string PositionsAxisY => "Імовірність";

    /// <inheritdoc />
    public override string TimeAxisX => "Частка кроків вище 0";

    /// <inheritdoc />
    public override string TimeAxisY => "Щільність";

    /// <inheritdoc />
    public override string PositionsHeading => "Положення на кроці k";

    /// <inheritdoc />
    public override string TimeHeading => "Час вище 0";

    /// <inheritdoc />
    public override string ShowingPathsTemplate => "Показано 200 з {0} траєкторій";

    /// <inheritdoc />
    public override string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "вище {0} ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string StepOfTemplate => "Крок {0} з {1}";

    /// <inheritdoc />
    public override string StepOf(long k, long steps) => Fill(StepOfTemplate, k, steps);

    /// <inheritdoc />
    public override string ArcsineLabel => "арксинус (велике k)";

    /// <inheritdoc />
    public override string ArcsineOnlyAtHalf => "Крива арксинуса застосовна лише при p = 0.5.";

    /// <inheritdoc />
    public override string NoStepsYet => "Кроків ще немає.";

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} кроків";

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    // "96 / 200 траєкторій", "0 / 1 траєкторія": the count of paths with its noun in the form M takes.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + " " + Plural(paths, "траєкторія", "траєкторії", "траєкторій");

    // The noun's form after a count: one for 1, 21, ... (not 11), few for 2-4, 22-24, ... (not
    // 12-14), many otherwise.
    private static string Plural(long count, string one, string few, string many) =>
        (count % 10, count % 100) switch
        {
            (1, not 11) => one,
            ( >= 2 and <= 4, < 12 or > 14) => few,
            _ => many,
        };

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
