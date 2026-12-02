using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB07's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab07TextUk : Lab07Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Оцініть π за випадковими точками, простежте, як усталюється оцінка, і подивіться, як кращий метод "
        + "оцінювання та більше точок зменшують її похибку.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Вибірками оцінювали числа задовго до комп’ютерів: 1777 року Бюффон (Buffon) описав, як кидати голку на "
        + "підлогу з паралельних дощок, а згодом інші застосовували його голку, щоб оцінити π. Проте ідея лишалася "
        + "курйозом до 1940-х років, коли фізикам у Лос-Аламосі знадобилося знати, як нейтрони проходять крізь "
        + "речовину, - задача з надто великою кількістю випадкових кроків, щоб її описала будь-яка формула. Кожен "
        + "нейтрон розсіюється, поглинається або розщеплює ядро, і ймовірність кожного кроку залежить від його "
        + "швидкості та від того, що трапляється йому на шляху.",
        "Станіслав Улам (Stanislaw Ulam), одужуючи після хвороби 1946 року й розкладаючи пасьянс, замислився, чи "
        + "не легше знайти ймовірність виграшу, зігравши багато партій, ніж підрахувавши її. Разом із Джоном фон "
        + "Нейманом (John von Neumann) він перетворив цю ідею на спосіб простежувати тисячі змодельованих нейтронів "
        + "на новому електронному комп’ютері ENIAC, а Ніколас Метрополіс (Nicholas Metropolis) запропонував назву "
        + "«Монте-Карло» - на честь казино. Їхня стаття 1949 року виклала метод у загальному вигляді: оцінювати "
        + "величину як середнє багатьох випадкових випробувань, з похибкою, яку саму можна оцінити за цими "
        + "випробуваннями.",
        "Методи Монте-Карло поширилися у фізиці, інженерії, фінансах і статистиці в міру того, як комп’ютери "
        + "ставали швидшими, а алгоритм Метрополіса 1953 року поширив їх на розподіли, відомі лише з точністю до "
        + "сталого множника. Їхня сила в тому, що похибка зменшується з однаковою швидкістю за будь-якої кількості "
        + "вимірів; їхня слабкість - щоб зменшити її вдвічі, потрібно вчетверо більше точок. Лабораторія оцінює π "
        + "за випадковими точками в квадраті методами влучання чи промаху та середнього значення, тож видно, як "
        + "похибка зменшується зі зростанням кількості точок.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна точка - це пара рівномірно розподілених випадкових чисел (U₁, U₂) в одиничному квадраті. Великий графік "
        + "показує точки основного запуску: за методу влучання чи промаху точки всередині чверті кола - одним кольором, "
        + "поза нею - іншим, а після перших 20 000 - затінену щільність; за методу середнього значення кожну точку "
        + "перенесено на криву √(1 − x²) у її власному x. Графік збіжності простежує оцінку π̂ основного запуску в міру "
        + "накопичення точок, на логарифмічній шкалі, всередині смуги π ± 1.96·√(v/k), де v - дисперсія на одну точку, "
        + "а k - кількість точок на цей момент. Графік розкиду показує оцінки R незалежних повторень - серед них і "
        + "основного запуску - при однаковій кількості точок на тлі нормальної кривої, до якої вони наближаються. "
        + "Поруч із графіками кожен показник стоїть біля свого теоретичного значення.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Чверть кола займає π/4 одиничного квадрата. Тож частка рівномірних точок, що потрапляють усередину неї, "
        + "оцінює π/4, а ця частка, помножена на чотири, оцінює π. Друга оцінка використовує лише U₁: середнє "
        + "4·√(1 − U₁²) теж дорівнює π, бо площа під √(1 − x²) від 0 до 1 дорівнює π/4. Обидві оцінки - середні "
        + "незалежних значень, тож обидві усталюються на π, а їхня похибка зменшується як 1/√k.";

    /// <inheritdoc />
    public override string TheoryVarianceReduction =>
        "Обидві оцінки використовують ті самі точки, тож перемикання між ними змінює лише те, що усереднюється. Метод "
        + "влучання чи промаху усереднює значення, що дорівнюють або 0, або 4; метод середнього значення усереднює "
        + "висоту кривої, яка змінюється значно менше. Його дисперсія на одну точку - близько 0.797 проти 2.697, тож "
        + "його похибка приблизно в 1.84 раза менша за того самого k: це так само добре, як влучання чи промах із "
        + "приблизно в 3.4 раза більшою кількістю точок.";

    /// <inheritdoc />
    public override string TheoryOneRun =>
        "Один запуск не може показати власну точність. Стандартна похибка √(v/k) показує, наскільки далеко від π "
        + "зазвичай опиняється π̂ у багатьох запусках; окремому запуску може пощастити чи не пощастити. Графік розкиду "
        + "повторює експеримент R разів з незалежними точками і показує, де опиняються оцінки: точність демонструють "
        + "ці повторення, а для жодного окремого запуску вона не гарантована.";

    /// <inheritdoc />
    public override string TheoryRate =>
        "Учетверо більше точок - удвічі менша похибка: стандартна похибка спадає як 1/√k. У сто разів більше точок "
        + "дає приблизно ще одну правильну цифру. Така повільна швидкість - ціна методу, що працює однаково за "
        + "будь-якої розмірності.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryVarianceReduction, TheoryOneRun, TheoryRate];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Смуга π ± 1.96·√(v/k) - це місце, де опиняються близько 95 % запусків при k точках, а не гарантія для цього "
        + "запуску. На початку оцінка методом влучання чи промаху може набувати лише значень із кроком 4/k, тому вона "
        + "стрибає.",
        "Квадрат малює перші 20 000 точок окремими крапками; за методу влучання чи промаху решту - як затінену "
        + "щільність, за методу середнього значення решту не малює зовсім. Кожен підрахунок і кожна оцінка "
        + "використовують усі точки.",
        "Зміна N зберігає вже згенеровані точки й додає або вилучає точки в кінці; зміна R додає або вилучає цілі "
        + "повторення. Основний запуск - це повторення 1, і він входить до R повторень на графіку розкиду.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "hit-or-miss" => "Влучання чи промах",
        "mean-value" => "Середнє значення",
        "few-points" => "1 000 точок",
        "many-points" => "100 000 точок, 1 повторення",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-switch-estimator" => "Ті самі точки, менша похибка",
        "try-four-times-n" => "Учетверо більше точок",
        "try-one-run-vs-many" => "Одному запуску може пощастити",
        "try-first-points" => "Перші сто точок",
        "try-long-run" => "Один довгий запуск",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-switch-estimator" =>
            "50 повторень по 2 000 точок методом влучання чи промаху. Перемкніть метод оцінювання на середнє значення: "
            + "кожна точка переміщується на криву, смуга звужується, а розкид 50 оцінок стає приблизно в 1.84 раза "
            + "вужчим - на тих самих випадкових числах.",
        "try-four-times-n" =>
            "50 повторень по 500 точок. Запам’ятайте показник «Розкид», потім встановіть «Кількість точок N» на 2 000 і "
            + "натисніть «Відтворити»: з учетверо більшою кількістю точок розкид приблизно вдвічі менший. Простежте, як "
            + "зближуються поділки осі графіка розкиду і звужується смуга на графіку збіжності.",
        "try-one-run-vs-many" =>
            "100 повторень по 1 000 точок. π̂ основного запуску (трикутник) - одна зі 100 оцінок на графіку розкиду; одні "
            + "лягають близько до π, інші далеко. Стандартна похибка описує сукупність, а не окремий запуск.",
        "try-first-points" =>
            "100 точок у кожному з 200 повторень. Перемотайте на початок і йдіть крок за кроком: за методу влучання чи "
            + "промаху π̂ змінюється кроками 4/k і може почати далеко від π; траєкторія входить у смугу зі зростанням k.",
        "try-long-run" =>
            "Один запуск на 100 000 точок. Траєкторія усталюється біля π всередині смуги, що звужується, похибка "
            + "зменшується як 1/√k, а квадрат заповнюється до щільності. З одним повторенням графікові розкиду нема з чим "
            + "порівнювати.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string EstimatorHitOrMiss => "Влучання чи промах";

    /// <inheritdoc />
    public override string EstimatorMeanValue => "Середнє значення";

    /// <inheritdoc />
    public override string EstimatorName(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => EstimatorHitOrMiss,
        Lab07Estimator.MeanValue => EstimatorMeanValue,
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab07.PointsId => "Кількість точок N",
        Lab07.EstimatorId => "Метод оцінювання",
        Lab07.ReplicatesId => "Кількість повторень R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab07.PointsId => "N",
        Lab07.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ReplicatesParameterTooltip =>
        "Незалежні запуски того самого експерименту; основний запуск - це повторення 1.";

    /// <inheritdoc />
    public override string PointsLimitMessage(long replicates, long max) =>
        $"N × R має бути не більше {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: при R = {NumberFormat.Prose.Integer(replicates)} "
        + $"N може бути не більше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long points, long max) =>
        $"N × R має бути не більше {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: при N = {NumberFormat.Prose.Integer(points)} "
        + $"R може бути не більше {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab07.PointsId => PointsLimitMessage(otherSize, max),
        Lab07.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long points, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        var total = points * replicates;
        return $"N × R = {NumberFormat.Prose.WorkTotal(total)} {PointsWord(total)}";
    }

    /// <inheritdoc />
    public override string NeedsOnePoint => "Потрібна щонайменше 1 точка.";

    /// <inheritdoc />
    public override string NeedsTwoReplicates => "Потрібно щонайменше 2 повторення.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoReplicates,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Точки";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Точки основного запуску на цей момент, з N. Кожен підрахунок і кожна оцінка використовують їх усі.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long total) => NumberFormat.Progress(k, total) + " " + PointsWord(total);

    /// <inheritdoc />
    public override string Hits => "Влучання";

    /// <inheritdoc />
    public override string HitsTooltip => "Точки основного запуску всередині чверті кола.";

    /// <inheritdoc />
    public override string HitsLine(long hits, long points) => NumberFormat.Progress(hits, points) + " всередині";

    /// <inheritdoc />
    public override string Estimate => "Оцінка π̂";

    /// <inheritdoc />
    public override string EstimateTooltip => "Оцінка π основного запуску за його точками на цей момент.";

    /// <inheritdoc />
    public override string PiTooltip => "π - число, яке оцінюється.";

    /// <inheritdoc />
    public override string Error => "Похибка |π̂ − π|";

    /// <inheritdoc />
    public override string ErrorTooltip => "Наскільки оцінка цього запуску віддалена від π.";

    /// <inheritdoc />
    public override string StandardError => "Стандартна похибка √(v/k)";

    /// <inheritdoc />
    public override string StandardErrorTooltip =>
        "Наскільки далеко від π зазвичай опиняються оцінки при k точках у багатьох запусках.";

    /// <inheritdoc />
    public override string Spread => "Розкид серед R повторень";

    /// <inheritdoc />
    public override string SpreadTooltip => "Стандартне відхилення оцінок R повторень при k точках.";

    /// <inheritdoc />
    public override string SpreadTheoryTooltip => "Стандартна похибка, до якої має бути близьким розкид.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab07Snapshot snapshot, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = snapshot.Theory;
        var standardError = NumberFormat.EstimateSpoken(theory.StandardErrorAt(snapshot.Progress), Powers);
        var hits = parameters.Estimator == Lab07Estimator.HitOrMiss && snapshot.Points > 0
            ? $"{HitsLine(snapshot.Hits, snapshot.Points)}. "
            : string.Empty;

        var spread = parameters.Replicates == 1 && snapshot.Points > 0
            ? $"Розкид серед {ReplicatesGenitive(1)}: потрібно щонайменше 2 повторення. {SpreadTheory} {standardError}."
            : $"Розкид серед {ReplicatesGenitive(parameters.Replicates, prose: false)} "
                + $"{NumberFormat.EstimateSpoken(snapshot.ReplicateStandardDeviation, Powers)}, {SpreadTheory} {standardError}.";

        return $"{PointsProgress(snapshot.Progress, parameters.Points)}. "
            + hits
            + $"{Estimate} {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, {Pi} {NumberFormat.RealSpoken(theory.Pi, Powers)}. "
            + $"Похибка {NumberFormat.EstimateSpoken(snapshot.AbsoluteError, Powers)}, стандартна похибка {standardError}. "
            + spread;
    }

    /// <inheritdoc />
    public override string StripSpread => "Розкид | √(v/k)";

    /// <inheritdoc />
    public override string StageChartLabel => "Точки основного запуску в одиничному квадраті з чвертю кола";

    /// <inheritdoc />
    public override string ConvergenceChartLabel =>
        "Оцінка π після кожної кількості точок, на логарифмічній шкалі, зі смугою π ± 1.96·√(v/k)";

    /// <inheritdoc />
    public override string SpreadChartLabel => "Оцінки π з R повторень при поточній кількості точок";

    /// <inheritdoc />
    public override string CanvasLabel => "Точки, збіжність оцінки та розкид запусків";

    /// <inheritdoc />
    public override string ChartSummary(Lab07Snapshot snapshot, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var k = snapshot.Prefix;
        var progress = NumberFormat.Prose.Progress(k, parameters.Points) + " " + PointsWord(parameters.Points);
        var estimator = EstimatorSummaryName(parameters.Estimator);

        if (k < 1)
        {
            return $"Точок ще немає: {progress}, π оцінюється методом «{estimator}» у {ReplicatesLocative(parameters.Replicates)}.";
        }

        var spread = parameters.Replicates == 1
            ? $"нормальна крива розкиду при {AtPoints(k)}; одне повторення: для розкиду потрібно щонайменше 2."
            : $"оцінки {ReplicatesGenitive(parameters.Replicates)} при {AtPoints(k)} у кожному, зі стандартним відхиленням "
                + $"{NumberFormat.Estimate(snapshot.ReplicateStandardDeviation)}.";

        return $"{progress} основного запуску, π оцінюється методом «{estimator}»: "
            + $"π̂ = {NumberFormat.Estimate(snapshot.Estimate)}, на відстані {NumberFormat.Estimate(snapshot.AbsoluteError)} від π, "
            + $"стандартна похибка {NumberFormat.Estimate(snapshot.StandardError)}. Збіжність π̂ на логарифмічній шкалі "
            + $"всередині смуги π ± 1.96·√(v/k), а також {spread}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Забагато точок, щоб обчислити заздалегідь: {NumberFormat.Prose.Progress(k, parameters.Points)} "
            + $"{PointsWord(parameters.Points)} у кожному з {ReplicatesGenitive(parameters.Replicates)} обчислюються у "
            + "вашому браузері. Нижче: чверть кола, лінія π зі смугою і нормальна крива розкиду.";
    }

    /// <inheritdoc />
    public override string LegendSquareGroup => "Квадрат";

    /// <inheritdoc />
    public override string LegendInside => "Точка всередині чверті кола (заповнена)";

    /// <inheritdoc />
    public override string LegendOutside => "Точка поза чвертю кола (заповнена)";

    /// <inheritdoc />
    public override string LegendDensity => "Щільність точок після перших 20 000 (затінено)";

    /// <inheritdoc />
    public override string LegendQuarterCircle => "Чверть кола x² + y² = 1 (пунктир)";

    /// <inheritdoc />
    public override string LegendOnCurve => "Точка, перенесена на криву √(1 − x²) (середнє значення)";

    /// <inheritdoc />
    public override string LegendConvergenceGroup => "Збіжність";

    /// <inheritdoc />
    public override string LegendTrace => "Оцінка π̂ основного запуску (лінія)";

    /// <inheritdoc />
    public override string LegendPiLine => "π (пунктир)";

    /// <inheritdoc />
    public override string LegendBand => "Смуга π ± 1.96·√(v/k) (затінено)";

    /// <inheritdoc />
    public override string LegendSpreadGroup => "Розкид";

    /// <inheritdoc />
    public override string LegendSpreadBars => "Оцінки R повторень (стовпці)";

    /// <inheritdoc />
    public override string LegendNormalCurve => "Нормальна крива N(π, v/k) (пунктир)";

    /// <inheritdoc />
    public override string LegendMainMarker => "Оцінка основного запуску (трикутник)";

    /// <inheritdoc />
    public override string SquareAxisYMeanValue => "Висота √(1 − U₁²)";

    /// <inheritdoc />
    public override string SquareAxisY(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => SquareAxisYHitOrMiss,
        Lab07Estimator.MeanValue => SquareAxisYMeanValue,
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <inheritdoc />
    public override string ConvergenceAxisX => "Точки k (log)";

    /// <inheritdoc />
    public override string SpreadAxisY => "Щільність";

    /// <inheritdoc />
    public override string ConvergenceHeading => "Збіжність";

    /// <inheritdoc />
    public override string SpreadHeading => "Розкид повторень";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} вище ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string SquareCaptionHitOrMissTemplate =>
        "Перші 20 000 з {0} точок показано крапками; решту - як щільність.";

    /// <inheritdoc />
    public override string SquareCaptionMeanValueTemplate => "Показано перші 20 000 з {0} точок.";

    /// <inheritdoc />
    public override string SquareCaption(long k, Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => Fill(SquareCaptionHitOrMissTemplate, k),
        Lab07Estimator.MeanValue => Fill(SquareCaptionMeanValueTemplate, k),
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <inheritdoc />
    public override string SpreadCaptionTemplate => "Повторів: {0}, точок у кожному: {1}";

    /// <inheritdoc />
    public override string SpreadCaptionOnePointTemplate => "Повторів: {0}, у кожному {1} точка";

    /// <inheritdoc />
    public override string SpreadCaption(long replicates, long k) =>
        Fill(k == 1 ? SpreadCaptionOnePointTemplate : SpreadCaptionTemplate, replicates, k);

    /// <inheritdoc />
    public override string NoPointsYet => "Точок ще немає.";

    /// <inheritdoc />
    public override string OneReplicate => "Одне повторення: для розкиду потрібно щонайменше 2.";

    // Whether a count takes the singular after it: 1, 21, 31, ... but not 11.
    private static bool One(long count) => count % 10 == 1 && count % 100 != 11;

    // Whether a count takes the paucal after it: 2-4, 22-24, ... but not 12-14.
    private static bool Few(long count) => count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14;

    // "точка" after 1, "точки" after 2-4, "точок" otherwise (nominative after a count).
    private static string PointsWord(long count) => One(count) ? "точка" : Few(count) ? "точки" : "точок";

    // "1 повторення", "5 повторень" after "серед" or "з" (genitive); grouped by U+00A0 in a sentence
    // (prose, DEC-183), by U+202F in the live region's announcement.
    private static string ReplicatesGenitive(long replicates, bool prose = true) =>
        (prose ? NumberFormat.Prose.Integer(replicates) : NumberFormat.Integer(replicates))
        + (One(replicates) ? " повторення" : " повторень");

    // "1 повторенні", "5 повтореннях" after "у" (locative).
    private static string ReplicatesLocative(long replicates) =>
        NumberFormat.Prose.Integer(replicates) + (One(replicates) ? " повторенні" : " повтореннях");

    // "20 000 точках", "1 точці" after "при" (locative).
    private static string AtPoints(long k) => NumberFormat.Prose.Integer(k) + (One(k) ? " точці" : " точках");

    // The estimator as the summary names it.
    private static string EstimatorSummaryName(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => "влучання чи промах",
        Lab07Estimator.MeanValue => "середнє значення",
        _ => throw Unknown(nameof(estimator), estimator),
    };

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
