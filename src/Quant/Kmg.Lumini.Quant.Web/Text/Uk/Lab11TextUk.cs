using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB11's UI strings in Ukrainian: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English. The volatility y title is shortened to
/// "Волатильн. (%)" so the slice chart's title keeps three lines at 320 px (DEC-443).
/// </summary>
public sealed class Lab11TextUk : Lab11Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Перетворіть цілу поверхню цін опціонів назад на волатильність, що залежить від часу і ціни, як показав Дюпір "
        + "1994 року, і подивіться, як невеликий шум у котируваннях руйнує другу похідну, без якої не обійтися.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "До жовтня 1987 року волатильності, закладені в ціни опціонів на індекси, були приблизно однаковими для всіх "
        + "цін виконання, як і припускає модель Блека–Шоулза (Black–Scholes). Після краху це змінилося: опціони, що "
        + "захищають від падіння, з низькими цінами виконання, подорожчали, і імпліцитна волатильність набула форми усмішки, "
        + "нахиленої в бік низьких цін виконання. Трейдер і далі міг котирувати кожен опціон з власною волатильністю, але це "
        + "окрема модель для кожної ціни виконання, і вона нічого узгодженого не каже про опціони, вартість яких залежить від "
        + "усієї траєкторії ціни.",
        "Дуглас Бріден (Douglas Breeden) і Роберт Літценбергер (Robert Litzenberger) ще 1978 року показали, що ціни "
        + "опціонів кол за різних цін виконання розкривають ринковий розподіл ціни для кожного строку до погашення. У статті "
        + "про ціноутворення з урахуванням усмішки, опублікованій у журналі Risk у січні 1994 року, Бруно Дюпір (Bruno "
        + "Dupire) пішов далі: якщо ціни опціонів кол відомі для кожної ціни виконання і кожного строку до погашення, то їх усі "
        + "відтворює рівно одна дифузія, волатильність якої залежить лише від часу і ціни, а формула з похідних цін за "
        + "строком до погашення і ціною виконання цю волатильність відновлює. Того ж року Емануель Дерман (Emanuel Derman) та "
        + "Ірадж Кані (Iraj Kani), а незалежно від них Марк Рубінштейн (Mark Rubinstein), побудували версії цієї ідеї "
        + "на деревах.",
        "Локальна волатильність стала стандартним способом оцінювати екзотичні опціони на акції узгоджено з біржовими. "
        + "Відомі й її обмеження: усмішка, яку вона прогнозує для пізніших дат, зсувається не в той бік, коли рухається "
        + "ціна, що привело до моделей стохастичної та змішаної локально-стохастичної волатильності, а формула ділить "
        + "на другу похідну, тож шум у котируваннях підсилюється. Лабораторія бере ціни з відомої поверхні, за "
        + "бажанням додає шум і позначає комірки, де відновленій волатильності довіряти не можна.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Поверхню показано тепловою картою: ціна виконання K по горизонталі, строк до погашення T по вертикалі, колір - значення. "
        + "Почніть зі справжньої локальної волатильності (волатильності, коли ціна в момент T дорівнює K), обчисліть "
        + "ціни опціонів кол, які з неї випливають, візьміть їх як котирування, за бажанням додайте шум і відновіть "
        + "локальну волатильність формулою Дюпіра (Dupire). Комірки, де формулі довіряти не можна, заштриховано, а не "
        + "заповнено. Нижче - один строк до погашення T* у вигляді зрізу: справжня локальна волатильність, відновлена та "
        + "імпліцитна волатильність котирувань.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Формула Дюпіра зчитує локальну волатильність з поверхні цін. Її чисельник, ∂C/∂T, показує, як швидко "
        + "опціон кол дорожчає зі строком до погашення; її знаменник містить ∂²C/∂K², кривину ціни за ціною виконання, яка за "
        + "нульової процентної ставки є саме ризик-нейтральною щільністю ціни в момент T у точці K. Там, де ця щільність "
        + "майже нульова (на крилах, а також далеко від грошей на коротких строках), формула ділить майже на ніщо.";

    /// <inheritdoc />
    public override string TheoryImpliedFlatter =>
        "Імпліцитна волатильність - це приблизно середнє локальної волатильності вздовж траєкторій, важливих для "
        + "одного опціону, тому її усмішка пологіша за локальну: біля грошей і на коротких строках нахил приблизно "
        + "вдвічі менший. Саме тому їх показано різними лініями і ніколи не змішано.";

    /// <inheritdoc />
    public override string TheoryFragility =>
        "Друга похідна за ціною виконання підсилює шум: похибка ε у кожній ціні може перетворитися на похибку до 4ε/ΔK² в "
        + "∂²C/∂K², коли котирування розташовані з кроком ΔK = 4.5. Згладжування котирувань її вгамовує ціною "
        + "зміщення: воно сплющує й справжню кривину.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryImpliedFlatter, TheoryFragility];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "S₀ = 100, процентна ставка нульова, дивідендів немає.",
        "Котирування стоять на кожній четвертій ціні виконання і кожному другому строку до погашення цінової сітки; похідні - "
            + "центральні різниці на цій грубішій сітці, тож відновлена поверхня не детальніша за котирування і найменш "
            + "точна на коротких строках і далеко від грошей.",
        "Імпліцитну волатильність знаходять оберненням кожної ціни. На найкоротших строках і далеко від грошей ціна "
            + "майже не має часової вартості, тож крихітна чисельна похибка в ній сильно зсуває імпліцитну "
            + "волатильність: там імпліцитна поверхня може сягати верхнього кольору, а зріз - мати злами, яких у моделі "
            + "немає.",
        "Заштриховані комірки не заповнюються; переоцінка замінює кожну з них найближчим допустимим значенням і "
            + "повідомляє, скільки їх.",
        "Без шуму поверхні не залежать від зерна.",
        "Усі ціни синтетичні: вони походять з наведеної вище моделі, а не з ринку.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "flat" => "Пласка волатильність",
        "equity-skew" => "Перекіс як на ринку акцій",
        "smile" => "Усмішка",
        "rising-term" => "Зростаюча строкова структура",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-flat-control" => "Контрольний випадок",
        "try-implied-flatter" => "Імпліцитна усмішка пологіша",
        "try-noise" => "Шум розквітає на крилах",
        "try-smoothing" => "Згладжування лікує, але зміщує",
        "try-term" => "Волатильність, що зростає з часом",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-flat-control" =>
            "Коли s, c і τ дорівнюють 0, локальна волатильність пласка, 20 %. Формула Дюпіра повертає її: далеко від "
            + "країв і найкоротших строків відновлена поверхня майже одного кольору, а те, що лишається, - похибка "
            + "грубої сітки котирувань.",
        "try-implied-flatter" =>
            "При T* = 0.5 порівняйте зріз: біля грошей імпліцитна лінія нахилена менш круто, ніж справжня локальна, "
            + "приблизно вдвічі.",
        "try-noise" =>
            "Додайте ціновий шум 0.01: заштриховані комірки розквітають на крилах і на коротких строках, бо друга похідна "
            + "підсилює шум.",
        "try-smoothing" =>
            "Той самий шум, згладжений на 4 одиниці ціни виконання: багато заштрихованих комірок повертається, а карта похибки "
            + "показує зміщення, яке вносить згладжування. Найбільша похибка може навіть зрости: комірки на крилах, що "
            + "повернулися, знову враховуються, і деякі з них далекі від істини.",
        "try-term" =>
            "τ = 0.4 множить локальну волатильність на 1 + 0.4·T, тобто на 1.8 при T = 2: подивіться, як справжня "
            + "локальна поверхня піднімається шкалою кольорів до її верху.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string SurfaceGroupLabel => "Поверхня";

    /// <inheritdoc />
    public override string SurfaceLabel(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "Локальна",
        Lab11Surface.Price => "Ціни",
        Lab11Surface.Implied => "Імпліцитна",
        Lab11Surface.Recovered => "Відновлена",
        Lab11Surface.Error => "Похибка",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "Базова волатильність σ₀",
        Lab11.SkewId => "Перекіс s",
        Lab11.CurvatureId => "Кривина c",
        Lab11.TermSlopeId => "Нахил строкової структури τ (за рік)",
        Lab11.NoiseId => "Шум котирувань ε (одиниці ціни)",
        Lab11.SmoothingId => "Ширина згладжування h (одиниці ціни виконання)",
        Lab11.SliceMaturityId => "Строк до погашення зрізу T* (роки)",
        Lab11.SurfaceId => SurfaceGroupLabel,
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "σ₀",
        Lab11.SkewId => "s",
        Lab11.CurvatureId => "c",
        Lab11.TermSlopeId => "τ",
        Lab11.NoiseId => "ε",
        Lab11.SmoothingId => "h",
        Lab11.SliceMaturityId => "T*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string InvalidCells => "Недійсні комірки";

    /// <inheritdoc />
    public override string InvalidCellsValue(long invalid) =>
        $"{NumberFormat.Integer(invalid)} з {NumberFormat.Integer(CellCount)}";

    /// <inheritdoc />
    public override string InvalidCellsOnEdge(long edge) => $"з них {NumberFormat.Integer(edge)} на краю сітки";

    /// <inheritdoc />
    public override string InvalidCellsTooltip =>
        "Комірки, де відновленій локальній волатильності довіряти не можна; їх заштриховано, а не заповнено.";

    /// <inheritdoc />
    public override string LargestError => "Найбільша абсолютна похибка";

    /// <inheritdoc />
    public override string LargestErrorValue(string error) => $"{error} %";

    /// <inheritdoc />
    public override string LargestErrorTooltip =>
        "Найбільша розбіжність між відновленою і справжньою локальною волатильністю на допустимих комірках з K від 60 "
        + "до 160 і T від 0.1 до 2. Заштриховані комірки не враховуються, тож число може зрости, коли комірки знову "
        + "стають допустимими.";

    /// <inheritdoc />
    public override string AtTheMoneyGroupTemplate => "При T* = {0}, K = 101.5";

    /// <inheritdoc />
    public override string AtTheMoneyGroup(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, AtTheMoneyGroupTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string TrueLocal => "Справжня локальна";

    /// <inheritdoc />
    public override string Implied => "Імпліцитна";

    /// <inheritdoc />
    public override string Recovered => "Відновлена";

    /// <inheritdoc />
    public override string AtTheMoneyTooltip =>
        "Три волатильності на зрізі при котированій ціні виконання, найближчій до S₀ = 100.";

    /// <inheritdoc />
    public override string RepricingDifference => "Розбіжність переоцінки";

    /// <inheritdoc />
    public override string CellsSubstituted(long substituted) =>
        $"замінено {Cells(substituted, NumberFormat.Integer(substituted))}";

    /// <inheritdoc />
    public override string RepricingDifferenceTooltip =>
        "Найбільша розбіжність між цінами, перерахованими з відновленої поверхні, і початковими, для K від 60 до 160 "
        + "і T від 0.1 до 2; недійсні комірки беруть найближче допустиме значення.";

    /// <inheritdoc />
    public override string NoValidCellReason => "Немає жодної допустимої комірки.";

    /// <inheritdoc />
    public override string NoImpliedVolatilityReason => "Для цієї ціни імпліцитної волатильності немає.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoValidCell => NoValidCellReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string InvalidTemplate => "Недійсна: {0}";

    /// <inheritdoc />
    public override string Invalid(Lab11CellStatus status) =>
        string.Format(CultureInfo.InvariantCulture, InvalidTemplate, InvalidReason(status));

    /// <inheritdoc />
    public override string InvalidReason(Lab11CellStatus status) => status switch
    {
        Lab11CellStatus.Edge => "на краю сітки",
        Lab11CellStatus.LowConvexity => "замала опуклість",
        Lab11CellStatus.NegativeCalendar => "ціна спадає зі строком до погашення",
        Lab11CellStatus.NotFinite => "не число",
        Lab11CellStatus.Negative => "від’ємна дисперсія",
        _ => throw Unknown(nameof(status), status),
    };

    /// <inheritdoc />
    public override string StripInvalid => "Недійсні";

    /// <inheritdoc />
    public override string StripLargestError => "Найбільша похибка";

    /// <inheritdoc />
    public override string StripChecks => "Перевірки";

    /// <inheritdoc />
    public override string SurfaceHeading(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "Справжня локальна волатильність",
        Lab11Surface.Price => "Ціни опціонів кол",
        Lab11Surface.Implied => "Імпліцитна волатильність",
        Lab11Surface.Recovered => "Відновлена локальна волатильність",
        Lab11Surface.Error => "Похибка відновленої локальної волатильності",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string HeatmapAxisX => "Ціна виконання K";

    /// <inheritdoc />
    public override string HeatmapAxisY => "Строк до погашення T (роки)";

    /// <inheritdoc />
    public override string VolatilityScaleTitle => "Волатильн. (%)";

    /// <inheritdoc />
    public override string PriceScaleTitle => "Ціна опціону кол";

    /// <inheritdoc />
    public override string ErrorScaleTitle => "Абсолютна похибка (%)";

    /// <inheritdoc />
    public override string ScaleTitle(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered => VolatilityScaleTitle,
        Lab11Surface.Price => PriceScaleTitle,
        Lab11Surface.Error => ErrorScaleTitle,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string AtMost(string value) => string.Format(CultureInfo.InvariantCulture, AtMostTemplate, value);

    /// <inheritdoc />
    public override string AtLeast(string value) => string.Format(CultureInfo.InvariantCulture, AtLeastTemplate, value);

    /// <inheritdoc />
    public override string InvalidCaptionTemplate => "Недійсних комірок: {0} з 2" + Nbsp + "550 (заштриховано)";

    /// <inheritdoc />
    public override string UndefinedCaptionTemplate => "Невизначених комірок: {0} з 2" + Nbsp + "550 (заштриховано)";

    /// <inheritdoc />
    public override string? Caption(Lab11Surface surface, long count) => surface switch
    {
        Lab11Surface.Recovered or Lab11Surface.Error => Fill(InvalidCaptionTemplate, count),
        Lab11Surface.Implied => Fill(UndefinedCaptionTemplate, count),
        Lab11Surface.Local or Lab11Surface.Price => null,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string Marker(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, MarkerTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string TooltipPositionTemplate => "T = {0} року · K = {1}";

    /// <inheritdoc />
    public override string TooltipValueTemplate(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Price => "Котирування C {0}",
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error =>
            SurfaceHeading(surface) + " {0} %",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string TooltipUndefinedImplied => "Не визначено: для цієї ціни імпліцитної волатильності немає";

    /// <inheritdoc />
    public override string SliceHeadingTemplate => "Зріз при T* = {0} року";

    /// <inheritdoc />
    public override string SliceHeading(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string SliceAxisX => "Страйк K";

    /// <inheritdoc />
    public override string SliceAxisY => "Волатильн. (%)";

    /// <inheritdoc />
    public override string SliceTrueLocalLabel => "справжня локальна";

    /// <inheritdoc />
    public override string SliceRecoveredLabel => "відновлена";

    /// <inheritdoc />
    public override string SliceImpliedLabel => "імпліцитна";

    /// <inheritdoc />
    public override string ChecksHeading => "Перевірки котирувань на відсутність арбітражу";

    /// <inheritdoc />
    public override string WithinBounds => "У межах";

    /// <inheritdoc />
    public override string FallsWithStrike => "Спадає з ціною виконання";

    /// <inheritdoc />
    public override string ConvexInStrike => "Опукла за ціною виконання";

    /// <inheritdoc />
    public override string RisesWithMaturity => "Зростає зі строком до погашення";

    /// <inheritdoc />
    public override string Pass => "пройдено";

    /// <inheritdoc />
    public override string Violations(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count == 0 ? Pass : $"{NumberFormat.Integer(count)} {ViolationsWord(count)}";
    }

    /// <inheritdoc />
    public override string SmoothingCaption =>
        "Згладжування усереднює кожне котирування з сусідніми за ціною виконання, що викривлює котирування біля країв "
        + "діапазону цін виконання, тож частина порушень тут спричинена самим згладжуванням.";

    /// <inheritdoc />
    public override string StageChartLabel => "Теплова карта обраної поверхні за ціною виконання і строком до погашення";

    /// <inheritdoc />
    public override string SliceChartLabel =>
        "Справжня локальна, відновлена та імпліцитна волатильність при одному строку до погашення";

    /// <inheritdoc />
    public override string CanvasLabel => "Поверхні волатильності та зріз";

    /// <inheritdoc />
    public override string Summary(Lab11Parameters parameters, long invalidCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var noise = parameters.Noise != 0 || parameters.Smoothing != 0
            ? $", шумом котирувань {Plain(parameters.Noise)} і згладжуванням {Plain(parameters.Smoothing)}"
            : string.Empty;
        var sigma0 = Lab11Controls.Spec(Lab11.BaseVolatilityId).ToDisplay(parameters.BaseVolatility);
        return $"Теплова карта поверхні «{SurfaceHeading(parameters.Surface).ToLowerInvariant()}» для цін виконання від 25 до "
            + $"250 і строків до погашення до 2 років, з базовою волатильністю {Plain(sigma0)} %, перекосом "
            + $"{Plain(parameters.Skew)}, кривиною {Plain(parameters.Curvature)} і нахилом строкової структури "
            + $"{Plain(parameters.TermSlope)}{noise}. "
            + $"Недійсних комірок: {NumberFormat.Prose.Integer(invalidCount)} з {NumberFormat.Prose.Integer(CellCount)}. "
            + $"Нижче - зріз при T* = {Maturity(parameters.SliceMaturity)} року.";
    }

    /// <inheritdoc />
    public override string Announcement(
        long invalidCount, string largestError, double sliceMaturity, string trueLocal, string implied, string recovered,
        long violations)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(trueLocal);
        ArgumentNullException.ThrowIfNull(implied);
        ArgumentNullException.ThrowIfNull(recovered);
        ArgumentOutOfRangeException.ThrowIfNegative(violations);
        var checks = violations == 0
            ? "Перевірки на відсутність арбітражу пройдено."
            : $"Порушень відсутності арбітражу: {NumberFormat.Prose.Integer(violations)}.";
        return $"Недійсних комірок: {NumberFormat.Prose.Integer(invalidCount)} з {NumberFormat.Prose.Integer(CellCount)}. "
            + $"Найбільша похибка {largestError}. При T* = {Maturity(sliceMaturity)}: справжня локальна {trueLocal}, "
            + $"імпліцитна {implied}, відновлена {recovered}. {checks}";
    }

    /// <inheritdoc />
    public override string LegendHeatmapGroup => "Теплова карта";

    /// <inheritdoc />
    public override string LegendColourScale => "Шкала кольорів";

    /// <inheritdoc />
    public override string LegendInvalid => "Недійсні (заштриховано)";

    /// <inheritdoc />
    public override string LegendMarker => "T* (лінія)";

    /// <inheritdoc />
    public override string LegendSliceGroup => "Зріз";

    /// <inheritdoc />
    public override string LegendTrueLocal => "Справжня локальна волатильність (пунктир)";

    /// <inheritdoc />
    public override string LegendRecovered => "Відновлена локальна волатильність (точки)";

    /// <inheritdoc />
    public override string LegendImplied => "Імпліцитна волатильність (лінія)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // A maturity to 2 decimals, as the slice heading, the marker and the summary show it.
    private static string Maturity(double t) => t.ToString("0.00", CultureInfo.InvariantCulture);

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    // Whether a count takes the "few" form (2-4, not 12-14), or the "one" form (1, not 11).
    private static bool IsOne(long count) => count % 10 == 1 && count % 100 != 11;

    private static bool IsFew(long count) => count % 10 is >= 2 and <= 4 && count % 100 is < 12 or > 14;

    // "{n} комірку" (accusative after "замінено"), "{n} комірки", "{n} комірок".
    private static string Cells(long count, string number) =>
        number + (IsOne(count) ? " комірку" : IsFew(count) ? " комірки" : " комірок");

    // "порушення" after 1-4 (not 11-14), "порушень" otherwise.
    private static string ViolationsWord(long count) => IsOne(count) || IsFew(count) ? "порушення" : "порушень";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
