using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB05's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab05TextUk : Lab05Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Перевірте гіпотезу про середнє на вибірці за вибіркою, порахуйте, як часто істинну гіпотезу все одно "
        + "відхиляють, і з’ясуйте, що означають рівень значущості, потужність і сім’ї тестів.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Тести значущості в тому вигляді, як їх виклав Рональд Фішер (Ronald Fisher) у своїй книзі 1925 року для "
        + "дослідників, ставили одне запитання: чи були б дані несподіваними, якби гіпотеза була істинною? Досить "
        + "мала ймовірність свідчила проти гіпотези. Але тест, побудований лише так, нічого не каже про те, що "
        + "відбувається, коли гіпотеза хибна, а різні тести тієї самої гіпотези могли розходитися, і для вибору між "
        + "ними не було жодного правила, крім уявлення статистика про те, що розумно.",
        "Єжи Нейман (Jerzy Neyman) і Егон Пірсон (Egon Pearson), син Карла Пірсона (Karl Pearson), шукали відповідь "
        + "із кінця 1920-х років - листуючись і під час поїздок між Варшавою та Лондоном. У їхній статті 1933 року "
        + "тест може помилитися двома способами: відхилити істинну гіпотезу - частоту такої помилки заздалегідь "
        + "фіксує рівень значущості - і зберегти хибну. Потужність тесту - це ймовірність відхилити гіпотезу, коли "
        + "істинна задана альтернатива. Їхня лема показує, який тест має найбільшу потужність за заданого рівня "
        + "значущості, порівнюючи, наскільки правдоподібні дані за кожної з гіпотез.",
        "Їхній підхід став основою планування експериментів - від вибору вибірки, достатньо великої для потрібної "
        + "потужності, до клінічних випробувань, у яких обидві частоти помилок фіксують ще до початку. Фішер його "
        + "відкинув, і суперечка між двома підходами тривала десятиліттями; сучасні підручники часто їх змішують. "
        + "Лабораторія виконує багато тестів тієї самої гіпотези, тож видно, як частка хибних відхилень збігається з "
        + "рівнем значущості, коли ефекту немає, і як потужність зростає з обсягом даних.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожне повторення бере n нових спостережень із нормальної сукупності N(μ, σ²) і перевіряє гіпотезу "
        + "H₀: μ = μ₀ за відомого σ. Великий графік збирає статистики тесту Z усіх досі виконаних тестів у стовпці - на "
        + "тлі пунктирної кривої N(0, 1), за якою розподілена Z, коли H₀ істинна, і крапкової кривої N(Δ, 1), за якою "
        + "вона розподілена за справжнього μ. Заштриховані хвости за критичними значеннями ±z₁₋α/₂ - це критичні "
        + "області: тест, у якого Z потрапляє туди, відхиляє H₀. Крива потужності нижче показує ймовірність "
        + "відхилення за кожного справжнього середнього, а поточне μ позначено його емпіричною частотою відхилень. "
        + "Графік сімей групує послідовні тести в сім’ї по m і заповнює кожну сім’ю, у якій є хоча б одне "
        + "відхилення. Поруч із графіками кожен показник стоїть біля своєї теорії.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Візьміть n незалежних спостережень із нормального розподілу із середнім μ і відомим стандартним "
        + "відхиленням σ та перевірте гіпотезу H₀: μ = μ₀. Статистика Z = √n·(x̄ − μ₀)/σ має стандартний нормальний "
        + "розподіл N(0, 1), коли H₀ істинна, і N(Δ, 1) з Δ = √n·(μ − μ₀)/σ, коли ні. Двосторонній тест рівня α "
        + "відхиляє H₀, коли |Z| > z₁₋α/₂ (це критичне значення); для α = 0.05 воно приблизно дорівнює 1.96.";

    /// <inheritdoc />
    public override string TheoryPower =>
        "Потужність - це ймовірність відхилити H₀, коли вона хибна. За фіксованого α вона залежить лише від "
        + "Δ = √n·(μ − μ₀)/σ: більший ефект, більше спостережень або менше σ зсувають N(Δ, 1) далі від H₀ і "
        + "підвищують її. За орієнтирами Коена (Cohen) ефект d = (μ − μ₀)/σ величиною 0.2 вважається малим, 0.5 - "
        + "середнім, а 0.8 - великим; за n = 25 і α = 0.05 їхня потужність становить приблизно 0.17, 0.71 і 0.98. За "
        + "μ = μ₀ крива потужності торкається α: там кожне відхилення хибне.";

    /// <inheritdoc />
    public override string TheoryFamilies =>
        "Один тест і багато тестів. α - це рівень одного тесту: коли H₀ істинна, окремий тест відхиляє її з "
        + "імовірністю α. Виконайте m незалежних тестів істинних гіпотез - і ймовірність, що хоча б один із них "
        + "відхилить свою, дорівнює 1 − (1 − α)ᵐ: приблизно 0.64 для 20 тестів при α = 0.05. У сім’ї тестів хибне "
        + "відхилення - радше правило, ніж виняток, тому й існують поправки: поправка Бонферроні (Bonferroni), "
        + "наприклад, перевіряє кожну гіпотезу на рівні α/m.";

    /// <inheritdoc />
    public override string TheoryPValue =>
        "p-значення тесту, 2·Φ(−|Z|), - це ймовірність, якби H₀ була істинною, отримати статистику, віддалену від 0 "
        + "щонайменше так само, як спостережена. Тест відхиляє H₀ саме тоді, коли p < α. p-значення - це не "
        + "ймовірність того, що H₀ істинна. Коли H₀ істинна, p з однаковою ймовірністю потрапляє будь-куди між 0 і 1, "
        + "тож p-значення, менше за 0.05, суто випадково трапляється приблизно в одному тесті з двадцяти.";

    /// <inheritdoc />
    public override string TheoryNewSample =>
        "Кожне повторення - це новий тест на новій вибірці: його n спостережень належать лише йому й ніколи не "
        + "діляться з іншим повторенням, тож частоти рахують окремі експерименти. Перевіряти одну вибірку, що "
        + "зростає, знову і знову, доки тест не відхилить гіпотезу, - так зване «підглядання» - це інша процедура, і "
        + "її частота хибних відхилень більша за α.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryPower, TheoryFamilies, TheoryPValue, TheoryNewSample];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Частоти - це частки в довгостроковій перспективі. За r тестів частота відхилень коливається навколо своєї "
        + "теорії приблизно на √(p(1 − p)/r): за r = 1 000 і α = 0.05 це близько 0.007, тож запуск, що закінчується "
        + "на 0.043 чи 0.058, - звичайна річ. За 50 сімей по 20 тестів частка сімей коливається приблизно на 0.07.",
        "Те, що H₀ не відхилено, не доводить, що вона істинна. Тест контролює, як часто відхиляють істинну H₀; коли "
        + "його потужність низька, він також здебільшого зберігає хибну H₀.",
        "Зміна n розширює власну вибірку кожного повторення замість того, щоб брати нову, тож картина змінюється "
        + "плавно. За кожного фіксованого n усі R тестів незалежні між собою, але тести, які ви бачите за n = 25 і "
        + "за n = 50, мають спільні значення і не є незалежними повтореннями одне одного.",
        "Графік охоплює заданий діапазон Z. Тести за його межами враховуються в ◂ нижче та вище ▸ і в кожному "
        + "показнику, а не відкидаються; за великого ефекту вся вибірка може лежати за межами осі, і тоді майже кожен "
        + "тест відхиляє H₀. Стовпець, що перетинає критичне значення, малюється обома кольорами з розділенням на "
        + "лінії; підрахунки беруться з власного рішення кожного тесту.",
        "Враховуються лише повні сім’ї. За r тестів і розміру сім’ї m є ⌊r/m⌋ повних сімей; тести після останньої з "
        + "них утворюють неповну сім’ю, яку показано пунктиром і не враховано в частці сімей.",
        "μ тут відоме лише для того, щоб лабораторія могла відрізнити хибне відхилення від правильного. На практиці "
        + "ви бачите результат одного тесту й не знаєте, якого він роду.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "no-effect" => "Без ефекту",
        "small-effect" => "Малий ефект (d = 0.2)",
        "medium-effect" => "Середній ефект (d = 0.5)",
        "large-effect" => "Великий ефект (d = 0.8)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-false-rejections" => "Ефекту немає, а відхилення є",
        "try-family-of-20" => "Сім’я з 20 тестів",
        "try-small-effect" => "Малий ефект легко пропустити",
        "try-grow-n" => "Більше даних - більша потужність",
        "try-alpha-tradeoff" => "Суворіше α коштує потужності",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-false-rejections" =>
            "Тут μ = μ₀, тож H₀ істинна, і кожне відхилення хибне. Приблизно 5 % із 1 000 тестів потрапляють за "
            + "критичні значення ±1.96, а частота хибних відхилень усталюється біля α = 0.05. Саме це й обіцяє α: як "
            + "часто відхиляють істинну H₀, - а не ймовірність того, що конкретне відхилення помилкове.",
        "try-family-of-20" =>
            "Ефекту, як і раніше, немає, але тепер це 2 000 тестів у 100 сім’ях по 20. Кожен тест відхиляє з "
            + "імовірністю 0.05, але сім’я має хоча б одне хибне відхилення з імовірністю 1 − 0.95²⁰, приблизно 0.64. "
            + "Стежте, як частка сімей усталюється біля 0.64, тоді як частота на один тест лишається біля 0.05. Потім "
            + "потягніть «Розмір сім’ї m»: за m = 1 обидві збігаються, а за m = 100 теорія дає приблизно 0.99.",
        "try-small-effect" =>
            "Тепер μ = 0.2, малий ефект (d = 0.2), по 25 спостережень на тест. Крапкова крива лежить лише на одну "
            + "одиницю правіше від H₀, а потужність становить приблизно 0.17: більшість тестів пропускають ефект, який "
            + "справді є. Незначущий результат - не доказ відсутності ефекту.",
        "try-grow-n" =>
            "Той самий малий ефект із 500 тестами. Повільно потягніть «Спостережень у повторенні n» від 25 до 200. "
            + "Δ = √n·(μ − μ₀)/σ зростає, крапкова крива віддаляється від H₀, крива потужності звужується, а потужність "
            + "зростає приблизно з 0.17 до приблизно 0.81. За H₀ частота хибних відхилень лишалася б на рівні α за "
            + "будь-якого n.",
        "try-alpha-tradeoff" =>
            "Середній ефект (μ = 0.5, d = 0.5) за n = 25 має потужність приблизно 0.71 при α = 0.05. Потягніть "
            + "«Рівень значущості α» вниз до 0.01: критичні значення зсуваються від ±1.96 до ±2.58, а потужність "
            + "падає приблизно до 0.47. Потім установіть «Справжнє середнє μ» на 0, тобто рівним μ₀: тепер кожне "
            + "відхилення хибне, і частота йде за α.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "Гіпотетичне середнє μ₀",
        Lab05.MuId => "Справжнє середнє μ",
        Lab05.SigmaId => "Відоме станд. відхилення σ",
        Lab05.ObservationsId => "Спостережень у повторенні n",
        Lab05.AlphaId => "Рівень значущості α",
        Lab05.ReplicatesId => "Повторення R",
        Lab05.FamilySizeId => "Розмір сім’ї m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "μ₀",
        Lab05.MuId => "μ",
        Lab05.SigmaId => "σ",
        Lab05.ObservationsId => "n",
        Lab05.AlphaId => "α",
        Lab05.ReplicatesId => "R",
        Lab05.FamilySizeId => "m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string AlphaHelper(double criticalValue) =>
        $"H₀ відхиляють, якщо |Z| > {NumberFormat.Prose.Real(criticalValue)}";

    /// <inheritdoc />
    public override string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R має бути не більше ніж {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: за R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"n може бути не більше ніж {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R має бути не більше ніж {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: за n = {NumberFormat.Prose.Integer(observations)}, "
        + $"R може бути не більше ніж {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab05.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab05.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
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
    public override string NeedsOneReplicateForAFamily => "Потрібне щонайменше 1 повторення для однієї сім’ї.";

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
    public override string FamilyUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicateForAFamily,
        NeedsAtLeastObservations needs =>
            $"Потрібно щонайменше {NumberFormat.Prose.Integer(needs.Count)} {ReplicatesWord(needs.Count)} для однієї сім’ї.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Replicates => "Повторення";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Скільки тестів із R уже обчислено. Кожне повторення бере n нових спостережень і виконує один тест.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + " " + ReplicatesWord(total);

    /// <inheritdoc />
    public override string FalseRejectionRate => "Частота хибних відхилень";

    /// <inheritdoc />
    public override string FalseRejectionRateTooltip =>
        "Частка завершених тестів, які відхиляють H₀, хоча вона істинна.";

    /// <inheritdoc />
    public override string EmpiricalPower => "Емпірична потужність";

    /// <inheritdoc />
    public override string EmpiricalPowerTooltip =>
        "Частка завершених тестів, які відхиляють H₀. Тут H₀ хибна, тож кожне відхилення правильне.";

    /// <inheritdoc />
    public override string RejectionRateName(bool isNullTrue) => isNullTrue ? FalseRejectionRate : EmpiricalPower;

    /// <inheritdoc />
    public override string RejectionRateTooltip(bool isNullTrue) =>
        isNullTrue ? FalseRejectionRateTooltip : EmpiricalPowerTooltip;

    /// <inheritdoc />
    public override string RejectionCounts(long rejections, long completed) =>
        NumberFormat.Progress(rejections, completed) + " відхилено";

    /// <inheritdoc />
    public override string AlphaTooltip => "Рівень значущості: імовірність, що один тест відхилить істинну H₀.";

    /// <inheritdoc />
    public override string Power => "Потужність";

    /// <inheritdoc />
    public override string PowerTooltip =>
        "Імовірність, що один тест відхилить H₀ за справжнього μ: Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ).";

    /// <inheritdoc />
    public override string RejectionTheoryName(bool isNullTrue) => isNullTrue ? Alpha : Power;

    /// <inheritdoc />
    public override string RejectionTheoryTooltip(bool isNullTrue) => isNullTrue ? AlphaTooltip : PowerTooltip;

    /// <inheritdoc />
    public override string FamiliesWithFalseRejection => "Сім’ї з хибним відхиленням";

    /// <inheritdoc />
    public override string FamiliesWithFalseRejectionTooltip =>
        "Частка повних сімей із m послідовних тестів, у яких хоча б один тест відхиляє істинну H₀. Остання сім’я, "
        + "що має менше ніж m тестів, не враховується.";

    /// <inheritdoc />
    public override string FamiliesWithRejection => "Сім’ї з хоча б одним відхиленням";

    /// <inheritdoc />
    public override string FamiliesWithRejectionTooltip =>
        "Частка повних сімей із m послідовних тестів, у яких є хоча б одне відхилення. Остання сім’я, що має менше "
        + "ніж m тестів, не враховується.";

    /// <inheritdoc />
    public override string FamilyRateName(bool isNullTrue) => isNullTrue ? FamiliesWithFalseRejection : FamiliesWithRejection;

    /// <inheritdoc />
    public override string FamilyRateTooltip(bool isNullTrue) =>
        isNullTrue ? FamiliesWithFalseRejectionTooltip : FamiliesWithRejectionTooltip;

    /// <inheritdoc />
    public override string FamilyCounts(long familyRejections, long completeBlocks) =>
        NumberFormat.Progress(familyRejections, completeBlocks) + " " + FamiliesWord(completeBlocks);

    /// <inheritdoc />
    public override string ExpectedFamilyRateNullTooltip =>
        "Імовірність, що хоча б один із m незалежних тестів відхилить гіпотезу, якщо кожен відхиляє з імовірністю α.";

    /// <inheritdoc />
    public override string ExpectedFamilyRatePower => "1 − (1 − потужність)ᵐ";

    /// <inheritdoc />
    public override string ExpectedFamilyRatePowerTooltip =>
        "Імовірність, що хоча б один із m незалежних тестів відхилить гіпотезу, якщо кожен відхиляє з імовірністю, "
        + "що дорівнює потужності.";

    /// <inheritdoc />
    public override string FamilyTheoryName(bool isNullTrue) => isNullTrue ? ExpectedFamilyRateNull : ExpectedFamilyRatePower;

    /// <inheritdoc />
    public override string FamilyTheoryTooltip(bool isNullTrue) =>
        isNullTrue ? ExpectedFamilyRateNullTooltip : ExpectedFamilyRatePowerTooltip;

    /// <inheritdoc />
    public override string LatestPValue => "Останнє p-значення";

    /// <inheritdoc />
    public override string LatestPValueTooltip =>
        "p-значення останнього тесту, 2·Φ(−|Z|). Тест відхиляє H₀, коли |Z| > z₁₋α/₂, тобто коли p < α. Значення, "
        + "менші за 10⁻⁹⁹, показано як < 1e−99.";

    /// <inheritdoc />
    public override string Rejected => "Відхилено";

    /// <inheritdoc />
    public override string NotRejected => "Не відхилено";

    /// <inheritdoc />
    public override string Decision(bool rejected) => rejected ? Rejected : NotRejected;

    /// <inheritdoc />
    public override string PValue(double p) => p < PValueFloor ? BelowPValueFloor : NumberFormat.Real(p);

    /// <inheritdoc />
    public override string PValueSpoken(double p) =>
        p < PValueFloor ? "менше ніж 1 помножити на 10 у степені мінус 99" : Spoken(p);

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab05Snapshot snapshot, long replicates, bool? latestRejected)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var isNullTrue = theory.IsNullTrue;

        var rateCounts = snapshot.RejectionRate.IsDefined
            ? $", {RejectionCounts(snapshot.Rejections, snapshot.Completed)}"
            : string.Empty;
        var familyCounts = snapshot.FamilyRate.IsDefined
            ? $", {FamilyCounts(snapshot.FamilyRejections, snapshot.CompleteBlocks)}"
            : string.Empty;
        var p = snapshot.LatestPValue.IsDefined ? PValueSpoken(snapshot.LatestPValue.Value) : NumberFormat.Undefined;
        var decision = snapshot.LatestPValue.IsDefined && latestRejected is { } rejected
            ? ", " + Decision(rejected).ToLowerInvariant()
            : string.Empty;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{RejectionRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.RejectionRate, Powers)}{rateCounts}, "
            + $"{RejectionTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedRejectionRate, Powers)}. "
            + $"{FamilyRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.FamilyRate, Powers)}{familyCounts}, "
            + $"{FamilyTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedFamilyRate, Powers)}. "
            + $"{LatestPValue} {p}{decision}.";
    }

    /// <inheritdoc />
    public override string StripFalseRejections => "Хибні відхилення | α";

    /// <inheritdoc />
    public override string StripPower => "Потужність | теорія";

    /// <inheritdoc />
    public override string StripRate(bool isNullTrue) => isNullTrue ? StripFalseRejections : StripPower;

    /// <inheritdoc />
    public override string StripFamilies => "Сім’ї | теорія";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Гістограма статистик тесту Z з нульовим і справжнім розподілами та критичними областями";

    /// <inheritdoc />
    public override string PowerChartLabel =>
        "Крива потужності: імовірність відхилення за кожного справжнього середнього μ, з емпіричною частотою за "
        + "поточного μ";

    /// <inheritdoc />
    public override string FamiliesChartLabel => "Сім’ї з m послідовних тестів, заповнені, коли хоча б один тест відхиляє";

    /// <inheritdoc />
    public override string CanvasLabel => "Статистики тесту, крива потужності та сім’ї тестів";

    /// <inheritdoc />
    public override string ChartSummary(
        long r, Lab05Parameters parameters, Lab05Theory theory, long rejections, long blocks, long familyRejections,
        int trueLabelBeyond = 0)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(r, parameters.Replicates);
        var tests = TestsWord(parameters.Replicates);
        var mu0 = NumberFormat.Prose.Real(parameters.Mu0);
        var alpha = NumberFormat.Prose.Real(parameters.Alpha);
        var n = NumberFormat.Prose.Integer(parameters.Observations);
        var sigma = NumberFormat.Prose.Real(parameters.Sigma);
        var mu = NumberFormat.Prose.Real(parameters.Mu);
        var delta = NumberFormat.Prose.Real(theory.Delta);
        var c = NumberFormat.Prose.Real(theory.CriticalValue);
        var m = NumberFormat.Prose.Integer(parameters.FamilySize);
        var beyond = trueLabelBeyond != 0 ? $" (справжній розподіл лежить за межами осі, за Δ = {delta})" : string.Empty;

        if (r < 1)
        {
            return $"Тестів ще немає: {progress} {tests} гіпотези H₀: μ = {mu0} на рівні α = {alpha}, кожен на вибірці "
                + $"обсягу {n} за відомого σ = {sigma}, тоді як справжнє середнє дорівнює {mu}. Криві N(0, 1) і N(Δ, 1) "
                + $"з Δ = {delta}{beyond} та критичні області за межами ±{c}; нижче - крива потужності та сім’ї "
                + $"розміру {m}.";
        }

        var trueCurve = theory.IsNullTrue
            ? "- за нею тут і розподілена Z, бо H₀ істинна"
            : $"і крапкової кривої N(Δ, 1) з Δ = {delta}{beyond}";
        var families = blocks < 1
            ? $"повної сім’ї розміру {m} ще немає"
            : $"{NumberFormat.Prose.Integer(blocks)} {CompleteFamiliesWord(blocks)} розміру {m}, у "
                + $"{NumberFormat.Prose.Integer(familyRejections)} з них є хоча б одне відхилення";
        return $"{progress} {tests} гіпотези H₀: μ = {mu0} на рівні α = {alpha}, кожен на новій вибірці обсягу {n} за "
            + $"відомого σ = {sigma}, тоді як справжнє середнє дорівнює {mu}. Їхні статистики Z - стовпцями, на тлі "
            + $"пунктирної кривої N(0, 1) {trueCurve}, і заштриховані критичні області за межами ±{c}; відхилень H₀: "
            + $"{NumberFormat.Prose.Integer(rejections)} з {NumberFormat.Prose.Integer(r)}. Нижче - крива потужності з "
            + $"емпіричною частотою за μ; {families}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long r, Lab05Parameters parameters, Lab05Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        return $"Забагато значень, щоб обчислити їх наперед: {NumberFormat.Prose.Progress(r, parameters.Replicates)} "
            + $"{TestsWord(parameters.Replicates)}, кожен на вибірці обсягу {NumberFormat.Prose.Integer(parameters.Observations)} "
            + $"на рівні α = {NumberFormat.Prose.Real(parameters.Alpha)}, обчислюються у вашому браузері. Тим часом "
            + "показано криві N(0, 1) і N(Δ, 1) з критичними областями за межами "
            + $"±{NumberFormat.Prose.Real(theory.CriticalValue)} і криву потужності.";
    }

    /// <inheritdoc />
    public override string LegendTestStatisticGroup => "Статистика тесту";

    /// <inheritdoc />
    public override string LegendBars => "Тести за їхнім Z (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendRejectedPart => "Частина стовпця за критичним значенням (рожева)";

    /// <inheritdoc />
    public override string LegendNullCurve => "Z за H₀, N(0, 1) (пунктирна)";

    /// <inheritdoc />
    public override string LegendTrueCurve => "Z за справжнього μ, N(Δ, 1) (крапкова)";

    /// <inheritdoc />
    public override string LegendRegion => "Критична область, площа α за H₀ (заштрихована)";

    /// <inheritdoc />
    public override string LegendCriticalValues => "Критичні значення ±z₁₋α/₂ (тонкі лінії)";

    /// <inheritdoc />
    public override string LegendLatest => "Останній тест (трикутник)";

    /// <inheritdoc />
    public override string LegendPowerGroup => "Крива потужності";

    /// <inheritdoc />
    public override string LegendPowerCurve => "Потужність за кожного справжнього μ (пунктирна)";

    /// <inheritdoc />
    public override string LegendPowerRing => "Потужність за поточного μ (кільце)";

    /// <inheritdoc />
    public override string LegendEmpiricalDot => "Емпірична частота відхилень за поточного μ (заповнена точка)";

    /// <inheritdoc />
    public override string LegendAlphaLine => "α (тонка лінія)";

    /// <inheritdoc />
    public override string LegendChevron => "μ поза графіком (стрілка)";

    /// <inheritdoc />
    public override string LegendFamiliesGroup => "Сім’ї";

    /// <inheritdoc />
    public override string LegendFamilyRejected => "Сім’я з хоча б одним відхиленням (заповнена)";

    /// <inheritdoc />
    public override string LegendFamilyNotRejected => "Сім’я без відхилень (контур)";

    /// <inheritdoc />
    public override string LegendFamilyIncomplete => "Неповна сім’я, не враховується (пунктирний контур)";

    /// <inheritdoc />
    public override string LegendShareBar => "Частка сімей (стовпець)";

    /// <inheritdoc />
    public override string LegendShareTheory => "Теорія 1 − (1 − p)ᵐ (пунктирна позначка)";

    /// <inheritdoc />
    public override string LegendShareRate => "Частота одного тесту, α або потужність (тонка позначка)";

    /// <inheritdoc />
    public override string StageAxisX => "Статистика тесту Z";

    /// <inheritdoc />
    public override string StageAxisY => "Щільність";

    /// <inheritdoc />
    public override string PowerAxisX => "Справжнє середнє μ";

    /// <inheritdoc />
    public override string PowerAxisY => "P(відхилення)";

    /// <inheritdoc />
    public override string ShareBarLabel => "Частка сімей";

    /// <inheritdoc />
    public override string PowerHeading => "Крива потужності";

    /// <inheritdoc />
    public override string FamiliesHeading => "Сім’ї тестів";

    /// <inheritdoc />
    public override string NullTrueLabel => "H₀ (істинна)";

    /// <inheritdoc />
    public override string TrueMuLabel => "справжнє μ";

    /// <inheritdoc />
    public override string TrueBeyondTemplate => "справжній: Δ = {0}";

    /// <inheritdoc />
    public override string TrueBeyondLabel(double delta) =>
        TrueBeyondTemplate.Replace("{0}", NumberFormat.Prose.Real(delta), StringComparison.Ordinal);

    /// <inheritdoc />
    public override string RejectLabel => "Відхилити H₀";

    /// <inheritdoc />
    public override string PowerLabel => "потужність";

    /// <inheritdoc />
    public override string RateTickLabel(bool isNullTrue) => isNullTrue ? AlphaLabel : PowerLabel;

    /// <inheritdoc />
    public override string BeyondTemplate => "Тестів за межами осі: {0}";

    /// <inheritdoc />
    public override string BeyondOne => "1 тест за межами осі";

    /// <inheritdoc />
    public override string Beyond(long beyond) => beyond == 1 ? BeyondOne : Fill(BeyondTemplate, beyond);

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} вище ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string LastFamiliesTemplate => "Сім’ї: останні {0} з {1}";

    /// <inheritdoc />
    public override string LastFamilies(long shown, long completeBlocks) => Fill(LastFamiliesTemplate, shown, completeBlocks);

    /// <inheritdoc />
    public override string AllFamiliesTemplate => "Сімей: {0}";

    /// <inheritdoc />
    public override string AllFamilies(long completeBlocks) => Fill(AllFamiliesTemplate, completeBlocks);

    /// <inheritdoc />
    public override string NoFamilyPossibleTemplate =>
        "Жодної повної сім’ї: кількість повторень R = {0} менша за розмір сім’ї m = {1}.";

    /// <inheritdoc />
    public override string NoFamilyPossible(long replicates, long familySize) =>
        Fill(NoFamilyPossibleTemplate, replicates, familySize);

    /// <inheritdoc />
    public override string NoFamilyYetTemplate => "Повної сім’ї ще немає: перша завершиться на повторенні {0}.";

    /// <inheritdoc />
    public override string NoFamilyYet(long familySize) => Fill(NoFamilyYetTemplate, familySize);

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} повторень";

    // A p-value at or above the floor as assistive technology reads it: the real in fixed
    // notation, or for E notation "2.972 помножити на 10 у степені мінус 6" (DEC-57: never an "e").
    private static string Spoken(double p)
    {
        var text = NumberFormat.Real(p);
        var e = text.IndexOf('e', StringComparison.Ordinal);
        if (e < 0)
        {
            return text;
        }

        var exponent = text[(e + 1)..];
        return text[..e] + " помножити на 10 у степені "
            + (exponent.StartsWith(NumberFormat.Minus) ? "мінус " + exponent[1..] : exponent);
    }

    // The noun after a count: one for 1, 21, ...; few for 2-4, 22-24, ...; many otherwise (11-14 included).
    private static string Plural(long count, string one, string few, string many) =>
        (count % 10, count % 100) switch
        {
            (1, not 11) => one,
            (>= 2 and <= 4, < 12 or > 14) => few,
            _ => many,
        };

    private static string ReplicatesWord(long count) => Plural(count, "повторення", "повторення", "повторень");

    private static string TestsWord(long count) => Plural(count, "тест", "тести", "тестів");

    private static string FamiliesWord(long count) => Plural(count, "сім’я", "сім’ї", "сімей");

    private static string CompleteFamiliesWord(long count) => Plural(count, "повна сім’я", "повні сім’ї", "повних сімей");

    // A canvas template filled as the module fills it, each number by plainProse() (DEC-183).
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
