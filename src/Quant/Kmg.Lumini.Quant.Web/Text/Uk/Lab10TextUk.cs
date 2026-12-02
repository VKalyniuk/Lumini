using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB10's UI strings in Ukrainian (spec Q-060, R11): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab10TextUk : Lab10Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Оцініть європейський опціон за формулою Блека–Шоулза, перевірте ціну методом Монте-Карло за ризик-нейтральною "
        + "мірою і подивіться, наскільки точно дельта-хеджування відтворює опціон, коли торгувати можна лише в дискретні "
        + "моменти.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Опціони існують давно, але до 1973 року ніхто не міг сказати, скільки має коштувати опціон, не вгадуючи, як "
        + "швидко, за очікуваннями, зростатиме акція і наскільки інвестори не люблять ризику. Попереднім формулам, "
        + "зокрема формулі Пола Семюелсона (Paul Samuelson) для варантів, було потрібне і те, і те. Фішер Блек (Fischer "
        + "Black) і Майрон Шоулз (Myron Scholes) працювали над задачею з кінця 1960-х років, і журнали спершу відхиляли "
        + "їхню статтю; Journal of Political Economy надрукував її в 1973 році, коли Чиказька біржа опціонів (Chicago "
        + "Board Options Exchange) відкрилася як перша біржа для біржових опціонів на акції.",
        "Їхнє ключове спостереження: опціон можна відтворити. Якщо тримати певну кількість акцій, неперервно змінюючи її "
        + "разом із рухом ціни, а решту позичати або надавати в позику, виходить портфель, який виплачує рівно те саме, "
        + "що й опціон. Якби копія та опціон коштували по-різному, купівля одного і продаж іншого давали б безризиковий "
        + "прибуток, тож ціна опціону дорівнює вартості копії. Ця ціна залежить від волатильності акції, але не від її "
        + "очікуваної дохідності. Роберт Мертон (Robert Merton) того ж року дав інше виведення і узагальнив його.",
        "Трейдери швидко взяли формулу на озброєння, і за кілька років багато хто з них носив калькулятори, "
        + "запрограмовані на неї. Крах 1987 року показав її межу: одна волатильність уже не підходила для опціонів з "
        + "усіма цінами виконання, і саме цю проблему розглядає лабораторія «Дюпір і локальна волатильність». Мертон і "
        + "Шоулз отримали премію з економічних наук пам’яті Альфреда Нобеля в 1997 році; Блек помер у 1995 році. "
        + "Лабораторія оцінює опціон кол за формулою і методом Монте-Карло та сама будує копію, тож видно, як похибка "
        + "хеджування зменшується, коли портфель перебалансовують частіше.",
    ];

    /// <inheritdoc />
    public override string PaperEquations =>
        "Модель статті та її рівняння: за мірою реального світу P акція має дрейф μ і волатильність σ, а вартість V(t, S) "
        + "будь-якого опціону на неї задовольняє рівняння Блека–Шоулза, причому на дату погашення вона дорівнює виплаті. "
        + "μ не входить у рівняння: хеджування, яке до нього приводить, нейтралізує рух акції разом із дрейфом.";

    /// <inheritdoc />
    public override string PriceTab => "Ціна";

    /// <inheritdoc />
    public override string MonteCarloTab => "Монте-Карло";

    /// <inheritdoc />
    public override string HedgingTab => "Хеджування";

    /// <inheritdoc />
    public override string TabLabel(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => PriceTab,
        Lab10Tab.MonteCarlo => MonteCarloTab,
        Lab10Tab.Hedging => HedgingTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override string ExpiredCaption => "На дату погашення вартість дорівнює виплаті.";

    /// <inheritdoc />
    public override string NoDiffusionCaption =>
        "Без волатильності ціна на дату погашення відома напевно: вартість дорівнює виплаті, дисконтованій за ставкою r.";

    /// <inheritdoc />
    public override string TerminalNoDiffusionCaption => "Без волатильності кожна траєкторія закінчується в S₀e^{bT}.";

    /// <inheritdoc />
    public override string UnderPCaption => "Дисконтована очікувана виплата за мірою P: це не безарбітражна ціна.";

    /// <inheritdoc />
    public override string WhatYouSeePrice =>
        "Крива показує вартість опціону за Блеком–Шоулзом для кожної спот-ціни від чверті ціни виконання до подвоєної "
        + "ціни виконання за інших параметрів, як їх задано. Пунктирна лінія показує виплату на дату погашення; коли T "
        + "спадає до 0, крива опускається на неї. Маркер позначає вартість за сьогоднішньої спот-ціни S₀. Позначка на "
        + "осі спот-ціни відмічає Ke⁻ʳᵀ, ціну виконання, дисконтовану до сьогодні.";

    /// <inheritdoc />
    public override string WhatYouSeeMonteCarlo =>
        "Кожна траєкторія генерує з моделі одну ціну на дату погашення S_T, і за нею нараховується виплата опціону. "
        + "Верхній графік показує середню дисконтовану виплату в міру накопичення траєкторій, у логарифмічній шкалі, "
        + "всередині смуги, куди потрапляють 95 % таких середніх, порівняно з ціною Блека–Шоулза. Гістограма показує, де "
        + "закінчилися траєкторії, порівняно з логнормальною щільністю.";

    /// <inheritdoc />
    public override string WhatYouSeeHedging =>
        "Верхні рядки стежать за траєкторією 1, однією змодельованою ціною за мірою реального світу P: ціна; вартість "
        + "хеджувального портфеля, тобто премії, отриманої за опціон, вкладеної в Δ акцій і грошові кошти та "
        + "перебалансованої з вибраною частотою, порівняно з модельною вартістю опціону; і дельта Δ, яку тримає портфель. "
        + "Нижче похибка хеджування за всіма M траєкторіями: вартість хеджувального портфеля мінус вартість опціону. "
        + "Малий графік порівнює розкид цієї похибки для чотирьох частот з наближеним правилом.";

    /// <inheritdoc />
    public override string WhatYouSee(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => WhatYouSeePrice,
        Lab10Tab.MonteCarlo => WhatYouSeeMonteCarlo,
        Lab10Tab.Hedging => WhatYouSeeHedging,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override string TheoryLead =>
        "За ризик-нейтральною мірою Q кожен актив у середньому зростає за безризиковою ставкою r, тож ціна опціону "
        + "дорівнює його очікуваній виплаті за мірою Q, дисконтованій за ставкою r. Очікувана дохідність μ міри реального "
        + "світу P ніколи не входить у розрахунок: хеджування усуває ризик, який μ мала б компенсувати.";

    /// <inheritdoc />
    public override string TheoryMu =>
        "Змініть μ на вкладці «Ціна»: нічого не зрушиться. За мірою P з μ ≠ r середнє Монте-Карло збігається до іншого "
        + "числа, дисконтованої очікуваної виплати за мірою P. Це не ціна: опціон, проданий за нею, можна було б "
        + "захеджувати з безризиковим прибутком.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMu];

    /// <inheritdoc />
    public override string TheoryHedging =>
        "Блек і Шоулз оцінили опціон, будуючи його з акцій і грошових коштів з неперервним перебалансуванням. Реальне "
        + "хеджування відбувається в дискретні моменти, тож лишається залишкова похибка; її розкид спадає приблизно як "
        + "одиниця, поділена на квадратний корінь із кількості перебалансувань, і лише неперервна торгівля її усуває. З "
        + "транзакційними витратами кожна угода коштує грошей, тож середня похибка опускається нижче нуля, і тим нижче, "
        + "що частіше торгує хеджувальний портфель. Оцінювання і хеджування з волатильністю σₕ, відмінною від справжньої "
        + "σ, зсуває середню похибку від нуля: вгору, коли σₕ завелика, і вниз, коли замала.";

    /// <inheritdoc />
    public override IReadOnlyList<string> HedgingTheory => [TheoryHedging];

    /// <inheritdoc />
    public override string HedgeReferenceNote => "Вега береться за справжньої σ, а n означає кількість перебалансувань.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Європейські опціони на одну акцію без дивідендів; сталі r і σ.",
        "Смуга Монте-Карло охоплює область, куди потрапляють 95 % середніх за n траєкторіями; крива виходить за неї "
        + "приблизно один раз із двадцяти.",
        "Греки: вега на відсотковий пункт σ, тета за рік (і за календарний день).",
    ];

    /// <inheritdoc />
    public override IReadOnlyList<string> HedgingCaveats { get; } =
    [
        "Модельна вартість використовує σₕ: хеджер оцінює опціон за власною моделлю.",
        "Похибка до дати погашення дорівнює вартості хеджувального портфеля мінус модельна вартість; на дату погашення "
        + "її рахують відносно виплати.",
        "Орієнтиром є наближення Камала (Kamal) і Дермана (Derman) для опціону поблизу грошей, захеджованого за "
        + "справжньої волатильності без витрат; в інших випадках воно грубіше.",
        "Витрати сплачуються за кожну угоду, включно з першою купівлею Δ₀ акцій; акції, які лишаються на дату "
        + "погашення, не продаються, тож тоді витрат немає.",
        "Малюється лише траєкторія 1; гістограма і показники враховують усі M траєкторій.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "at-the-money" => "При грошах (S₀ = K = 100)",
        "in-the-money" => "У грошах (S₀ = 120)",
        "out-of-the-money" => "Поза грошима (S₀ = 80)",
        "high-volatility" => "Висока волатильність (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-mu-moves-nothing" => "Очікувана дохідність не має значення",
        "try-near-expiry" => "Близько до погашення",
        "try-parity" => "Кол і пут пов’язані",
        "try-monte-carlo-converges" => "Середні знаходять ціну",
        "try-wrong-measure" => "Не та міра",
        "try-deep-out-of-the-money" => "Рідкісні виплати, шумна оцінка",
        "try-hedge-weekly" => "Щотижневе хеджування",
        "try-hedge-daily" => "Більше угод, менша похибка",
        "try-wrong-hedge-volatility" => "Хеджування з неправильною волатильністю",
        "try-costs" => "Витрати тягнуть в інший бік",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-mu-moves-nothing" =>
            "μ встановлено на 25 %. Перетягуйте повзунок будь-куди від −20 % до 30 %: ціна, греки і крива не рухаються. "
            + "Ціна опціону не залежить від очікуваної дохідності акції.",
        "try-near-expiry" =>
            "T = 0.05, приблизно 18 днів. Крива щільно прилягає до виплати, крім околу ціни виконання, де гамма Γ у кілька "
            + "разів більша, ніж за T = 1. Поверніть T назад до 1 і подивіться, як крива відривається від виплати.",
        "try-parity" =>
            "Той самий контракт як опціон пут. Показник паритету порівнює C − P із S₀ − Ke⁻ʳᵀ: різниця лишається на рівні "
            + "похибки округлення, хоч що ви змінюєте.",
        "try-monte-carlo-converges" =>
            "20" + Nbsp + "000 траєкторій за мірою Q. Поточне середнє спершу блукає, а потім осідає всередині смуги навколо "
            + "ціни Блека–Шоулза; стандартна похибка спадає як 1/√n.",
        "try-wrong-measure" =>
            "Ті самі траєкторії за мірою P з μ = 20 %. Середнє й далі збігається, але до дисконтованої очікуваної виплати "
            + "за мірою P, значно вищої за ціну Блека–Шоулза. Це число не ціна: опціон, проданий за нього, можна було б "
            + "захеджувати з безризиковим прибутком.",
        "try-deep-out-of-the-money" =>
            "Опціон кол з ціною виконання 160 при S₀ = 100. Лише приблизно одна траєкторія зі ста закінчується в грошах, "
            + "тож оцінка спирається на кілька сотень траєкторій, а її стандартна похибка велика порівняно з ціною.",
        "try-hedge-weekly" =>
            "100 продавців того самого опціону хеджують його щотижня, кожен уздовж власної траєкторії ціни за мірою P. "
            + "Похибки зосереджені біля 0, з розкидом, близьким до наближеного правила, і малим порівняно з премією.",
        "try-hedge-daily" =>
            "Ті самі траєкторії з щоденним хеджуванням: приблизно вп’ятеро більше угод, і розкид похибки зменшується "
            + "більш ніж удвічі. Усунути його могла б лише неперервна торгівля.",
        "try-wrong-hedge-volatility" =>
            "Хеджер оцінює і хеджує опціон з σₕ = 30 %, а акція рухається з σ = 20 %. Середня похибка відходить від 0, тут "
            + "угору, бо опціон виявився дешевшим, ніж припускав хеджер. Встановіть σₕ нижче за σ, щоб побачити "
            + "протилежне.",
        "try-costs" =>
            "Щоденне хеджування з витратами 0.5 % на кожну угоду. Середня похибка опускається значно нижче 0, бо кожна "
            + "угода коштує грошей, і розкид теж зростає. Спробуйте щотижня або щомісяця: менше угод коштує менше, але "
            + "кожна з них менш точна.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string MonteCarloUnderQHeading => "Монте-Карло за мірою Q";

    /// <inheritdoc />
    public override string MonteCarloUnderPHeading => "Монте-Карло за мірою P";

    /// <inheritdoc />
    public override string HedgingHeading => "Дельта-хеджування за мірою P";

    /// <inheritdoc />
    public override string SameAsSigma => "Як σ";

    /// <inheritdoc />
    public override string RebalancingLabel(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "Щодня",
        Lab10Rebalancing.Weekly => "Щотижня",
        Lab10Rebalancing.Monthly => "Щомісяця",
        Lab10Rebalancing.Quarterly => "Щокварталу",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    /// <inheritdoc />
    public override string MuMovesNothingOnPrice => "На цій вкладці нічого не змінює.";

    /// <inheritdoc />
    public override string MuMovesNothingUnderQ => "За мірою Q нічого не змінює.";

    /// <inheritdoc />
    public override string OptionLabel(OptionType type) => type switch
    {
        OptionType.Call => "Кол",
        OptionType.Put => "Пут",
        _ => throw Unknown(nameof(type), type),
    };

    /// <inheritdoc />
    public override string MeasureLabel(Lab10Measure measure) => measure switch
    {
        Lab10Measure.Q => "Q (ризик-нейтральна)",
        Lab10Measure.P => "P (реальний світ)",
        _ => throw Unknown(nameof(measure), measure),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab10.TabId => "Вкладка",
        Lab10.TypeId => "Опціон",
        Lab10.SpotId => "Спот-ціна S₀",
        Lab10.StrikeId => "Ціна виконання K",
        Lab10.MaturityId => "Строк до погашення T (роки)",
        Lab10.RateId => "Ставка r (%)",
        Lab10.VolatilityId => "Волатильність σ (%)",
        Lab10.DriftId => "Очікувана дохідність μ (%)",
        Lab10.PathsId => "Траєкторії N",
        Lab10.MeasureId => "Міра",
        Lab10.HedgePathsId => "Траєкторії M",
        Lab10.RebalancingId => "Перебалансування",
        Lab10.HedgeVolatilityChoiceId => "Волатильність хеджування",
        Lab10.HedgeVolatilityId => "Волатильність хеджування σₕ (%)",
        Lab10.CostId => "Транзакційні витрати κ (%)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab10.SpotId => "S₀",
        Lab10.StrikeId => "K",
        Lab10.MaturityId => "T",
        Lab10.RateId => "r",
        Lab10.VolatilityId => "σ",
        Lab10.DriftId => "μ",
        Lab10.PathsId => "N",
        Lab10.HedgePathsId => "M",
        Lab10.HedgeVolatilityId => "σₕ",
        Lab10.CostId => "κ",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"N = {NumberFormat.Prose.WorkTotal(paths)} {PathsWord(paths)}";
    }

    /// <inheritdoc />
    public override string HedgeWorkWarning(long paths, long steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        var total = paths * steps;
        return $"M × n = {NumberFormat.Prose.WorkTotal(total)} {Plural(total, "крок", "кроки", "кроків")} траєкторій";
    }

    /// <inheritdoc />
    public override string PathsProgress(long k, long n) => NumberFormat.Progress(k, n) + " " + PathsWord(n);

    /// <inheritdoc />
    public override string NeedsTimeAndVolatility => "Потрібно T > 0 і σ > 0.";

    /// <inheritdoc />
    public override string NeedsOnePath => "Потрібна щонайменше 1 траєкторія.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Потрібно щонайменше 2 траєкторії.";

    /// <inheritdoc />
    public override string HedgingDisabled => "Для хеджування потрібні строк T > 0 і волатильність σ > 0.";

    /// <inheritdoc />
    public override string HedgingDisabledReason => NeedsTimeAndVolatility;

    /// <inheritdoc />
    public override string PayoffsNoSpread =>
        "Дисконтовані виплати не мають розкиду: кожна траєкторія виплачує те саме.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoTimeOrVolatility => NeedsTimeAndVolatility,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Price => "Ціна";

    /// <inheritdoc />
    public override string PriceTooltip => "Вартість за Блеком–Шоулзом при S₀.";

    /// <inheritdoc />
    public override string Delta => "Дельта Δ";

    /// <inheritdoc />
    public override string Gamma => "Гамма Γ";

    /// <inheritdoc />
    public override string Vega => "Вега (на 1 % σ)";

    /// <inheritdoc />
    public override string Theta => "Тета Θ (за рік)";

    /// <inheritdoc />
    public override string ThetaPerCalendarDay(string thetaPerDay) => $"{thetaPerDay} за календарний день";

    /// <inheritdoc />
    public override string Parity => "Паритет пут–кол";

    /// <inheritdoc />
    public override string ParityDifference(string difference) => $"різниця {difference}";

    /// <inheritdoc />
    public override string Paths => "Траєкторії";

    /// <inheritdoc />
    public override string Estimate => "Оцінка";

    /// <inheritdoc />
    public override string PlusMinusStandardError => "± SE";

    /// <inheritdoc />
    public override string ExpectedUnderP => "Очікуване за мірою P";

    /// <inheritdoc />
    public override string StandardError => "Стандартна похибка";

    /// <inheritdoc />
    public override string TheoryStandardError => "Теоретична SE";

    /// <inheritdoc />
    public override string Error => "Похибка";

    /// <inheritdoc />
    public override string ErrorDefinition => "|оцінка − ціна|";

    /// <inheritdoc />
    public override string StandardErrors(string z) => $"{z} у стандартних похибках";

    /// <inheritdoc />
    public override string Time => "Час";

    /// <inheritdoc />
    public override string PreviewTagWide => "Попередній перегляд: перші {0} з {1} кроків";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + " " + Plural(total, "крок", "кроки", "кроків");

    /// <inheritdoc />
    public override string TimeProgress(double t, double maturity) => $"{Years(t)} / {Years(maturity)} року";

    /// <inheritdoc />
    public override string StepOfSteps(long k, long steps) =>
        $"крок {NumberFormat.Integer(k)} з {NumberFormat.Integer(steps)}";

    /// <inheritdoc />
    public override string Rebalances => "Перебалансування";

    /// <inheritdoc />
    public override string Premium => "Премія V₀";

    /// <inheritdoc />
    public override string PremiumTooltip => "Модельна ціна за σₕ, отримана за опціон.";

    /// <inheritdoc />
    public override string MeanHedgeError => "Середня похибка хеджування";

    /// <inheritdoc />
    public override string MeanHedgeErrorNote => "Близька до 0, коли σₕ = σ і витрат немає.";

    /// <inheritdoc />
    public override string HedgeErrorSpread => "Розкид похибки хеджування";

    /// <inheritdoc />
    public override string HedgeErrorSpreadTarget => "≈ орієнтир на дату погашення";

    /// <inheritdoc />
    public override string PriceHeading => "Вартість опціону";

    /// <inheritdoc />
    public override string PriceAxisX => "Спот-ціна S";

    /// <inheritdoc />
    public override string PriceAxisY => "Вартість опціону";

    /// <inheritdoc />
    public override string ConvergenceHeading => "Оцінка Монте-Карло";

    /// <inheritdoc />
    public override string ConvergenceAxisX => "Траєкторії n";

    /// <inheritdoc />
    public override string ConvergenceAxisY => PriceAxisY;

    /// <inheritdoc />
    public override string PriceLineLabel => "Ціна Блека–Шоулза";

    /// <inheritdoc />
    public override string DistributionHeading => "Розподіл S_T";

    /// <inheritdoc />
    public override string DistributionAxisX => "Ціна на дату погашення S_T";

    /// <inheritdoc />
    public override string DistributionAxisY => "Щільн.";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} нижче";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "вище {0} ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string HedgePriceHeading => "Ціна S";

    /// <inheritdoc />
    public override string HedgeTimeAxisX => "Час t (роки)";

    /// <inheritdoc />
    public override string HedgePriceAxisY => "Ціна S";

    /// <inheritdoc />
    public override string HedgeValueHeading => "Вартість хеджу і модельна вартість";

    /// <inheritdoc />
    public override string HedgeValueAxisY => "Вартість";

    /// <inheritdoc />
    public override string HedgeDeltaHeading => "Дельта Δ";

    /// <inheritdoc />
    public override string HedgeDeltaAxisY => "Дельта Δ";

    /// <inheritdoc />
    public override string HedgeErrorHeading => "Похибка хеджування";

    /// <inheritdoc />
    public override string HedgeErrorAxisX => "Похибка хеджування e";

    /// <inheritdoc />
    public override string HedgeErrorAxisY => "Щільність";

    /// <inheritdoc />
    public override string SpreadHeading => "Розкид залежно від перебалансувань";

    /// <inheritdoc />
    public override string SpreadAxisX => "Перебалансування";

    /// <inheritdoc />
    public override string SpreadAxisY => "Розкид e";

    /// <inheritdoc />
    public override string SpreadReferenceLabel => "≈ Камал–Дерман";

    /// <inheritdoc />
    public override string HedgeErrorCaptionAtMaturity =>
        "На дату погашення: вартість хеджувального портфеля мінус виплата.";

    /// <inheritdoc />
    public override string HedgeErrorCaptionBeforeTemplate =>
        "При t = {0} року: вартість хеджувального портфеля мінус модельна вартість опціону.";

    /// <inheritdoc />
    public override string HedgeErrorCaption(bool atMaturity, double t) =>
        atMaturity
            ? HedgeErrorCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, HedgeErrorCaptionBeforeTemplate, Years(t));

    /// <inheritdoc />
    public override string SpreadCaptionStart =>
        "При t = 0 усі траєкторії мають однакову похибку, тож розкиду ще немає.";

    /// <inheritdoc />
    public override string SpreadCaptionAtMaturity =>
        "На дату погашення: розкид похибки хеджування залежно від кількості перебалансувань.";

    /// <inheritdoc />
    public override string SpreadCaptionSoFarTemplate =>
        "При t = {0} року: розкид на цей момент залежно від перебалансувань на цей момент.";

    /// <inheritdoc />
    public override string SpreadCaptionReference =>
        "Пунктир: наближене правило Камала і Дермана для розкиду на дату погашення поблизу грошей.";

    /// <inheritdoc />
    public override string SpreadCaption(int k, int steps, int paths, double t)
    {
        var first = paths < 2 ? NeedsTwoPaths
            : k <= 0 ? SpreadCaptionStart
            : k >= steps ? SpreadCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, SpreadCaptionSoFarTemplate, Years(t));
        return first + " " + SpreadCaptionReference;
    }

    /// <inheritdoc />
    public override string PriceChartLabel =>
        "За мірою Q (ризик-нейтральна): вартість опціону за Блеком–Шоулзом залежно від спот-ціни, з виплатою на дату "
        + "погашення і ціною виконання K";

    /// <inheritdoc />
    public override string PriceCanvasLabel => PriceChartLabel;

    /// <inheritdoc />
    public override string PriceReadoutCaption =>
        "За мірою Q (ризик-нейтральна): ціна Блека–Шоулза, греки і паритет пут–кол";

    /// <inheritdoc />
    public override string ConvergenceChartLabel(Lab10Measure measure) =>
        Lead(measure) + "оцінка Монте-Карло вартості опціону після кожної кількості траєкторій, у логарифмічній шкалі, "
        + "зі смугою ± 1.96 стандартної похибки і ціною Блека–Шоулза"
        + (measure == Lab10Measure.P ? ", а також дисконтована очікувана виплата за мірою P" : string.Empty);

    /// <inheritdoc />
    public override string DistributionChartLabel(Lab10Measure measure) =>
        Lead(measure) + "розподіл ціни на дату погашення S_T за траєкторіями на цей момент порівняно з логнормальною "
        + "щільністю, з ціною виконання K";

    /// <inheritdoc />
    public override string MonteCarloCanvasLabel(Lab10Measure measure) =>
        Lead(measure) + "оцінка Монте-Карло і розподіл S_T";

    /// <inheritdoc />
    public override string MonteCarloReadoutCaption(Lab10Measure measure) =>
        Lead(measure) + "траєкторії Монте-Карло, оцінка, стандартна похибка і похибка";

    /// <inheritdoc />
    public override string PriceSummary(Lab10Parameters parameters, Lab10Pricing pricing)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(pricing);
        var strike = parameters.Strike;
        var discountedStrike = strike * Math.Exp(-parameters.Rate * parameters.Maturity);
        var caption = parameters.Maturity == 0 ? ExpiredCaption
            : parameters.Volatility == 0 ? NoDiffusionCaption
            : null;
        return UnderQLead
            + $"вартість опціону {TypeWord(parameters.Type)} з ціною виконання K = {Plain(strike)}, строком T = "
            + $"{Plain(parameters.Maturity)} {YearsWord(parameters.Maturity)}, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} % "
            + $"і σ = {Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} % для спот-цін від {Plain(0.25 * strike)} до "
            + $"{Plain(2 * strike)} порівняно з виплатою на дату погашення. При S₀ = {Plain(parameters.Spot)} ціна "
            + $"дорівнює {NumberFormat.Prose.Real(pricing.Price)}; Ke⁻ʳᵀ = {NumberFormat.Prose.Real(discountedStrike)}."
            + (caption is null ? string.Empty : " " + caption);
    }

    /// <inheritdoc />
    public override string MonteCarloSummary(Lab10Parameters parameters, Lab10MonteCarloSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var measure = parameters.Measure;
        var theory = snapshot.Theory;
        var diffusion = HasDiffusion(parameters);
        var underP = measure == Lab10Measure.P;
        var k = snapshot.Prefix;
        var expected = underP
            ? $", дисконтована очікувана виплата за мірою P {NumberFormat.Prose.Real(theory.Expected)}"
            : string.Empty;
        string text;
        if (k < 1)
        {
            text = $"траєкторій ще немає (із {NumberFormat.Prose.Integer(parameters.Paths)}) для опціону "
                + $"{TypeWord(parameters.Type)} з ціною виконання K = {Plain(parameters.Strike)}. Показано: смуга і ціна "
                + $"Блека–Шоулза {NumberFormat.Prose.Real(theory.Price)}{expected}.";
        }
        else
        {
            text = $"{NumberFormat.Prose.Progress(k, parameters.Paths)} {PathsWord(parameters.Paths)} опціону "
                + $"{TypeWord(parameters.Type)} з ціною виконання K = {Plain(parameters.Strike)}: оцінка "
                + $"{NumberFormat.Estimate(snapshot.Estimate)} зі стандартною похибкою {NumberFormat.Estimate(snapshot.StandardError)}; "
                + $"ціна Блека–Шоулза {NumberFormat.Prose.Real(theory.Price)}{expected}. "
                + $"{NumberFormat.Prose.Integer(snapshot.InTheMoney)} з {NumberFormat.Prose.Integer(k)} траєкторій "
                + "закінчуються в грошах. Збіжність оцінки в логарифмічній шкалі всередині смуги ± 1.96 стандартної "
                + "похибки, а нижче розподіл S_T"
                + (diffusion ? " порівняно з логнормальною щільністю." : ".");
        }

        return Lead(measure) + text + Endings(diffusion, underP);
    }

    /// <inheritdoc />
    public override string MonteCarloAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var diffusion = HasDiffusion(parameters);
        var underP = parameters.Measure == Lab10Measure.P;
        return Lead(parameters.Measure)
            + $"забагато траєкторій, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{PathsWord(parameters.Paths)} обчислюються у вашому браузері. Тим часом показано: смуга, ціна Блека–Шоулза"
            + (underP ? ", дисконтована очікувана виплата за мірою P" : string.Empty)
            + (diffusion ? " і логнормальна щільність." : ".")
            + Endings(diffusion, underP);
    }

    /// <inheritdoc />
    public override string PriceAnnouncement(Lab10Pricing pricing, bool lead)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        var vega = pricing.Vega.IsDefined ? LabEngine.Estimate.Of(pricing.Vega.Value / Lab10Controls.PercentScale) : pricing.Vega;
        return (lead ? UnderQLead : string.Empty)
            + $"Ціна {NumberFormat.RealSpoken(pricing.Price, Powers)}. Дельта {NumberFormat.EstimateSpoken(pricing.Delta, Powers)}, гамма "
            + $"{NumberFormat.EstimateSpoken(pricing.Gamma, Powers)}, вега {NumberFormat.EstimateSpoken(vega, Powers)} на 1 % σ, тета "
            + $"{NumberFormat.EstimateSpoken(pricing.Theta, Powers)} за рік. Паритет пут–кол: C − P "
            + $"{NumberFormat.RealSpoken(pricing.ParityLeft, Powers)}, S₀ − Ke⁻ʳᵀ {NumberFormat.RealSpoken(pricing.ParityRight, Powers)}, "
            + $"різниця {NumberFormat.RealSpoken(pricing.ParityDifference, Powers)}.";
    }

    /// <inheritdoc />
    public override string MonteCarloAnnouncement(Lab10MonteCarloSnapshot snapshot, Lab10Measure measure, int paths, bool lead)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var theorySe = k >= 1 ? NumberFormat.RealSpoken(theory.StandardErrorAt(k), Powers) : NumberFormat.Undefined;
        var expected = measure == Lab10Measure.P
            ? $", очікуване за мірою P {NumberFormat.RealSpoken(theory.Expected, Powers)}"
            : string.Empty;
        var z = snapshot.ErrorInStandardErrors.IsDefined
            ? $", {NumberFormat.EstimateSpoken(snapshot.ErrorInStandardErrors, Powers)} у стандартних похибках"
            : string.Empty;
        return (lead ? Lead(measure) : string.Empty)
            + $"{NumberFormat.Prose.Progress(k, paths)} {PathsWord(paths)}. Оцінка {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, "
            + $"ціна {NumberFormat.RealSpoken(theory.Price, Powers)}{expected}. Стандартна похибка "
            + $"{NumberFormat.EstimateSpoken(snapshot.StandardError, Powers)}, теоретична {theorySe}. Похибка "
            + $"{NumberFormat.EstimateSpoken(snapshot.Error, Powers)}{z}.";
    }

    /// <inheritdoc />
    public override string HedgePriceChartLabel =>
        "За мірою P (реальний світ): ціна траєкторії 1 у часі, з ціною виконання K і датами перебалансування";

    /// <inheritdoc />
    public override string HedgeValueChartLabel =>
        "За мірою P (реальний світ): вартість хеджувального портфеля траєкторії 1 у часі порівняно з модельною "
        + "вартістю опціону за мірою Q при σₕ";

    /// <inheritdoc />
    public override string HedgeDeltaChartLabel =>
        "За мірою P (реальний світ): кількість акцій Δ у хеджувальному портфелі траєкторії 1 у часі, яка змінюється в "
        + "кожну дату перебалансування";

    /// <inheritdoc />
    public override string HedgeErrorChartLabel =>
        "За мірою P (реальний світ): розподіл похибки хеджування за всіма траєкторіями в поточний момент, з лінією на 0";

    /// <inheritdoc />
    public override string SpreadChartLabel =>
        "За мірою P (реальний світ): розкид похибки хеджування залежно від кількості перебалансувань для чотирьох частот, "
        + "у логарифмічних шкалах, з наближеним правилом Камала і Дермана";

    /// <inheritdoc />
    public override string HedgingCanvasLabel =>
        "За мірою P (реальний світ): дельта-хеджування траєкторії 1, розподіл і розкид похибки хеджування";

    /// <inheritdoc />
    public override string HedgingReadoutCaption =>
        "За мірою P (реальний світ): дельта-хеджування: час, перебалансування, премія за мірою Q, середнє і розкид "
        + "похибки хеджування";

    /// <inheritdoc />
    public override string HedgingSummary(
        Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, double price, double portfolio, double modelValue)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var one = parameters.HedgePaths == 1;
        var k = snapshot.Prefix;
        var setting = UnderPLead + HedgingSetting(parameters, theory);
        if (k < 1)
        {
            var delta = theory.InitialDelta;
            var cash = portfolio - (delta * parameters.Spot);
            return setting
                + $" Час ще не минув: {(one ? "траєкторія перебуває" : "усі траєкторії перебувають")} у "
                + $"S₀ = {Plain(parameters.Spot)}, кожен хеджувальний портфель містить акції в кількості "
                + $"Δ₀ = {NumberFormat.Prose.Real(delta)} і грошові кошти B₀ = {NumberFormat.Prose.Real(cash)}, а кожна "
                + $"похибка хеджування дорівнює {NumberFormat.Estimate(snapshot.MeanError)}"
                + (parameters.Cost > 0 ? ", тобто витратам на першу купівлю" : string.Empty)
                + ". Показано: наближений розкид Камала і Дермана залежно від кількості перебалансувань.";
        }

        var atMaturity = k >= theory.Steps;
        var when = atMaturity ? "На дату погашення" : $"При t = {Years(snapshot.Time)} року";
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        var text = setting
            + $" {when}, після {rebalances} перебалансувань, траєкторія 1 перейшла від S₀ = {Plain(parameters.Spot)} до "
            + $"{NumberFormat.Prose.Real(price)}, а її хеджувальний портфель коштує {NumberFormat.Prose.Real(portfolio)} "
            + $"порівняно з {(atMaturity ? "виплатою" : "модельною вартістю")} {NumberFormat.Prose.Real(modelValue)}.";
        if (one)
        {
            return text + $" Похибка хеджування дорівнює {NumberFormat.Estimate(snapshot.MeanError)}; для розкиду потрібно "
                + "щонайменше 2 траєкторії. Нижче розподіл похибки хеджування і наближений розкид Камала і Дермана залежно "
                + "від кількості перебалансувань.";
        }

        return text
            + $" За всіма траєкторіями похибка хеджування має середнє {NumberFormat.Estimate(snapshot.MeanError)} зі "
            + $"стандартною похибкою {NumberFormat.Estimate(snapshot.ErrorStandardError)} і розкид "
            + $"{NumberFormat.Estimate(snapshot.ErrorStandardDeviation)} порівняно з наближеним розкидом Камала і Дермана на "
            + $"дату погашення {NumberFormat.Estimate(theory.ReferenceStandardDeviation(parameters.Rebalancing))}. Нижче "
            + "розподіл похибки хеджування та її розкид залежно від кількості перебалансувань для чотирьох частот.";
    }

    /// <inheritdoc />
    public override string HedgingAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (Lab10HedgeTheory.For(parameters).IsDisabled)
        {
            return HedgingDisabled;
        }

        var one = parameters.HedgePaths == 1;
        var paths = one ? "1 траєкторія" : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} {PathsWord(parameters.HedgePaths)}";
        var stepCount = Lab10.HedgeSteps(parameters.Maturity);
        var steps = NumberFormat.Prose.Integer(stepCount);
        return UnderPLead
            + $"забагато кроків, щоб обчислити їх заздалегідь: {paths} по {steps} {Plural(stepCount, "крок", "кроки", "кроків")} "
            + $"{(one ? "обчислюється" : "обчислюються")} у вашому браузері. Тим часом показано: ціна виконання, наближений "
            + "розкид Камала і Дермана залежно від кількості перебалансувань і порожній розподіл похибки хеджування.";
    }

    /// <inheritdoc />
    public override string HedgingAnnouncement(Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, bool lead)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        return (lead ? UnderPLead : string.Empty)
            + $"{TimeProgress(snapshot.Time, parameters.Maturity)}, перебалансування {rebalances}. Премія за мірою Q "
            + $"{NumberFormat.RealSpoken(theory.InitialValue, Powers)}. Середня похибка хеджування "
            + $"{NumberFormat.EstimateSpoken(snapshot.MeanError, Powers)}, стандартна похибка "
            + $"{NumberFormat.EstimateSpoken(snapshot.ErrorStandardError, Powers)}. Розкид "
            + $"{NumberFormat.EstimateSpoken(snapshot.ErrorStandardDeviation, Powers)}, орієнтир на дату погашення "
            + $"{NumberFormat.EstimateSpoken(theory.ReferenceStandardDeviation(parameters.Rebalancing), Powers)}.";
    }

    /// <inheritdoc />
    public override string LegendPriceGroup => PriceHeading;

    /// <inheritdoc />
    public override string LegendValueCurve => "Вартість за Блеком–Шоулзом (лінія)";

    /// <inheritdoc />
    public override string LegendPayoff => "Виплата на дату погашення (пунктир)";

    /// <inheritdoc />
    public override string LegendStrike => "Ціна виконання K (вертикальна лінія)";

    /// <inheritdoc />
    public override string LegendPriceMarker => "Ціна при S₀ (маркер)";

    /// <inheritdoc />
    public override string LegendDiscountedStrike => "Ke⁻ʳᵀ, ціна виконання, дисконтована до сьогодні (позначка)";

    /// <inheritdoc />
    public override string LegendConvergenceGroup => ConvergenceHeading;

    /// <inheritdoc />
    public override string LegendRunningEstimate => "Поточна оцінка (лінія)";

    /// <inheritdoc />
    public override string LegendBand => "Смуга ± 1.96 стандартної похибки (затінена)";

    /// <inheritdoc />
    public override string LegendPriceLine => "Ціна Блека–Шоулза (пунктир)";

    /// <inheritdoc />
    public override string LegendPriceLineUnderP => "Ціна Блека–Шоулза, за мірою Q (пунктир)";

    /// <inheritdoc />
    public override string LegendExpectedUnderP => "Очікуване за мірою P (пунктир)";

    /// <inheritdoc />
    public override string LegendDistributionGroup => DistributionHeading;

    /// <inheritdoc />
    public override string LegendTerminalBars => "Траєкторії за кожним S_T (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendDensity => "Логнормальна щільність (пунктир)";

    /// <inheritdoc />
    public override string LegendInTheMoney => "У грошах (тоноване)";

    /// <inheritdoc />
    public override string LegendHedgePriceGroup => HedgePriceHeading;

    /// <inheritdoc />
    public override string LegendPathOne => "Траєкторія 1 (виділена)";

    /// <inheritdoc />
    public override string LegendHedgeStrike => "Ціна виконання K (горизонтальна лінія)";

    /// <inheritdoc />
    public override string LegendRebalancingDates => "Дати перебалансування (позначки)";

    /// <inheritdoc />
    public override string LegendHedgeValueGroup => HedgeValueHeading;

    /// <inheritdoc />
    public override string LegendHedgeValue => "Вартість хеджувального портфеля Π (лінія)";

    /// <inheritdoc />
    public override string LegendModelValue => "Модельна вартість при σₕ, за мірою Q (пунктир)";

    /// <inheritdoc />
    public override string LegendHedgeErrorGap => "Похибка хеджування e на дату погашення (підписаний проміжок)";

    /// <inheritdoc />
    public override string LegendHedgeDeltaGroup => HedgeDeltaHeading;

    /// <inheritdoc />
    public override string LegendSharesHeld => "Кількість акцій Δ (ступінчаста лінія)";

    /// <inheritdoc />
    public override string LegendHedgeErrorGroup => HedgeErrorHeading;

    /// <inheritdoc />
    public override string LegendHedgeErrorBars => "Траєкторії за кожною похибкою хеджування (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendZeroError => "Нульова похибка (вертикальна лінія)";

    /// <inheritdoc />
    public override string LegendSpreadGroup => SpreadHeading;

    /// <inheritdoc />
    public override string LegendSelectedFrequency => "Вибрана частота (виділений маркер)";

    /// <inheritdoc />
    public override string LegendOtherFrequencies => "Інші частоти (маркери)";

    /// <inheritdoc />
    public override string LegendKamalDerman => "≈ Камал–Дерман, наближене правило (пунктир)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // The measure's lead of a name, summary or caption (DEC-315), this class's own copy.
    private const string UnderPLead = "За мірою P (реальний світ): ";

    private const string UnderQLead = "За мірою Q (ризик-нейтральна): ";

    // A time in years, three decimals: "0.500", as the English class.
    private static string Years(double years) => years.ToString("0.000", CultureInfo.InvariantCulture);

    // "рік", "роки" or "років" after a whole number of years, else "року".
    private static string YearsWord(double years) =>
        years == Math.Floor(years) && years < long.MaxValue ? Plural((long)years, "рік", "роки", "років") : "року";

    // "траєкторія", "траєкторії" or "траєкторій" after a count.
    private static string PathsWord(long count) => Plural(count, "траєкторія", "траєкторії", "траєкторій");

    // The Ukrainian plural form after a count: one (1, 21, ...), few (2-4, 22-24, ...), many.
    private static string Plural(long count, string one, string few, string many)
    {
        var lastDigit = count % 10;
        var lastTwo = count % 100;
        if (lastDigit == 1 && lastTwo != 11)
        {
            return one;
        }

        return lastDigit is >= 2 and <= 4 && lastTwo is < 12 or > 14 ? few : many;
    }

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static string Lead(Lab10Measure measure) => measure == Lab10Measure.P ? UnderPLead : UnderQLead;

    // The summaries' closing sentences: no volatility, then under P.
    private string Endings(bool diffusion, bool underP) =>
        (diffusion ? string.Empty : " " + TerminalNoDiffusionCaption) + (underP ? " " + UnderPCaption : string.Empty);

    // The engine's diffusion predicate, sigma sqrt(T) > 0 as computed: false at σ√T = 0.
    private static bool HasDiffusion(Lab10Parameters parameters) =>
        parameters.Volatility * Math.Sqrt(parameters.Maturity) > 0.0;

    // The Hedging summary's first sentence, without its lead.
    private static string HedgingSetting(Lab10Parameters parameters, Lab10HedgeTheory theory)
    {
        var paths = parameters.HedgePaths == 1
            ? "1 траєкторія"
            : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} {PathsWord(parameters.HedgePaths)}";
        var cost = parameters.Cost > 0
            ? $" з витратами κ = {Plain(Percent(Lab10.CostId, parameters.Cost))} % на угоду"
            : string.Empty;
        return $"{paths} упродовж T = {Years(parameters.Maturity)} року: опціон {TypeWord(parameters.Type)} з ціною виконання "
            + $"K = {Plain(parameters.Strike)}, проданий за премію V₀ = {NumberFormat.Prose.Real(theory.InitialValue)} за мірою "
            + $"Q, оцінений і захеджований при σₕ = {Plain(Percent(Lab10.HedgeVolatilityId, parameters.HedgeVolatility))} %, "
            + $"тоді як акція рухається з σ = {Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} % і μ = "
            + $"{Plain(Percent(Lab10.DriftId, parameters.Drift))} %, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} %, "
            + $"перебалансування {FrequencyWord(parameters.Rebalancing)}{cost}.";
    }

    // "щодня", "щотижня", "щомісяця" or "щокварталу" in running text.
    private static string FrequencyWord(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "щодня",
        Lab10Rebalancing.Weekly => "щотижня",
        Lab10Rebalancing.Monthly => "щомісяця",
        Lab10Rebalancing.Quarterly => "щокварталу",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    // "кол" or "пут" in running text.
    private static string TypeWord(OptionType type) => type switch
    {
        OptionType.Call => "кол",
        OptionType.Put => "пут",
        _ => throw Unknown(nameof(type), type),
    };

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    // A stored fraction in the percent its control shows.
    private static double Percent(string parameterId, double stored) => Lab10Controls.Spec(parameterId).ToDisplay(stored);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
