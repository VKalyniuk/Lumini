using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB04's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab04TextUk : Lab04Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Беріть вибірку за вибіркою з нормальної генеральної сукупності, будуйте за кожною довірчий інтервал і "
        + "рахуйте, як часто інтервали покривають справжнє середнє, - і побачте, чому вибіркову дисперсію ділять "
        + "на n − 1.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "У 1930-х роках статистики зазвичай подавали оцінку разом із межами похибки навколо неї, але що саме "
        + "означають ці межі, було предметом суперечок. Вільям Госсет (William Gosset), який публікувався під "
        + "псевдонімом «Стьюдент» (Student), ще 1908 року показав, як урахувати додаткову невизначеність, коли сам "
        + "розкид оцінюють за малою вибіркою, - це t Стьюдента, яке пропонує лабораторія. Рональд Фішер (Ronald "
        + "Fisher) тлумачив такі діапазони як фідуціальні ймовірності щодо самого невідомого значення, і багатьом це "
        + "тлумачення було важко точно сформулювати.",
        "Єжи Нейман (Jerzy Neyman), польський статистик, який тоді працював в Університетському коледжі Лондона, "
        + "надав цим межам зміст, що не потребує жодних припущень про невідоме значення. У його статті 1937 року "
        + "довірчий інтервал - це правило, яке будує інтервал за даними так, щоб у повторних вибірках він покривав "
        + "справжнє значення із заданою частотою, наприклад 95 разів зі 100. Обіцянка стосується методу, а не "
        + "окремого інтервалу: щойно інтервал обчислено, він або покриває справжнє середнє, або ні.",
        "1938 року Нейман переїхав до Берклі й створив там одну з провідних кафедр статистики. Його частотне "
        + "тлумачення стало стандартним у підручниках і в поданні результатів, хоча сприймати його як імовірність "
        + "щодо невідомого значення - досі поширена помилка. Лабораторія будує інтервал за інтервалом з нових "
        + "вибірок, тож можна спостерігати, як частка інтервалів, що покривають справжнє середнє, усталюється поблизу "
        + "обраного рівня довіри, і бачити, як наївні інтервали z не дотягують на малих вибірках.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожне повторення бере n спостережень з нормальної генеральної сукупності N(μ, σ²) і лише за цими значеннями "
        + "будує інтервал x̄ ± q·s/√n для середнього. Великий графік складає в стос останні 100 інтервалів, найновіший "
        + "угорі, навколо пунктирної вертикальної лінії на справжньому μ. Інтервал, що містить μ, покриває його і "
        + "має зелений колір; той, що не містить, - промах: його накреслено рожевим і позначено в колонці промахів. "
        + "Перший менший графік - поточне покриття: частка всіх завершених інтервалів, що покривають μ, порівняно з "
        + "теоретичним покриттям і його смугою. Другий - поточне середнє двох оцінок дисперсії, s²ₙ₋₁ і s²ₙ, "
        + "порівняно з σ² і (n − 1)σ²/n. Поруч із графіками кожен показник стоїть біля своєї теорії.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Візьміть n незалежних спостережень з нормального розподілу із середнім μ і стандартним відхиленням σ. "
        + "Вибіркове середнє x̄ оцінює μ, а вибіркове стандартне відхилення s з діленням на n − 1 оцінює σ. Інтервал "
        + "x̄ ± q·s/√n будується лише за даними: він ніколи не використовує μ чи σ. Якщо q - квантиль t Стьюдента "
        + "t₁₋α/₂, n−1, процедура покриває μ з імовірністю рівно 1 − α, хоч би якими були n, μ і σ.";

    /// <inheritdoc />
    public override string TheoryProcedure =>
        "Рівень довіри - це обіцянка щодо процедури, а не щодо одного інтервалу. До отримання значень інтервал, "
        + "побудований у такий спосіб, міститиме μ з імовірністю 1 − α. Щойно його побудовано, завершений інтервал "
        + "або містить μ, або ні - кожен у стосі або покриває, або промахується, і жоден не правильний на 95 %. "
        + "1 − α описує процедуру на повторних вибірках: у довгостроковій перспективі приблизно така частка "
        + "інтервалів покриває μ, і саме це показує поточне покриття.";

    /// <inheritdoc />
    public override string TheoryTAgainstZ =>
        "Чому t, а не z. s оцінюють за тими самими n значеннями, і воно часто менше за σ, тож x̄ ± z·s/√n надто часто "
        + "виявляється надто вузьким. Квантиль t більший за z якраз настільки, щоб це компенсувати. Наївний інтервал "
        + "найбільше не дотягує за малих n - за n = 3 і 0.95 його покриття становить близько 0.81, - і розрив "
        + "зникає, коли n зростає, а s наближається до σ.";

    /// <inheritdoc />
    public override string TheoryVariance =>
        "Оцінювання дисперсії. Графік зміщення усереднює дві оцінки σ² за повтореннями. Ділення на n − 1 дає s²ₙ₋₁, "
        + "середнє якої наближається до σ²: ця оцінка незміщена. Ділення на n дає s²ₙ, середнє якої наближається до "
        + "(n − 1)σ²/n - трохи замало, бо відхилення вимірюють від x̄, яке лежить ближче до даних, ніж μ. Це середні "
        + "точкових оцінок, а не інтервал: лабораторія не будує довірчого інтервалу для σ², бо для нього потрібна "
        + "інша процедура.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryProcedure, TheoryTAgainstZ, TheoryVariance];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Покриття - це частка в довгостроковій перспективі. За r інтервалів воно коливається навколо теоретичного "
        + "значення приблизно на √(c(1 − c)/r): за r = 200 і 0.95 це близько 0.015, тож запуск, що закінчується на "
        + "0.93 чи 0.97, - звичайна справа. Смуга показує, наскільки далеко зазвичай сягають коливання, і на перших "
        + "кількох повтореннях вона широка.",
        "Інтервал t тут точний, бо значення нормальні. Для інших генеральних сукупностей його покриття лише "
        + "наближене, найкраще за великих n; ця лабораторія бере значення лише з нормальної сукупності.",
        "Стос показує останні 100 інтервалів. Покриття і всі показники враховують усі завершені інтервали.",
        "Інтервал, ширший за графік, доходить до його краю і закінчується стрілкою. За n = 2 квантиль t великий - "
        + "12.71 за 0.95, 636.6 за 0.999, - тож більшість інтервалів виходить за межі графіка: ось як мало можуть "
        + "сказати два значення.",
        "μ і σ тут відомі лише для того, щоб лабораторія могла оцінити кожен інтервал. На практиці вони невідомі, і "
        + "один інтервал з однієї вибірки - це все, що у вас є.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "conf-90" => "Рівень довіри 90 %",
        "conf-95" => "Рівень довіри 95 %",
        "conf-99" => "Рівень довіри 99 %",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-drag-confidence" => "Потягніть рівень довіри",
        "try-move-mu-sigma" => "μ і σ не мають значення",
        "try-naive-z" => "Наївне z не дотягує",
        "try-large-n" => "Великі вибірки приховують помилку",
        "try-bias-small-n" => "Чому ділити на n − 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-drag-confidence" =>
            "Повільно потягніть «Рівень довіри 1 − α» вниз до 0.5 і вгору до 0.999. Кожен інтервал розтягується чи "
            + "стискається навколо свого x̄ і змінює колір саме тоді, коли один з його кінців проходить через μ. "
            + "Значення не змінюються ніколи - змінюється лише q.",
        "try-move-mu-sigma" =>
            "Потягніть μ або σ. Значення та інтервали разом зсуваються й розтягуються, а коли ви відпустите повзунок, "
            + "графік повернеться до тієї самої картини. Покриття не змінюється зовсім: якщо вимірювати від μ в "
            + "одиницях σ, кожне повторення лишається тим самим. Процедура спирається на центральну статистику.",
        "try-naive-z" =>
            "Кожне повторення має лише 3 значення, а інтервал використовує z₁₋α/₂ = 1.96 так, ніби s - це σ. s часто "
            + "замале, тож інтервали надто вузькі й промахуються набагато частіше: теоретичне покриття становить "
            + "близько 0.81, а не 0.95. Перемкніть «Метод» на «t Стьюдента»: ті самі значення дають ширші інтервали, і "
            + "покриття повертається до 0.95.",
        "try-large-n" =>
            "Зі 100 значеннями в кожному повторенні s близьке до σ, і теоретичне покриття наївного інтервалу z становить "
            + "близько 0.947 - майже 0.95. Помилка, яка шкодила за n = 3, майже зникає, тому інтервали z поширені для "
            + "великих вибірок.",
        "try-bias-small-n" =>
            "За n = 2 зміщення найбільше. Стежте за графіком зміщення: середнє s²ₙ₋₁ усталюється біля σ², а середнє "
            + "s²ₙ - біля його половини, (n − 1)σ²/n = σ²/2. Ділення на n − 1 компенсує те, що розкид вимірюють від "
            + "x̄, а не від μ.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string MethodStudentT => "t Стьюдента";

    /// <inheritdoc />
    public override string MethodNaiveZ => "Наївне z";

    /// <inheritdoc />
    public override string MethodName(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodStudentT,
        Lab04Method.NaiveZ => MethodNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string MethodHelperStudentT => "q = t₁₋α/₂, n−1 - враховує, що σ оцінюється через s.";

    /// <inheritdoc />
    public override string MethodHelperNaiveZ => "q = z₁₋α/₂ - розглядає s так, ніби це σ.";

    /// <inheritdoc />
    public override string MethodHelper(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodHelperStudentT,
        Lab04Method.NaiveZ => MethodHelperNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab04.MuId => "Середнє μ",
        Lab04.SigmaId => "Станд. відхилення σ",
        Lab04.ObservationsId => "Спостережень у повторенні n",
        Lab04.ConfidenceId => "Рівень довіри 1 − α",
        Lab04.MethodId => "Метод",
        Lab04.ReplicatesId => "Повторення R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab04.MuId => "μ",
        Lab04.SigmaId => "σ",
        Lab04.ObservationsId => "n",
        Lab04.ConfidenceId => "1 − α",
        Lab04.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"n × R = {NumberFormat.Prose.WorkTotal(observations * replicates)} значень";
    }

    /// <inheritdoc />
    public override string NeedsOneReplicate => "Потрібне щонайменше 1 повторення.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicate,
        NeedsAtLeastObservations needs =>
            $"Потрібно щонайменше {NumberFormat.Prose.Integer(needs.Count)} {ReplicatesWord(needs.Count)}.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string LegendStackGroup => "Стос інтервалів";

    /// <inheritdoc />
    public override string LegendCovers => "Інтервал, що покриває μ";

    /// <inheritdoc />
    public override string LegendMisses => "Інтервал, що не покриває μ (позначено в колонці промахів)";

    /// <inheritdoc />
    public override string LegendMu => "Справжнє середнє μ (пунктирна)";

    /// <inheritdoc />
    public override string LegendChevron => "Інтервал за краєм графіка (стрілка)";

    /// <inheritdoc />
    public override string LegendCoverageGroup => "Поточне покриття";

    /// <inheritdoc />
    public override string LegendRunningCoverage => "Поточне покриття (суцільна)";

    /// <inheritdoc />
    public override string LegendTheoreticalCoverage => "Теоретичне покриття (пунктирна)";

    /// <inheritdoc />
    public override string LegendBand => "Смуга ≈ 95 % (нормальне наближення)";

    /// <inheritdoc />
    public override string LegendNominal => "Номінальне 1 − α (тонка лінія)";

    /// <inheritdoc />
    public override string LegendBiasGroup => "Зміщення оцінок";

    /// <inheritdoc />
    public override string LegendUnbiased => "Середнє s²ₙ₋₁ (товста)";

    /// <inheritdoc />
    public override string LegendBiased => "Середнє s²ₙ (тонка)";

    /// <inheritdoc />
    public override string LegendVariance => "σ² (пунктирна)";

    /// <inheritdoc />
    public override string LegendBiasedExpectation => "(n − 1)σ²/n (крапкова)";

    /// <inheritdoc />
    public override string StackChartLabel => "Довірчі інтервали останніх повторень навколо справжнього середнього μ";

    /// <inheritdoc />
    public override string CoverageChartLabel => "Поточне покриття інтервалів порівняно з теоретичним покриттям";

    /// <inheritdoc />
    public override string BiasChartLabel => "Поточні середні двох оцінок дисперсії порівняно з σ² і (n − 1)σ²/n";

    /// <inheritdoc />
    public override string CanvasLabel => "Довірчі інтервали, їхнє поточне покриття та оцінки дисперсії";

    /// <inheritdoc />
    public override string ChartSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, long covered, double coverage)
    {
        var draws = $"{NumberFormat.Prose.Integer(observations)} {DrawsWord(observations)} за рівня довіри "
            + $"{NumberFormat.Prose.Real(confidence)} {SummaryQuantile(method)}";
        var c = NumberFormat.Prose.Real(coverage);
        if (r < 1)
        {
            return $"Інтервалів ще немає: {NumberFormat.Prose.Progress(r, replicates)} {ReplicatesWord(replicates)}, "
                + $"кожне з {draws}. Нижче - теоретичне покриття {c} з його смугою та лінії дисперсії σ² і (n − 1)σ²/n.";
        }

        var shown = Math.Min(r, Lab04.IntervalStackSize);
        return $"Останні {NumberFormat.Prose.Integer(shown)} з {NumberFormat.Prose.Progress(r, replicates)} довірчих "
            + $"інтервалів, кожен з {draws}, у вигляді горизонтальних відрізків навколо пунктирної вертикальної лінії на "
            + $"μ; {NumberFormat.Prose.Integer(covered)} з {NumberFormat.Prose.Integer(r)} покривають μ, а кожен промах "
            + $"позначено в колонці промахів. Нижче - поточне покриття порівняно з теоретичним покриттям {c} і його "
            + "смугою, а також поточні середні s²ₙ₋₁ і s²ₙ порівняно з σ² і (n − 1)σ²/n.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, double coverage)
    {
        return $"Забагато значень, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Progress(r, replicates)} "
            + $"{ReplicatesWord(replicates)}, кожне з {NumberFormat.Prose.Integer(observations)} {DrawsWord(observations)} "
            + $"за рівня довіри {NumberFormat.Prose.Real(confidence)} {SummaryQuantile(method)}, обчислюються у вашому "
            + $"браузері. Нижче - теоретичне покриття {NumberFormat.Prose.Real(coverage)} з його смугою та лінії "
            + "дисперсії σ² і (n − 1)σ²/n.";
    }

    /// <inheritdoc />
    public override string StripCoverage => "Покриття | теорія";

    /// <inheritdoc />
    public override string StripWidth => "Ширина | E[ширина]";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab04Snapshot snapshot, long replicates)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var counts = snapshot.Completed >= 1 ? $", {CoverageCounts(snapshot.Covered, snapshot.Completed)}" : string.Empty;
        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{Coverage} {NumberFormat.EstimateSpoken(snapshot.Coverage, Powers)}{counts}, "
            + $"{TheoreticalCoverage} {NumberFormat.RealSpoken(theory.Coverage, Powers)}. "
            + $"{MeanWidth} {NumberFormat.EstimateSpoken(snapshot.MeanWidth, Powers)}, "
            + $"{ExpectedWidth} {NumberFormat.RealSpoken(theory.ExpectedWidth, Powers)}. "
            + $"{MeanUnbiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanUnbiasedVariance, Powers)}, "
            + $"{Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}. "
            + $"{MeanBiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanBiasedVariance, Powers)}, "
            + $"{ExpectedBiasedVariance} {NumberFormat.RealSpoken(theory.ExpectedBiasedVariance, Powers)}.";
    }

    /// <inheritdoc />
    public override string Replicates => "Повторення";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Повторення, обчислені досі, з R. Кожне бере n спостережень і будує один інтервал.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + " " + ReplicatesWord(total);

    /// <inheritdoc />
    public override string Coverage => "Покриття";

    /// <inheritdoc />
    public override string CoverageTooltip => "Частка завершених інтервалів, що містять μ, включно з кінцями.";

    /// <inheritdoc />
    public override string CoverageCounts(long covered, long completed) =>
        NumberFormat.Progress(covered, completed) + " покривають μ";

    /// <inheritdoc />
    public override string TheoreticalCoverage => "Теоретичне покриття";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltipStudentT =>
        "З квантилем t процедура покриває μ з імовірністю рівно 1 − α за будь-яких n, μ і σ.";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltipNaiveZ =>
        "З квантилем z і оціненим σ процедура покриває μ з імовірністю 2·F_t,n−1(z₁₋α/₂) − 1, меншою за 1 − α; "
        + "розрив зникає зі зростанням n.";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltip(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => TheoreticalCoverageTooltipStudentT,
        Lab04Method.NaiveZ => TheoreticalCoverageTooltipNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string MeanWidth => "Середня ширина";

    /// <inheritdoc />
    public override string MeanWidthTooltip => "Середня довжина завершених інтервалів: верхня межа мінус нижня.";

    /// <inheritdoc />
    public override string ExpectedWidth => "E[ширина]";

    /// <inheritdoc />
    public override string ExpectedWidthTooltip =>
        "Очікувана довжина одного інтервалу, 2·q·σ·c₄(n)/√n. c₄(n) враховує, що s у середньому трохи менше за σ.";

    /// <inheritdoc />
    public override string MeanUnbiasedVariance => "Середнє s²ₙ₋₁";

    /// <inheritdoc />
    public override string MeanUnbiasedVarianceTooltip => "Середнє за повтореннями вибіркової дисперсії з діленням на n − 1.";

    /// <inheritdoc />
    public override string VarianceTooltip =>
        "Справжня дисперсія. Ділення на n − 1 робить вибіркову дисперсію незміщеною: її середнє наближається до σ².";

    /// <inheritdoc />
    public override string MeanBiasedVariance => "Середнє s²ₙ";

    /// <inheritdoc />
    public override string MeanBiasedVarianceTooltip => "Середнє за повтореннями вибіркової дисперсії з діленням на n.";

    /// <inheritdoc />
    public override string ExpectedBiasedVarianceTooltip =>
        "Що в середньому дає ділення на n: замало на множник (n − 1)/n.";

    /// <inheritdoc />
    public override string StackAxisX => "Значення x";

    /// <inheritdoc />
    public override string StackAxisY => "Повторення, найновіші вгорі";

    /// <inheritdoc />
    public override string CoverageAxisX => "Повторення r";

    /// <inheritdoc />
    public override string CoverageAxisY => "Покриття";

    /// <inheritdoc />
    public override string BiasAxisX => "Повторення r";

    /// <inheritdoc />
    public override string BiasAxisY => "Дисперсія";

    /// <inheritdoc />
    public override string CoverageHeading => "Поточне покриття";

    /// <inheritdoc />
    public override string BiasHeading => "Зміщення оцінок";

    /// <inheritdoc />
    public override string MissLabel => "промах";

    /// <inheritdoc />
    public override string SubsetNoteTemplate => "Останні 100 з {0} інтервалів";

    /// <inheritdoc />
    public override string SubsetNote(long completed) =>
        string.Format(CultureInfo.InvariantCulture, SubsetNoteTemplate, NumberFormat.Prose.Plain(completed));

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} повторень";

    // The quantile inside the summary, after the confidence.
    private static string SummaryQuantile(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => "з квантилем t Стьюдента",
        Lab04Method.NaiveZ => "з наївним квантилем z",
        _ => throw Unknown(nameof(method), method),
    };

    // "повторення" after a count ending in 1-4 (not 11-14), "повторень" otherwise.
    private static string ReplicatesWord(long count) => (count % 10, count % 100) switch
    {
        ( >= 1 and <= 4, not (>= 11 and <= 14)) => "повторення",
        _ => "повторень",
    };

    // "з 1 значення", "з 21 значення"; "з 3 значень", "з 10 значень".
    private static string DrawsWord(long count) => count % 10 == 1 && count % 100 != 11 ? "значення" : "значень";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
