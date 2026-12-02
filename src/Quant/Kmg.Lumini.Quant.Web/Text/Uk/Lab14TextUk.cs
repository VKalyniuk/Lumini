using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB14's UI strings in Ukrainian, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols, SSE, SE and numbers stay as in English. SSE is feminine (сума).
/// </summary>
public sealed class Lab14TextUk : Lab14Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Перетягніть пряму крізь хмару точок, стежте за квадратами її похибок і подивіться, як поводяться метод "
        + "найменших квадратів, його стандартні похибки, викиди та нерівномірний шум. Працює у вашому браузері.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Близько 1800 року астрономи мали більше спостережень комети чи планети, ніж невідомих у її орбіті, і "
        + "спостереження трохи суперечили одне одному. Кожне правило їх поєднання - усереднення вибраних рівнянь, "
        + "мінімізація найбільшої похибки - було окремим ремеслом.",
        "Адрієн-Марі Лежандр (Adrien-Marie Legendre), паризький математик, який працював над орбітами комет і "
        + "довжиною метра, завершив свою книгу 1805 року дев’ятисторінковим додатком, де запропонував одне загальне "
        + "правило: обирати невідомі так, щоб сума квадратів похибок була якомога меншою. Правило приводить до "
        + "невеликої системи лінійних рівнянь - нормальних рівнянь, - яку може розв’язати будь-хто, а для одного "
        + "невідомого дає звичайне середнє.",
        "Через чотири роки Карл Фрідріх Гаусс (Carl Friedrich Gauss) опублікував той самий метод, заявив, що "
        + "користувався ним із 1795 року, і обґрунтував його нормальним законом похибок, що започаткувало знамениту "
        + "суперечку про пріоритет. Пізніше в тому ж столітті праці Гальтона (Galton) про спадковість дали підігнаній "
        + "прямій назву, яку вона має досі, - регресія.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "французькою";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна точка - одна пара (x, y). Пунктирна пряма - справжня, суцільна - підгонка методом найменших квадратів, "
        + "а пряма з двома ручками - ваша: перетягніть ручку або точку на карті й стежте за своєю SSE. Карта показує "
        + "SSE для кожної прямої; її найнижча точка - це найменші квадрати.";

    /// <inheritdoc />
    public override string TheoryLeastSquaresTitle => "Метод найменших квадратів.";

    /// <inheritdoc />
    public override string TheoryLeastSquares =>
        "Для прямої c₀ + c₁x похибки дорівнюють eᵢ = yᵢ − c₀ − c₁xᵢ; метод найменших квадратів вибирає пряму з "
        + "найменшою SSE = Σeᵢ². Прирівнявши обидві похідні до нуля, отримуємо нормальні рівняння, тож b̂₁ = "
        + "Σ(x − x̄)(y − ȳ) / Σ(x − x̄)² і b̂₀ = ȳ − b̂₁x̄; SSE будь-якої іншої прямої дорівнює SSE найменших квадратів "
        + "плюс додатна чаша - це і є карта.";

    /// <inheritdoc />
    public override string TheoryHowSureTitle => "Наскільки впевнено.";

    /// <inheritdoc />
    public override string TheoryHowSure =>
        "За sₑ² = SSE/(n − 2) маємо se(b̂₁) = sₑ/√Σ(x − x̄)²; (b̂₁ − b₁)/se(b̂₁) має розподіл t Стьюдента з n − 2 "
        + "ступенями вільності, коли шум нормальний зі сталою дисперсією; за b₁ = 0 це дає тест, а також інтервал "
        + "95 %.";

    /// <inheritdoc />
    public override string TheoryCorrelationTitle => "Кореляція.";

    /// <inheritdoc />
    public override string TheoryCorrelation =>
        "b̂₁ = r·sᵧ/sₓ. Регресія x на y дає іншу пряму, з нахилом r·sₓ/sᵧ; добуток двох нахилів дорівнює r², тож дві "
        + "прямі збігаються лише тоді, коли r = 1 або r = −1.";

    /// <inheritdoc />
    public override string TheoryWhatBreaksItTitle => "Що його ламає.";

    /// <inheritdoc />
    public override string TheoryWhatBreaksIt =>
        "Точка, далека від x̄, має великий важіль, 1/n + (x − x̄)²/Σ(x − x̄)², і може сама змінити нахил. Шум, що "
        + "зростає з відстанню x від 0, залишає оцінку b̂₁ незміщеною, але робить класичні стандартні похибки хибними.";

    /// <inheritdoc />
    public override string TheoryInFinanceTitle => "У фінансах.";

    /// <inheritdoc />
    public override string TheoryInFinanceTemplate =>
        "Лабораторія {0} підганяє ту саму пряму до надлишкових дохідностей; там b̂₁ - оцінка бети, а b̂₀ - оцінка "
        + "альфи.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "За типових 50 точок оцінка нахилу зазвичай відхиляється від b₁ приблизно на 0.08; учетверо більше точок "
        + "зменшує це відхилення вдвічі.",
        "Зміна значення моделі перетворює ті самі випадкові значення; більше точок додає нові в кінці. Ваша пряма і "
        + "додаткова точка не використовують випадкових чисел.",
        "Точки за межами графіка не малюються, але враховуються під ним; показники використовують усі точки. Ваша "
        + "пряма та її похибки обрізаються на межах; ручка за ними чекає на межі зі стрілкою, що вказує назовні.",
        "Інтервали, t і p припускають нормальний шум зі сталим розкидом; за h понад 0 вони лишаються ненадійними, "
        + "скільки б точок ви не додали.",
        "Кольори карти відповідають логарифму SSE, тож дно чаші зберігає деталі; за великої кількості точок найменша "
        + "SSE може потрапити в одну клітинку.",
        "Точки змодельовано за наведеною вище моделлю; це не виміряні дані.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "clean" => "Чисті дані",
        "noisy" => "Шумні дані",
        "fan" => "Віяло",
        "flat" => "Пласка пряма",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-fit" => "Покладіть свою пряму на справжню",
        "try-leverage" => "Додайте далеку точку",
        "try-no-leverage" => "Додайте викид у центрі",
        "try-fan" => "Розгорніть шум віялом",
        "try-few" => "Підженіть п’ять точок",
        "try-two-lines" => "Побудуйте ще й регресію x на y",
        "try-no-slope" => "Підженіть пласку справжню пряму",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-fit" => "Близько до прямої найменших квадратів, але її SSE більша.",
        "try-leverage" => "Точка, далека по x, тягне за собою нахил.",
        "try-no-leverage" => "Точка посередині піднімає пряму, але майже не повертає її.",
        "try-fan" => "Залишки розходяться віялом; класична стандартна похибка нахилу замала.",
        "try-few" => "Довірчі інтервали широкі.",
        "try-two-lines" => "Дві різні прямі; добуток їхніх нахилів дорівнює r².",
        "try-no-slope" => "Тест нахилу зазвичай нічого не знаходить.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DataGroup => "Дані";

    /// <inheritdoc />
    public override string TrialLineGroup => "Ваша пряма";

    /// <inheritdoc />
    public override string ExtraPointGroup => "Додаткова точка";

    /// <inheritdoc />
    public override string ShowGroup => "Показати";

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "Справжній вільний член b₀",
        Lab14.SlopeId => "Справжній нахил b₁",
        Lab14.NoiseId => "Шум s",
        Lab14.HeteroskedasticityId => "Гетероскедастичність h",
        Lab14.PointsId => "Кількість точок n",
        Lab14.TrialInterceptId => "Вільний член c₀",
        Lab14.TrialSlopeId => "Нахил c₁",
        Lab14.ExtraId => "Додаткова точка",
        Lab14.ExtraXId => "x точки",
        Lab14.ExtraYId => "y точки",
        Lab14.SquaresId => "Квадрати залишків",
        Lab14.ReverseId => "Обернена регресія (x на y)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "b₀",
        Lab14.SlopeId => "b₁",
        Lab14.NoiseId => "s",
        Lab14.HeteroskedasticityId => "h",
        Lab14.PointsId => "n",
        Lab14.TrialInterceptId => "c₀",
        Lab14.TrialSlopeId => "c₁",
        Lab14.ExtraXId => "x точки",
        Lab14.ExtraYId => "y точки",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string FitOls => "Підігнати МНК";

    /// <inheritdoc />
    public override string FitOlsTooltip => "Сумістіть вашу пряму з прямою найменших квадратів.";

    /// <inheritdoc />
    public override string FitOlsClampNote =>
        "Пряма найменших квадратів лежить поза діапазоном повзунків; ваша пряма зупиняється на його межі.";

    /// <inheritdoc />
    public override string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} {PointsWord(points)}";
    }

    /// <inheritdoc />
    public override string NeedsOnePoint => "Потрібна щонайменше 1 точка.";

    /// <inheritdoc />
    public override string NeedsTwoPoints => "Потрібно щонайменше 2 точки.";

    /// <inheritdoc />
    public override string NeedsThreePoints => "Потрібно щонайменше 3 точки.";

    /// <inheritdoc />
    public override string XNoSpread => "Немає розкиду по x.";

    /// <inheritdoc />
    public override string YNoSpread => "Немає розкиду по y.";

    /// <inheritdoc />
    public override string ResidualsNoSpread => "Залишки не мають розкиду.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, Lab14NoSpread noSpread = Lab14NoSpread.X) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPoints,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreePoints,
        NoSpread => noSpread switch
        {
            Lab14NoSpread.X => XNoSpread,
            Lab14NoSpread.Y => YNoSpread,
            Lab14NoSpread.Residuals => ResidualsNoSpread,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Точки";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Точки, згенеровані досі, і обсяг вибірки n. Коли додаткову точку ввімкнено, кожен показник використовує і її.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} {PointsWord(n)}";

    /// <inheritdoc />
    public override string SampleColumn => "Вибірка";

    /// <inheritdoc />
    public override string TheoryColumn => "Теорія";

    /// <inheritdoc />
    public override string Interval(string lower, string upper) => $"від {lower} до {upper}";

    /// <inheritdoc />
    public override string TrialSse => "SSE, ваша пряма";

    /// <inheritdoc />
    public override string TrialSseTooltip =>
        "Сума квадратів вертикальних похибок вашої прямої c₀ + c₁x за показаними точками.";

    /// <inheritdoc />
    public override string LeastSquaresSse => "SSE, найменші квадрати";

    /// <inheritdoc />
    public override string LeastSquaresSseTooltip =>
        "Найменша SSE, якої може досягти пряма; пряма найменших квадратів її досягає.";

    /// <inheritdoc />
    public override string InterceptEstimateTooltip => "Вільний член за методом найменших квадратів, ȳ − b̂₁x̄.";

    /// <inheritdoc />
    public override string TrueInterceptTooltip => "Справжній вільний член.";

    /// <inheritdoc />
    public override string InterceptStandardError => "SE для b̂₀";

    /// <inheritdoc />
    public override string InterceptStandardErrorTooltip =>
        "Стандартна похибка b̂₀, sₑ·√(1/n + x̄²/∑(x − x̄)²); припускає сталий шум.";

    /// <inheritdoc />
    public override string InterceptInterval => "Інтервал 95 % для b₀";

    /// <inheritdoc />
    public override string InterceptIntervalTooltip =>
        "b̂₀ ± t·SE, t за розподілом Стьюдента з n − 2 ступенями вільності. За сталого шуму покриває b₀ приблизно в "
        + "95 запусках зі 100.";

    /// <inheritdoc />
    public override string SlopeEstimateTooltip => "Нахил за методом найменших квадратів, ∑(x − x̄)(y − ȳ)/∑(x − x̄)².";

    /// <inheritdoc />
    public override string TrueSlopeTooltip => "Справжній нахил.";

    /// <inheritdoc />
    public override string SlopeStandardError => "SE для b̂₁";

    /// <inheritdoc />
    public override string SlopeStandardErrorTooltip =>
        "Стандартна похибка b̂₁, sₑ/√∑(x − x̄)²; припускає сталий шум.";

    /// <inheritdoc />
    public override string SlopeInterval => "Інтервал 95 % для b₁";

    /// <inheritdoc />
    public override string SlopeIntervalTooltip =>
        "b̂₁ ± t·SE, t за розподілом Стьюдента з n − 2 ступенями вільності. За сталого шуму покриває b₁ приблизно в "
        + "95 запусках зі 100.";

    /// <inheritdoc />
    public override string SlopeT => "t для b̂₁ = 0";

    /// <inheritdoc />
    public override string SlopeTTooltip =>
        "b̂₁, поділена на свою стандартну похибку: на скільки стандартних похибок нахил віддалений від 0.";

    /// <inheritdoc />
    public override string SlopePValue => "p-значення";

    /// <inheritdoc />
    public override string SlopePValueTooltip =>
        "Двобічне p-значення цього t за розподілом Стьюдента з n − 2 ступенями вільності; нижче 0.05 нахил значущий "
        + "на рівні 5 %.";

    /// <inheritdoc />
    public override string RSquaredTooltip =>
        "Частка дисперсії y, яку пояснює пряма найменших квадратів, 1 − SSE/∑(y − ȳ)².";

    /// <inheritdoc />
    public override string TheoryRSquaredTooltip =>
        "3b₁²/(3b₁² + σ²), де σ² = s²(1 + 3h + 3h²) - дисперсія шуму, усереднена за x; x рівномірна на [−3, 3], "
        + "дисперсія 3.";

    /// <inheritdoc />
    public override string CorrelationTooltip => "Вибіркова кореляція x і y; r² = R².";

    /// <inheritdoc />
    public override string TrueCorrelationTooltip => "Справжня кореляція x і y: знак b₁, помножений на √R².";

    /// <inheritdoc />
    public override string ResidualStandardError => "Залишкова SE sₑ";

    /// <inheritdoc />
    public override string ResidualStandardErrorTooltip => "√(SSE/(n − 2)) - типовий розмір залишку.";

    /// <inheritdoc />
    public override string TheoryResidualStandardError => "Залишкова SE";

    /// <inheritdoc />
    public override string TheoryResidualStandardErrorTooltip =>
        "s·√(1 + 3h + 3h²) - стандартне відхилення шуму, усереднене за x; s, коли h = 0.";

    /// <inheritdoc />
    public override string ReverseSlope => "Нахил x на y";

    /// <inheritdoc />
    public override string ReverseSlopeTooltip => "Нахил dx/dy прямої, що передбачає x за y, r·sₓ/sᵧ.";

    /// <inheritdoc />
    public override string SlopeProduct => "Добуток нахилів";

    /// <inheritdoc />
    public override string SlopeProductTooltip => "b̂₁, помножене на нахил x на y; завжди дорівнює r².";

    /// <inheritdoc />
    public override string SlopeWithoutExtra => "b̂₁ без точки";

    /// <inheritdoc />
    public override string SlopeWithoutExtraTooltip =>
        "Нахил за методом найменших квадратів лише за згенерованими точками, без додаткової точки.";

    /// <inheritdoc />
    public override string ExtraLeverage => "Важіль точки";

    /// <inheritdoc />
    public override string ExtraLeverageTooltip =>
        "1/n + (xₒ − x̄)²/∑(x − x̄)², де n і суми враховують точку: близько 1/n у середині даних, до 1 далеко по x.";

    /// <inheritdoc />
    public override string ConstantNoiseNote =>
        "Шум зростає з відстанню x від 0, але ці стандартні похибки вважають його сталим: тут вони ненадійні, а "
        + "похибка нахилу замала.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var theory = snapshot.Theory;
        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} з {NumberFormat.Prose.Integer(snapshot.Points)} {PointsOf(snapshot.Points)}. "
            + $"Оцінка нахилу {NumberFormat.EstimateSpoken(fit.Slope, Powers)}, справжній {NumberFormat.RealSpoken(theory.Slope, Powers)}. "
            + $"Оцінка вільного члена {NumberFormat.EstimateSpoken(fit.Intercept, Powers)}, справжній {NumberFormat.RealSpoken(theory.Intercept, Powers)}. "
            + $"Ваша SSE {NumberFormat.EstimateSpoken(snapshot.TrialSse, Powers)}, найменші квадрати {NumberFormat.EstimateSpoken(fit.Sse, Powers)}. "
            + $"R² {NumberFormat.EstimateSpoken(fit.RSquared, Powers)}, теорія {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    /// <inheritdoc />
    public override string StripPoints => "Точки";

    /// <inheritdoc />
    public override string StripSse => "Ваша SSE";

    /// <inheritdoc />
    public override string ScatterAxisX => "x";

    /// <inheritdoc />
    public override string ScatterAxisY => "y";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "Точок за межами графіка: {0} з {1}";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string MapHeading => "Сума квадратів похибок за (c₀, c₁)";

    /// <inheritdoc />
    public override string MapAxisX => "Вільний член c₀";

    /// <inheritdoc />
    public override string MapAxisY => "Нахил c₁";

    /// <inheritdoc />
    public override string MapContours =>
        "Лінії рівня для SSE, що в 1.25, 1.5, 2, 3, 5 і 9 разів перевищує найменшу.";

    /// <inheritdoc />
    public override string MapNoSpread =>
        "Немає розкиду по x: найменша SSE досягається вздовж прямої, тож ліній рівня немає.";

    /// <inheritdoc />
    public override string ResidualsHeading => "Залишки";

    /// <inheritdoc />
    public override string ResidualsAxisX => "x";

    /// <inheritdoc />
    public override string ResidualsAxisY => "Залишок";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Точки (x, y) як діаграма розсіювання зі справжньою прямою, прямою найменших квадратів і вашою прямою";

    /// <inheritdoc />
    public override string MapChartLabel =>
        "Сума квадратів похибок для кожної прямої за вільним членом c₀ і нахилом c₁, з вашою прямою і мінімумом "
        + "найменших квадратів";

    /// <inheritdoc />
    public override string ResidualsChartLabel => "Залишки найменших квадратів залежно від x";

    /// <inheritdoc />
    public override string CanvasLabel => "Точки з трьома прямими, карта SSE і залишки";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var b0 = NumberFormat.Prose.Plain(parameters.Intercept);
        var b1 = NumberFormat.Prose.Plain(parameters.Slope);
        var c0 = NumberFormat.Prose.Plain(parameters.TrialIntercept);
        var c1 = NumberFormat.Prose.Plain(parameters.TrialSlope);

        string lead;
        if (k < 1)
        {
            lead = $"Точок поки немає: показано справжню пряму з вільним членом {b0} і нахилом {b1} (пунктир) і вашу "
                + $"пряму з вільним членом {c0} і нахилом {c1}.";
        }
        else
        {
            var points = k == 1 ? "1 точка" : $"{NumberFormat.Prose.Integer(k)} {PointsWord(k)}";
            var trueLine = $"справжньою прямою з вільним членом {b0} і нахилом {b1} (пунктир)";
            var trialLine = $"вашою прямою з вільним членом {c0} і нахилом {c1}";
            const string below =
                " Нижче - карта SSE за (c₀, c₁) з точкою вашої прямої та мінімумом найменших квадратів, а також "
                + "залишки найменших квадратів залежно від x.";
            if (fit.Slope.IsDefined)
            {
                lead = $"{points} (x, y) зі {trueLine}, прямою найменших квадратів із нахилом {ProseReal(fit.Slope)} і "
                    + $"{trialLine}, чия SSE дорівнює {ProseReal(snapshot.TrialSse)} проти "
                    + $"{ProseReal(fit.Sse)} у найменших квадратів.{below}";
            }
            else
            {
                var sse = snapshot.TrialSse.IsDefined ? $", чия SSE дорівнює {ProseReal(snapshot.TrialSse)}" : string.Empty;
                lead = $"{points} (x, y) зі {trueLine} і {trialLine}{sse}. Прямої найменших квадратів немає. "
                    + $"{ForUndefined(fit.Slope.Reason!)}{below}";
            }
        }

        var map = fit.Count < 2
            ? MapNoDataSentence
            : fit.Intercept.IsDefined
                ? " " + MapContours
                : fit.Sxx == 0 ? " " + MapNoSpread : string.Empty;

        return lead + map
            + (parameters.HasExtra ? ExtraSentence(parameters, snapshot) : string.Empty)
            + (parameters.ShowSquares ? SquaresSentence : string.Empty)
            + (parameters.ShowReverse ? ReverseSentence(snapshot) : string.Empty)
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Забагато точок, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Integer(parameters.Points)} "
            + $"{PointsWord(parameters.Points)} обчислюються у вашому браузері. Тим часом показано справжню пряму з "
            + $"вільним членом {NumberFormat.Prose.Plain(parameters.Intercept)} і нахилом {NumberFormat.Prose.Plain(parameters.Slope)} "
            + $"і вашу пряму з вільним членом {NumberFormat.Prose.Plain(parameters.TrialIntercept)} і нахилом "
            + $"{NumberFormat.Prose.Plain(parameters.TrialSlope)}."
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <inheritdoc />
    public override string MapNoDataSentence => " Карті SSE і залишкам потрібно щонайменше 2 точки.";

    /// <inheritdoc />
    public override string ExtraSentence(Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var leverage = snapshot.ExtraLeverage is { } value ? ProseReal(value) : NumberFormat.Undefined;
        var without = snapshot.FitWithoutExtra is { } fit ? ProseReal(fit.Slope) : NumberFormat.Undefined;
        return $" Додаткова точка розташована в ({NumberFormat.Prose.Plain(parameters.ExtraX)}, "
            + $"{NumberFormat.Prose.Plain(parameters.ExtraY)}) з важелем {leverage}; без неї нахил найменших квадратів "
            + $"дорівнює {without}.";
    }

    /// <inheritdoc />
    public override string SquaresSentence =>
        " Кожну похибку вашої прямої намальовано квадратом; їхня загальна площа - ваша SSE.";

    /// <inheritdoc />
    public override string ReverseSentence(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $" Крапкова пряма - регресія x на y; добуток двох нахилів дорівнює r² = {ProseReal(snapshot.Fit.RSquared)}.";
    }

    /// <inheritdoc />
    public override string HeteroskedasticSentence(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $" Шум зростає з відстанню x від 0 (h = {NumberFormat.Prose.Plain(parameters.Heteroskedasticity)}).";
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Діаграма розсіювання";

    /// <inheritdoc />
    public override string LegendPoints => "Спостереження (точки)";

    /// <inheritdoc />
    public override string LegendNewestPoint => "Найновіша точка";

    /// <inheritdoc />
    public override string LegendTrueLine => "Справжня пряма (пунктир)";

    /// <inheritdoc />
    public override string LegendLeastSquares => "Найменші квадрати";

    /// <inheritdoc />
    public override string LegendTrialLine => "Ваша пряма (з ручками)";

    /// <inheritdoc />
    public override string LegendTrialErrors => "Похибки вашої прямої";

    /// <inheritdoc />
    public override string LegendSquares => "Квадрати похибок";

    /// <inheritdoc />
    public override string LegendExtraPoint => "Додаткова точка (з кільцем)";

    /// <inheritdoc />
    public override string LegendWithoutExtra => "Найменші квадрати без додаткової точки (пунктир)";

    /// <inheritdoc />
    public override string LegendReverse => "Регресія x на y (крапкова)";

    /// <inheritdoc />
    public override string LegendMapGroup => "Карта SSE";

    /// <inheritdoc />
    public override string LegendMapLeastSquares => "Найменші квадрати (кільце)";

    /// <inheritdoc />
    public override string LegendMapTrial => "Ваша пряма (точка)";

    /// <inheritdoc />
    public override string LegendResidualsGroup => "Залишки";

    /// <inheritdoc />
    public override string LegendResiduals => "Залишки прямої найменших квадратів";

    /// <inheritdoc />
    public override string LegendExtraResidual => "Залишок додаткової точки";

    // The noun after a count: one for 1, 21, ...; few for 2-4, 22-24, ...; many otherwise (11-14 included).
    private static string Plural(long count, string one, string few, string many) =>
        (count % 10, count % 100) switch
        {
            (1, not 11) => one,
            ( >= 2 and <= 4, < 12 or > 14) => few,
            _ => many,
        };

    // "точка" after 1, "точки" after 2-4, "точок" otherwise (nominative after a count).
    private static string PointsWord(long count) => Plural(count, "точка", "точки", "точок");

    // After "з {n}", the genitive: "точки" after a count ending in 1 (not 11), "точок" otherwise.
    private static string PointsOf(long count) => count % 10 == 1 && count % 100 != 11 ? "точки" : "точок";

    // An estimate in prose at 4 significant digits, "—" when undefined.
    private static string ProseReal(Estimate estimate) =>
        estimate.IsDefined ? NumberFormat.Prose.Real(estimate.Value) : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
