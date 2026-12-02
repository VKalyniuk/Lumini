using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB08's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab08TextUk : Lab08Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    /// <inheritdoc />
    public override string Description =>
        "Подивіться, як ціни рухаються за броунівським рухом, як їх моделював Башельє 1900 року: розкид зростає як "
        + "квадратний корінь із часу, ціни опускаються нижче нуля, а геометрична модель розходиться з арифметичною.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Наприкінці XIX століття на Паризькій біржі торгували французькими державними облігаціями - рентами, - а також "
        + "форвардними контрактами й опціонами на них, і їхні ціни щодня змінювалися з причин, яких ніхто не міг "
        + "передбачити. Луї Башельє (Louis Bachelier), який вивчав математику в Сорбонні, зробив цей ринок темою своєї "
        + "докторської дисертації про теорію спекуляції, написаної під керівництвом Анрі Пуанкаре (Henri Poincaré) і "
        + "захищеної в березні 1900 року. У відгуку Пуанкаре зазначив, що тема дещо відходить від тих, які зазвичай "
        + "обирають здобувачі, і журі поставило дисертації оцінку «почесно» (honorable), нижчу за найвищу.",
        "Башельє розглядав ціну як суму багатьох малих незалежних шоків. Звідси він вивів закон ціни на пізнішу дату: "
        + "нормальний розподіл із центром у сьогоднішній ціні, розкид якого зростає як квадратний корінь із часу, що "
        + "лишається, і який поширюється, як тепло в рівнянні Фур’є (Fourier), - це порівняння він провів сам. Цим "
        + "законом він оцінював опціони, якими торгували на біржі, і зіставляв свої результати з ринковими даними. Ця "
        + "математика - те, що тепер називають броунівським рухом, і з’явилася вона за п’ять років до того, як "
        + "Ейнштейн (Einstein) застосував її до частинок у рідині. Модель арифметична: ціни змінюються на певні суми, "
        + "а не на відсотки, тож можуть опуститися нижче нуля.",
        "Математики розвинули цю роботу - Колмогоров (Kolmogorov) послався на неї 1931 року, закладаючи основи "
        + "марковських процесів з неперервним часом, - але економісти пів століття її не помічали. У 1950-х роках "
        + "Леонард Севідж (Leonard Savage) натрапив на дисертацію і звернув на неї увагу Пола Семюелсона (Paul "
        + "Samuelson); згодом Семюелсон замінив арифметичну модель геометричною, у якій ціни не можуть стати "
        + "від’ємними, і саме ця модель лягла в основу моделі Блека–Шоулза (Black–Scholes). Лабораторія моделює "
        + "арифметичні траєкторії Башельє, тож можна спостерігати, як формуються розкид, що зростає як √t, і "
        + "траєкторії, що перетинають нуль.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "французькою";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна траєкторія - це одна змодельована ціна. Вона починається з S₀ і за K рівних кроків у часі до горизонту "
        + "T додає дрейф ν за рік і нормальний шок, масштабований на σ. Великий графік показує до 200 траєкторій - "
        + "перші 200, якщо їх більше, - з виділеною траєкторією 1, пунктирним середнім S₀ + νt і затіненою смугою двох "
        + "стандартних відхилень, ±2σ√t. Нижче - розподіл усіх M цін у поточний момент порівняно з нормальною "
        + "щільністю. Коли накладання ГБР увімкнене, кожна накреслена траєкторія має пунктирного геометричного "
        + "двійника, якого рухають ті самі шоки. Коли прирости показано, третій ряд порівнює шоки зі стандартним "
        + "нормальним розподілом, а середнє й дисперсію броунівського руху W - з 0 і t.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Броунівський рух W починається з 0 і додає незалежні нормальні прирости: за крок часу Δt зміна нормально "
        + "розподілена із середнім 0 і дисперсією Δt. Отже, Wₜ має середнє 0 і дисперсію t, а його розкид зростає як "
        + "√t. Ціна Башельє додає дрейф і масштабує шоки: Sₜ = S₀ + νt + σWₜ, нормально розподілена ціна із середнім "
        + "S₀ + νt і дисперсією σ²t.";

    /// <inheritdoc />
    public override string TheoryNegativePrices =>
        "Модель Башельє допускає від’ємні ціни. Ніщо не заважає нормальному шоку опустити Sₜ нижче 0, і модель ніколи "
        + "не обмежує траєкторію нулем знизу: коли S₀ мале порівняно з σ√T, помітна частка траєкторій закінчується "
        + "нижче нуля, що відповідає P(Sₜ < 0). Реальні ціни акцій не можуть бути від’ємними, і це одна з причин, чому "
        + "для акцій геометрична модель замінила модель Башельє; деякі ціни, як-от процентні ставки й кілька "
        + "сировинних товарів, ставали від’ємними, і для них арифметичну модель використовують досі.";

    /// <inheritdoc />
    public override string TheoryScaling =>
        "Час і розкид пов’язані: учетверо довший горизонт дає вдвічі більший розкид, бо стандартне відхилення "
        + "дорівнює σ√t. Зміна T перемасштабовує ті самі траєкторії, а не малює нові, а зміна кількості кроків K "
        + "перебудовує траєкторії на новій часовій сітці з тих самих шоків.";

    /// <inheritdoc />
    public override string TheoryGbm =>
        "Геометричний двійник використовує ті самі шоки з волатильністю σ/S₀ і дрейфом ν/S₀, тож обидві моделі "
        + "починають з однаковими дрейфом і розкидом. На короткому горизонті з малим σ дві траєкторії лишаються "
        + "близькими; на довгому горизонті геометрична лишається вище 0 і відрощує довгий правий хвіст, тоді як "
        + "арифметична лишається симетричною і може стати від’ємною.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryNegativePrices, TheoryScaling, TheoryGbm];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Показники усереднюють за M траєкторіями в один момент часу. За M = 400 у типових налаштуваннях середня ціна "
        + "коливається навколо S₀ + νt приблизно на σ√t/√M - близько 1 при t = 1.",
        "Малюється щонайбільше 200 траєкторій, щоб графік лишався читабельним; показники й гістограми враховують "
        + "кожну траєкторію.",
        "Зміна S₀, σ, ν або T перетворює ті самі випадкові шоки; додаткові траєкторії додають нові шоки в кінці, а "
        + "нова кількість кроків розкладає ті самі шоки на новій часовій сітці.",
        "Графік траєкторій показує смугу з невеликим запасом довкола; ті кілька траєкторій, що виходять за нього, "
        + "обрізаються на краю. Розподіл охоплює область, де очікується 99.8 % цін за весь горизонт, а ціни поза нею "
        + "зараховуються до ◂ нижче і вище ▸, а не відкидаються.",
        "Накладання ГБР малюється лише для S₀ > 0: його волатильність σ/S₀ не визначена за нульової ціни.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "standard" => "Стандартний (S₀ = 100, σ = 20)",
        "drift-up" => "Дрейф угору (ν = 20)",
        "drift-down" => "Дрейф униз (ν = −20)",
        "near-zero" => "Біля нуля (S₀ = 20)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-path" => "Одна траєкторія - ще не розподіл",
        "try-scaling" => "Учетверо більше часу - вдвічі більший розкид",
        "try-negative-prices" => "Ціни можуть бути від’ємними",
        "try-gbm-agrees" => "Коротко і спокійно: моделі збігаються",
        "try-gbm-diverges" => "Довго і бурхливо: моделі розходяться",
        "try-increments" => "Будівельні блоки",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-path" =>
            "Одна траєкторія ціни за рік. Її показники дисперсії кажуть «Потрібно щонайменше 2 траєкторії.»: одна "
            + "траєкторія показує історію, а не розкид. Тепер потягніть «Траєкторії M» до 400: траєкторії розходяться "
            + "віялом усередині смуги, і показники починають наближатися до своєї теорії.",
        "try-scaling" =>
            "400 траєкторій за чотири роки. Смуга закінчується на ±80 навколо S₀ - удвічі ширше за ±40 одного року. "
            + "Потягніть T між 1 і 4: ті самі траєкторії розтягуються, а смуга розширюється як √T.",
        "try-negative-prices" =>
            "S₀ = 20 і σ = 20 за п’ять років. Приблизно третина траєкторій закінчується нижче 0, близько до "
            + "P(S_T < 0) ≈ 0.33. Модель Башельє не має нижньої межі на нулі.",
        "try-gbm-agrees" =>
            "З σ = 5 за три місяці кожен геометричний двійник майже накриває свою траєкторію: на короткому горизонті з "
            + "малою волатильністю дві моделі майже однакові.",
        "try-gbm-diverges" =>
            "S₀ = 40 і σ = 20 за п’ять років. Приблизно кожна п’ята траєкторія за Башельє закінчується нижче 0, "
            + "P(S_T < 0) ≈ 0.19, тоді як кожен геометричний двійник лишається вище 0, а найвищі виходять за верхній "
            + "край графіка.",
        "try-increments" =>
            "Шоки Z за кожною траєкторією порівняно зі стандартним нормальним розподілом, а також середнє й дисперсія W "
            + "у часі порівняно з 0 і t: броунівський рух складається з незалежних нормальних кроків, дисперсії яких "
            + "у сумі дають t.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "Початкова ціна S₀",
        Lab08.VolatilityId => "Волатильність σ (ціна/√рік)",
        Lab08.DriftId => "Дрейф ν (ціна/рік)",
        Lab08.HorizonId => "Горизонт T (роки)",
        Lab08.StepsId => "Кроки K",
        Lab08.PathsId => "Траєкторії M",
        Lab08.GbmId => "Накладання ГБР",
        Lab08.IncrementsId => "Показати прирости",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "S₀",
        Lab08.VolatilityId => "σ",
        Lab08.DriftId => "ν",
        Lab08.HorizonId => "T",
        Lab08.StepsId => "K",
        Lab08.PathsId => "M",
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
    public override string Time => "Час";

    /// <inheritdoc />
    public override string TimeTooltip => "Час, що минув, і горизонт T.";

    /// <inheritdoc />
    public override string TimeProgress(double t, double horizon) => $"{Years(t)} / {Years(horizon)} року";

    /// <inheritdoc />
    public override string StepOfSteps(long k, long steps) =>
        $"крок {NumberFormat.Integer(k)} з {NumberFormat.Integer(steps)}";

    /// <inheritdoc />
    public override string MeanPrice => "Середня ціна";

    /// <inheritdoc />
    public override string MeanPriceTooltip => "Середнє Sₜ за всіма M траєкторіями.";

    /// <inheritdoc />
    public override string VarianceOfPrices => "Дисперсія цін";

    /// <inheritdoc />
    public override string VarianceOfPricesUnit => "ціна²";

    /// <inheritdoc />
    public override string VarianceOfPricesTooltip =>
        "Вибіркова дисперсія Sₜ за всіма M траєкторіями, з діленням на M − 1.";

    /// <inheritdoc />
    public override string MeanOfW => "Середнє W";

    /// <inheritdoc />
    public override string MeanOfWTooltip => "Середнє броунівського руху Wₜ за всіма M траєкторіями.";

    /// <inheritdoc />
    public override string VarianceOfW => "Дисперсія W";

    /// <inheritdoc />
    public override string VarianceOfWUnit => "роки";

    /// <inheritdoc />
    public override string VarianceOfWTooltip => "Вибіркова дисперсія Wₜ за всіма M траєкторіями.";

    /// <inheritdoc />
    public override string ShareBelowZero => "Частка нижче 0";

    /// <inheritdoc />
    public override string ShareBelowZeroTooltip => "Частка з M траєкторій, ціна яких зараз нижча за 0.";

    /// <inheritdoc />
    public override string PathsBelowZero(long count, long paths) =>
        PathsProgress(count, paths) + " нижче 0";

    /// <inheritdoc />
    public override string NegativeProbabilityTooltip => "Φ(−(S₀ + νt)/(σ√t)), 0 при t = 0.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab08Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.NegativeShare.IsDefined
            ? $", {PathsProgress(snapshot.NegativeCount, snapshot.Paths)}"
            : string.Empty;

        return $"{Years(theory.TimeAt(k))} / {Years(theory.Horizon)} року. "
            + $"{MeanPrice} {NumberFormat.EstimateSpoken(snapshot.PriceMean, Powers)}, "
            + $"{ExpectedPrice} {NumberFormat.RealSpoken(theory.PriceMeanAt(k), Powers)}. "
            + $"{VarianceOfPrices} {NumberFormat.EstimateSpoken(snapshot.PriceVariance, Powers)}, "
            + $"{PriceVariance} {NumberFormat.RealSpoken(theory.PriceVarianceAt(k), Powers)}. "
            + $"{ShareBelowZero} {NumberFormat.EstimateSpoken(snapshot.NegativeShare, Powers)}{counts}, "
            + $"{NegativeProbability} {NumberFormat.RealSpoken(theory.NegativeShareAt(k), Powers)}.";
    }

    /// <inheritdoc />
    public override string StripMean => "Середнє | теорія";

    /// <inheritdoc />
    public override string StripBelowZero => "Нижче 0 | теорія";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Змодельовані траєкторії цін у часі із середнім і смугою двох стандартних відхилень";

    /// <inheritdoc />
    public override string DistributionChartLabel =>
        "Розподіл цін у поточний момент порівняно з нормальною щільністю";

    /// <inheritdoc />
    public override string IncrementsChartLabel => "Гістограма шоків порівняно зі стандартним нормальним розподілом";

    /// <inheritdoc />
    public override string MomentsChartLabel => "Середнє і дисперсія броунівського руху в часі порівняно з 0 і t";

    /// <inheritdoc />
    public override string CanvasLabel => "Траєкторії цін, їхній розподіл і їхні шоки";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab08Parameters parameters, double mean, long belowZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab08Theory.For(parameters);
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var s0 = NumberFormat.Prose.Plain(parameters.InitialPrice);
        var horizon = Years(parameters.Horizon);
        var one = parameters.Paths == 1;

        if (k < 1)
        {
            return $"Час ще не минув: {m} {PathsWord(parameters.Paths)} ціни{(one ? ", у точці" : ", усі в точці")} "
                + $"S₀ = {s0}. Середнє і смугу накреслено на горизонті {horizon} року."
                + GbmUndefinedSentence(parameters);
        }

        var t = Years(theory.TimeAt((int)k));
        var drawn = parameters.Paths > DrawnPaths
            ? $"накреслено перші {NumberFormat.Prose.Integer(DrawnPaths)}, "
            : string.Empty;
        var gbm = parameters.ShowGbm && theory.GbmVolatility.IsDefined
            ? (one ? ", з її геометричним двійником" : ", кожна зі своїм геометричним двійником")
            : string.Empty;
        var increments = parameters.ShowIncrements ? ", а також шоки й моменти W" : string.Empty;
        var simulated = Plural(parameters.Paths, "змодельована траєкторія", "змодельовані траєкторії", "змодельованих траєкторій");
        return $"{m} {simulated} ціни від S₀ = {s0}, пройдено {t} з {horizon} року, з волатильністю "
            + $"σ = {NumberFormat.Prose.Plain(parameters.Volatility)} і дрейфом ν = "
            + $"{NumberFormat.Prose.Plain(parameters.Drift)}; {drawn}із середнім S₀ + νt і смугою двох стандартних "
            + $"відхилень{gbm}. При t = {t} {(one ? "її" : "їхнє")} середнє становить {NumberFormat.Prose.Real(mean)} проти "
            + $"{NumberFormat.Prose.Real(theory.PriceMeanAt((int)k))}, а {NumberFormat.Prose.Integer(belowZero)} з "
            + $"{m} {(one ? "перебуває" : "перебувають")} нижче 0. Нижче - розподіл {(one ? "її ціни" : "їхніх цін")} "
            + $"порівняно з нормальною щільністю{increments}.{GbmUndefinedSentence(parameters)}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        var t = Years(Lab08Theory.For(parameters).TimeAt((int)k));
        var steps = parameters.Steps % 10 == 1 && parameters.Steps % 100 != 11 ? "кроку" : "кроків";
        return $"Забагато кроків, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{PathsWord(parameters.Paths)} з {NumberFormat.Prose.Integer(parameters.Steps)} {steps} "
            + $"{(one ? "обчислюється" : "обчислюються")} у вашому браузері. Тим часом показано середнє і смугу, а також "
            + $"нормальну щільність при t = {t}.{GbmUndefinedSentence(parameters)}";
    }

    /// <inheritdoc />
    public override string LegendPathsGroup => "Траєкторії";

    /// <inheritdoc />
    public override string LegendHighlight => "Траєкторія 1 (виділена)";

    /// <inheritdoc />
    public override string LegendOtherPaths => "Інші траєкторії";

    /// <inheritdoc />
    public override string LegendGbmTwins => "Двійники ГБР (пунктир)";

    /// <inheritdoc />
    public override string LegendMeanLine => "Середнє S₀ + νt (пунктир)";

    /// <inheritdoc />
    public override string LegendBand => "Смуга ± 2σ√t (затінена)";

    /// <inheritdoc />
    public override string LegendDistributionGroup => "Розподіл";

    /// <inheritdoc />
    public override string LegendPriceBars => "Траєкторії за кожною ціною (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendNormalDensity => "Нормальна щільність (пунктир)";

    /// <inheritdoc />
    public override string LegendBelowZero => "Нижче 0 (підфарбовано)";

    /// <inheritdoc />
    public override string LegendIncrementsGroup => "Прирости";

    /// <inheritdoc />
    public override string LegendShockBars => "Шоки (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendStandardNormal => "N(0, 1) (пунктир)";

    /// <inheritdoc />
    public override string LegendMomentLines => "Var(Wₜ) і середнє Wₜ (лінії)";

    /// <inheritdoc />
    public override string LegendMomentTheory => "t і 0 (пунктир)";

    /// <inheritdoc />
    public override string PathsAxisX => "Час t (роки)";

    /// <inheritdoc />
    public override string PathsAxisY => "Ціна S";

    /// <inheritdoc />
    public override string DistributionHeading => "Розподіл Sₜ";

    /// <inheritdoc />
    public override string IncrementsHeading => "Шоки Z";

    /// <inheritdoc />
    public override string MomentsHeading => "Моменти Wₜ";

    /// <inheritdoc />
    public override string DistributionAxisX => "Ціна S";

    /// <inheritdoc />
    public override string DistributionAxisY => "Щільн.";

    /// <inheritdoc />
    public override string IncrementsAxisX => "Шок Z";

    /// <inheritdoc />
    public override string IncrementsAxisY => "Щільність";

    /// <inheritdoc />
    public override string MomentsAxisX => "Час t (роки)";

    /// <inheritdoc />
    public override string MomentsAxisY => "Середнє і дисперсія Wₜ (√рік, рік)";

    /// <inheritdoc />
    public override string ShowingPathsTemplate => "Показано 200 з {0} траєкторій";

    /// <inheritdoc />
    public override string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <inheritdoc />
    public override string GbmUndefinedCaption => "Накладання ГБР потребує S₀ > 0.";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} вище ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string DistributionCaptionTemplate => "При t = {0} року, крок {1} з {2}";

    /// <inheritdoc />
    public override string DistributionCaption(double t, long k, long steps) =>
        string.Format(
            CultureInfo.InvariantCulture,
            DistributionCaptionTemplate,
            Years(t),
            NumberFormat.Prose.Plain(k),
            NumberFormat.Prose.Plain(steps));

    /// <inheritdoc />
    public override string NoStepsYet => "Кроків ще немає.";

    /// <inheritdoc />
    public override string MeanLineLabel => "середнє Wₜ";

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} кроків";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + " " + Plural(total, "крок", "кроки", "кроків");

    // "125 / 400 траєкторій", "0 / 1 траєкторія": the count of paths with its noun, agreeing with the total.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + " " + PathsWord(paths);

    // "траєкторія" after a count ending in 1 (not 11), "траєкторії" after 2-4 (not 12-14), "траєкторій" otherwise.
    private static string PathsWord(long count) => Plural(count, "траєкторія", "траєкторії", "траєкторій");

    // The Ukrainian noun form after a count: one (1, 21, ...), few (2-4, 22-24, ...) or many.
    private static string Plural(long count, string one, string few, string many) =>
        (count % 10, count % 100) switch
        {
            (1, not 11) => one,
            ( >= 2 and <= 4, < 12 or > 14) => few,
            _ => many,
        };

    // The summary's closing sentence while the overlay is on and undefined, after a space; empty otherwise.
    private string GbmUndefinedSentence(Lab08Parameters parameters) =>
        GbmReason(parameters) is { } reason ? $" {reason}" : string.Empty;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
