using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB09's UI strings in Ukrainian, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English. The return y titles abbreviate
/// "місяць", the Security Market Line's excess title also "середня надлишкова", and the scatter's
/// excess title names the asset by y, to fit three lines (DEC-443).
/// </summary>
public sealed class Lab09TextUk : Lab09Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    /// <inheritdoc />
    public override string Description =>
        "Змоделюйте щомісячні дохідності активу відносно ринку, оцініть його бету й альфу регресією і подивіться, "
        + "яку частину його ризику винагороджує ринок.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "1952 року Гаррі Марковіц (Harry Markowitz) показав, як інвесторові обирати портфель: зважуючи очікувану "
        + "дохідність проти дисперсії й тримаючи багато активів, чиї злети й падіння частково компенсують одне одного. "
        + "Його метод потребував коваріації кожної пари активів - важка ноша для тогочасних комп’ютерів, - і нічого "
        + "не казав про ціни, які встановилися б, якби цим методом користувалися всі інвестори. Вільям Шарп (William "
        + "Sharpe), аспірант Каліфорнійського університету в Лос-Анджелесі (UCLA), познайомився з Марковіцом у "
        + "корпорації RAND, і його дисертація спростила метод, прив’язавши кожен актив до єдиного ринкового індексу.",
        "Стаття 1964 року зробила наступний крок - від одного інвестора до всього ринку. Якщо всі інвестори однаково "
        + "оцінюють перспективи кожного активу й можуть надавати та брати позики за однією безризиковою ставкою, усі "
        + "вони тримають ту саму суміш ризикових активів - у рівновазі це сам ринок - і різняться лише обсягом "
        + "наданих чи взятих позик. Тоді очікувана надлишкова дохідність будь-якого активу дорівнює його "
        + "беті - частині його ризику, що рухається разом із ринком, - помноженій на надлишкову дохідність ринку. "
        + "Ризик, який усуває диверсифікація, не приносить жодної премії.",
        "Джек Трейнор (Jack Treynor), Джон Лінтнер (John Lintner) і Ян Моссін (Jan Mossin) незалежно дійшли тієї самої "
        + "моделі впродовж кількох років, а 1990 року Шарп розділив Нобелівську премію з економіки з Марковіцом і "
        + "Мертоном Міллером (Merton Miller). Перевірки на реальних дохідностях показали, що залежність пологіша, ніж "
        + "передбачає теорія, а пізніші праці додали інші чинники, крім ринку, проте модель і далі є звичною "
        + "відправною точкою для оцінки вартості капіталу й результатів фонду. Лабораторія бере щомісячні дохідності "
        + "із самої моделі, тож оцінену бету можна порівняти зі справжньою.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна точка - один місяць: по горизонталі надлишкова дохідність ринку, по вертикалі - надлишкова дохідність "
        + "активу. Пунктирна пряма - справжня залежність y = α + βx; суцільна - пряма найменших квадратів через "
        + "наявні досі точки, її нахил і вільний член - оцінки β̂ і α̂. Знизу ліворуч - дисперсія активу, розкладена "
        + "на ринковий ризик β²sₓ² і власний ризик s_ε², у теорії та у вибірці. Знизу праворуч - ще п’ять активів з "
        + "α = 0 і бетами від 0.5 до 2 та виділений досліджуваний актив, розміщені за оціненою бетою і середньою "
        + "надлишковою дохідністю поруч із лінією ринку цінних паперів E[y] = β·mₓ. Коли показано повні дохідності, "
        + "точки й прямі діаграми розсіювання зсуваються вгору й праворуч на R_f, а лінія ринку цінних паперів та її "
        + "точки - вгору на R_f.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Тут зустрічаються два різні твердження. CAPM - це твердження про рівновагу очікуваних дохідностей: "
        + "E[Rᵢ] − R_f = βᵢ(E[Rₘ] − R_f), тож актив заробляє більше лише тоді, коли несе більше ринкового ризику, а "
        + "його альфа дорівнює 0. Тут E[Rₘ] − R_f - це mₓ. Регресія y = α + βx + ε - спосіб виміряти β і α за "
        + "даними; її можна оцінити для будь-якого активу, незалежно від того, чи справджується CAPM. Ненульова α̂ "
        + "свідчить проти CAPM лише тоді, коли вона велика порівняно із шумом оцінювання - своєю стандартною похибкою.";

    /// <inheritdoc />
    public override string TheoryRiskSplit =>
        "Дисперсія y дорівнює β²sₓ² + s_ε². Перша частина рухається разом із ринком, і диверсифікацією її не усунути; "
        + "друга - власна для активу й усереднюється в портфелі з багатьох активів. R² - частка ринку.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryRiskSplit];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Один місяць - одна точка. За типових 120 місяців β̂ зазвичай відхиляється від β приблизно на 0.1, а α̂ від α - "
        + "приблизно на 0.5 % на місяць; учетверо більше місяців удвічі зменшує обидва відхилення.",
        "Усі дохідності - надлишкові понад R_f, якщо не показано повні; показники завжди використовують надлишкові "
        + "дохідності.",
        "Зміна значення моделі перетворює ті самі випадкові шоки; додаткові місяці додають нові шоки в кінці.",
        "Точки за межами графіка не малюються, але підраховуються під ним; показники використовують усі місяці.",
        "Дохідності змодельовано за наведеною вище моделлю, це не ринкові дані; реальні дохідності мають важчі "
        + "хвости, а бети з часом дрейфують.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "typical" => "Типова акція (β = 1.2)",
        "defensive" => "Захисна акція (β = 0.6)",
        "aggressive" => "Агресивна акція (β = 1.8)",
        "index-fund" => "Індексний фонд (β = 1, без власного ризику)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-year" => "Одного року замало",
        "try-noise-alpha" => "Альфа з нічого",
        "try-true-alpha" => "Справжня альфа",
        "try-diversifiable" => "Здебільшого власний ризик",
        "try-sml" => "Лінія ринку цінних паперів",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-year" =>
            "Дванадцять місяців дохідностей: стандартна похибка β̂ - близько 0.3. Збільште «Періоди n» до 600 і "
            + "подивіться, як стандартні похибки зменшуються як 1/√n - приблизно всемеро.",
        "try-noise-alpha" =>
            "Справжня α дорівнює 0, але α̂ - ні. Її t-статистика показує, чи виділяється вона з шуму оцінювання: коли "
            + "справжня α дорівнює 0, приблизно один запуск із 20 однаково виглядає значущим на рівні 5 %. Змініть "
            + "зерно, щоб побачити інші запуски.",
        "try-true-alpha" =>
            "Справжня α - 0.5 % на місяць за малого власного ризику, s_ε = 2 %. За 240 місяців - 20 років - α̂ зазвичай "
            + "відстоїть від 0 на кілька стандартних похибок.",
        "try-diversifiable" =>
            "За β = 1 і s_ε = 10 % більша частина дисперсії - власна для активу: R² близько 0.17. У портфелі з багатьох "
            + "таких активів власний ризик усереднюється, і залишається лише ринковий.",
        "try-sml" =>
            "За 2" + Nbsp + "000 місяців - приблизно 170 років - п’ять активів осідають біля прямої E[y] = β·mₓ: вища "
            + "бета - вища середня дохідність. Вони все ще трохи розкидані, бо навіть 170 років визначають середнє лише "
            + "приблизно.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "Середня надлишкова дохідність ринку mₓ (% на місяць)",
        Lab09.MarketVolatilityId => "Волатильність ринку sₓ (% на місяць)",
        Lab09.BetaId => "Справжня бета β",
        Lab09.AlphaId => "Справжня альфа α (% на місяць)",
        Lab09.IdiosyncraticVolatilityId => "Ідіосинкратична волатильність s_ε (% на місяць)",
        Lab09.RiskFreeId => "Безризикова ставка R_f (% на місяць)",
        Lab09.PeriodsId => "Періоди n (місяці)",
        Lab09.RawId => "Показати повні дохідності (додати R_f)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "mₓ",
        Lab09.MarketVolatilityId => "sₓ",
        Lab09.BetaId => "β",
        Lab09.AlphaId => "α",
        Lab09.IdiosyncraticVolatilityId => "s_ε",
        Lab09.RiskFreeId => "R_f",
        Lab09.PeriodsId => "n",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long periods)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(periods);
        return $"n = {NumberFormat.Prose.WorkTotal(periods)} {Months(periods)}";
    }

    /// <inheritdoc />
    public override string NeedsTwoMonths => "Потрібно щонайменше 2 місяці.";

    /// <inheritdoc />
    public override string NeedsThreeMonths => "Потрібно щонайменше 3 місяці.";

    /// <inheritdoc />
    public override string MarketNoSpread => "Дохідності ринку не мають розкиду.";

    /// <inheritdoc />
    public override string ResidualsNoSpread => "Залишки не мають розкиду.";

    /// <inheritdoc />
    public override string AssetNoSpread => "Дохідності активу не мають розкиду.";

    /// <inheritdoc />
    public override string AssetNoVariance => "Актив не має дисперсії: β = 0 і s_ε = 0.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, Lab09NoSpread noSpread = Lab09NoSpread.Market) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoMonths,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreeMonths,
        NoSpread => noSpread switch
        {
            Lab09NoSpread.Market => MarketNoSpread,
            Lab09NoSpread.Residuals => ResidualsNoSpread,
            Lab09NoSpread.Asset => AssetNoSpread,
            Lab09NoSpread.Theory => AssetNoVariance,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Periods => "Періоди";

    /// <inheritdoc />
    public override string PeriodsTooltip => "Змодельовані місяці та обсяг вибірки n.";

    /// <inheritdoc />
    public override string PeriodsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} {Months(n)}";

    /// <inheritdoc />
    public override string BetaEstimateTooltip => "Нахил за методом найменших квадратів із його стандартною похибкою.";

    /// <inheritdoc />
    public override string TrueBetaTooltip => "Справжня бета.";

    /// <inheritdoc />
    public override string AlphaEstimateTooltip =>
        "Вільний член за методом найменших квадратів із його стандартною похибкою, t-статистикою і двобічним "
        + "p-значенням за розподілом Стьюдента з k − 2 ступенями вільності на k місяцях, що минули.";

    /// <inheritdoc />
    public override string TrueAlphaTooltip => "Справжня альфа.";

    /// <inheritdoc />
    public override string RSquared => "R² (частка дисперсії від ринку)";

    /// <inheritdoc />
    public override string RSquaredTooltip =>
        "β̂²·Var(x)/Var(y) - частка вибіркової дисперсії, яку пояснює ринок.";

    /// <inheritdoc />
    public override string WithStandardError(string estimate, string standardError) => $"{estimate} (SE {standardError})";

    /// <inheritdoc />
    public override string AlphaTest(string t, string p) => $"t = {t}, p = {p}";

    /// <inheritdoc />
    public override string AlphaNoiseLabel => "Не значуще на рівні 5 %: у межах шуму оцінювання.";

    /// <inheritdoc />
    public override string AlphaMissedLabel =>
        "Не значуще на рівні 5 %: справжня α не дорівнює 0, але дані ще не дають відрізнити її від шуму.";

    /// <inheritdoc />
    public override string AlphaFoundLabel => "Значуще на рівні 5 %.";

    /// <inheritdoc />
    public override string AlphaFalsePositiveLabel =>
        "Значуще на рівні 5 %, хоча справжня α дорівнює 0: хибнопозитивний результат, приблизно 1 запуск із 20.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab09Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var label = AlphaLabel(snapshot.AlphaSignificant, theory.Alpha) is { } text
            ? $", {text.TrimEnd('.')}"
            : string.Empty;

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} з {NumberFormat.Prose.Integer(snapshot.Periods)} {MonthsOf(snapshot.Periods)}. "
            + $"Оцінка бети {NumberFormat.EstimateSpoken(snapshot.Beta, Powers)}, справжня {NumberFormat.RealSpoken(theory.Beta, Powers)}. "
            + $"Оцінка альфи {PercentSpoken(snapshot.Alpha)}, справжня {PercentSpoken(Estimate.Of(theory.Alpha))}, "
            + $"t {NumberFormat.EstimateSpoken(snapshot.AlphaT, Powers)}{label}. "
            + $"R² {NumberFormat.EstimateSpoken(snapshot.RSquared, Powers)}, теорія {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    /// <inheritdoc />
    public override string StripPeriods => "Періоди";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Щомісячні дохідності активу відносно дохідностей ринку, зі справжньою та підігнаною прямими";

    /// <inheritdoc />
    public override string DecompositionChartLabel =>
        "Дисперсія активу, розкладена на ринковий і власний ризик, у теорії та у вибірці";

    /// <inheritdoc />
    public override string SmlChartLabel =>
        "Середня надлишкова дохідність залежно від бети для п’яти активів і досліджуваного активу, з лінією ринку "
        + "цінних паперів";

    /// <inheritdoc />
    public override string CanvasLabel => "Дохідності, розклад ризику і лінія ринку цінних паперів";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab09Parameters parameters, Estimate fittedSlope)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(fittedSlope);
        var beta = NumberFormat.Prose.Plain(parameters.Beta);

        if (k < 1)
        {
            return $"Місяців ще немає: накреслено справжню пряму з нахилом β = {beta} і лінію ринку цінних паперів."
                + RawSentence(parameters);
        }

        var b = fittedSlope.IsDefined ? NumberFormat.Prose.Real(fittedSlope.Value) : NumberFormat.Undefined;
        var returns = Plural(k, "щомісячна дохідність", "щомісячні дохідності", "щомісячних дохідностей");
        return $"{NumberFormat.Prose.Integer(k)} {returns} активу відносно ринку, зі справжньою прямою з нахилом "
            + $"β = {beta} і підігнаною прямою з нахилом {b}. Нижче - дисперсія, розкладена на ринковий і власний "
            + "ризик, і п’ять активів поруч із лінією ринку цінних паперів."
            + RawSentence(parameters);
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Забагато місяців, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Integer(parameters.Periods)} "
            + $"{Months(parameters.Periods)} обчислюються у вашому браузері. Тим часом показано справжню пряму з нахилом β = "
            + $"{NumberFormat.Prose.Plain(parameters.Beta)}, теоретичний стовпець розкладу дисперсії і лінію ринку "
            + "цінних паперів."
            + RawSentence(parameters);
    }

    /// <inheritdoc />
    public override string RawSentence(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.ShowRaw
            ? $" Показано повні дохідності: кожна дохідність містить R_f = {NumberFormat.Prose.Plain(PercentOf(Lab09.RiskFreeId, parameters.RiskFree))} %."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Діаграма розсіювання";

    /// <inheritdoc />
    public override string LegendMonths => "Місяці (точки)";

    /// <inheritdoc />
    public override string LegendNewestMonth => "Найновіший місяць";

    /// <inheritdoc />
    public override string LegendTrueLine => "Справжня пряма α + βx (пунктир)";

    /// <inheritdoc />
    public override string LegendFittedLine => "Підігнана пряма α̂ + β̂x";

    /// <inheritdoc />
    public override string LegendRiskSplitGroup => "Розклад ризику";

    /// <inheritdoc />
    public override string LegendMarketRisk => "Ринковий ризик";

    /// <inheritdoc />
    public override string LegendOwnRisk => "Власний ризик";

    /// <inheritdoc />
    public override string LegendSmlGroup => "SML";

    /// <inheritdoc />
    public override string LegendFiveAssets => "П’ять активів (оцінені)";

    /// <inheritdoc />
    public override string LegendStudiedAsset => "Досліджуваний актив";

    /// <inheritdoc />
    public override string LegendTruePosition => "Справжнє положення (риска)";

    /// <inheritdoc />
    public override string LegendSmlLineExcess => "E[y] = β·mₓ (пунктир)";

    /// <inheritdoc />
    public override string LegendSmlLineRaw => "E[R] = R_f + β·mₓ (пунктир)";

    /// <inheritdoc />
    public override string ScatterAxisXExcess => "Надлишкова дохідність ринку x (% на місяць)";

    /// <inheritdoc />
    public override string ScatterAxisXRaw => "Дохідність ринку (% на місяць)";

    /// <inheritdoc />
    public override string ScatterAxisYExcess => "Надлишкова дохідність y (% на міс.)";

    /// <inheritdoc />
    public override string ScatterAxisYRaw => "Дохідність активу (% на міс.)";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "Місяців за межами графіка: {0} з {1}";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string DecompositionHeading => "Дисперсія y: ринковий і власний ризик";

    /// <inheritdoc />
    public override string TheoryBar => "Теорія";

    /// <inheritdoc />
    public override string SampleBar => "Вибірка";

    /// <inheritdoc />
    public override string DecompositionAxisY => "Дисперсія ((% на місяць)²)";

    /// <inheritdoc />
    public override string BarRSquared(string value) =>
        string.Format(CultureInfo.InvariantCulture, BarRSquaredTemplate, value);

    /// <inheritdoc />
    public override string SampleBarUndefined => NeedsTwoMonths;

    /// <inheritdoc />
    public override string SmlHeading => "Лінія ринку цінних паперів";

    /// <inheritdoc />
    public override string SmlAxisX => "Бета β";

    /// <inheritdoc />
    public override string SmlAxisYExcess => "Сер. надл. дохідність (% на міс.)";

    /// <inheritdoc />
    public override string SmlAxisYRaw => "Середня дохідність (% на міс.)";

    /// <inheritdoc />
    public override string SmlOutsideTemplate => "Активів за межами графіка: {0} з 6";

    /// <inheritdoc />
    public override string SmlOutside(long outside) => Fill(SmlOutsideTemplate, outside);

    // "місяць" after a count ending in 1 (not 11), "місяці" after 2-4 (not 12-14), "місяців" otherwise.
    private static string Months(long count) => Plural(count, "місяць", "місяці", "місяців");

    // After "з {n}", the genitive: "місяця" after a count ending in 1 (not 11), "місяців" otherwise.
    private static string MonthsOf(long count) => count % 10 == 1 && count % 100 != 11 ? "місяця" : "місяців";

    private static string Plural(long count, string one, string few, string many) =>
        (count % 10, count % 100) switch
        {
            (1, not 11) => one,
            ( >= 2 and <= 4, < 12 or > 14) => few,
            _ => many,
        };

    // A stored return in percent, as its control shows it (decimal maths, so 0.0025 is 0.25).
    private static double PercentOf(string parameterId, double stored) => Lab09Controls.Spec(parameterId).ToDisplay(stored);

    // An alpha in percent as assistive technology reads it, followed by " %"; "—" when undefined.
    private string PercentSpoken(Estimate alpha) =>
        alpha.IsDefined
            ? NumberFormat.RealSpoken(PercentOf(Lab09.AlphaId, alpha.Value), Powers) + " %"
            : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
