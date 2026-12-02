using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// LAB13's UI strings in Ukrainian, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); a person's name gives its Latin form at first use
/// (spec Q-059); symbols and numbers stay as in English. The slice chart's y title is "Щільн.", as
/// on LAB10's 800 x 200 distribution chart, to fit three lines at 320 px (DEC-443).
/// </summary>
public sealed class Lab13TextUk : Lab13Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} помножене на 10 у степені {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} помножене на 10 у степені мінус {1}";

    /// <inheritdoc />
    public override string Description =>
        "Згенеруйте пари випадкових значень, простежте, як вони змінюються разом, і подивіться, що вимірюють "
        + "коваріація і кореляція - і чого вони не помічають.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "У 1880-х роках Френсіс Гальтон (Francis Galton) керував у Лондоні антропометричною лабораторією, де "
        + "відвідувачі платили кілька пенсів, щоб їм виміряли зріст, розмах рук, силу стиску та інші ознаки. Він уже "
        + "вивчав, як зріст дітей пов’язаний зі зростом батьків, і виявив, що в незвичайно високих батьків зазвичай "
        + "високі діти, але вже не настільки незвичайно. Він назвав це регресією. Наступне питання було загальнішим: "
        + "наскільки тісно пов’язані два виміри однієї людини?",
        "У статті, прочитаній у Королівському товаристві в грудні 1888 року, Гальтон дав відповідь. Він вимірював "
        + "кожну ознаку в одиницях її власного розкиду, тож зріст і довжина передпліччя ставали порівнянними, і "
        + "виявив, що пряма, яка їх пов’язує, тоді має один нахил, правильний в обох напрямках. Це єдине число - між "
        + "відсутністю зв’язку і досконалим зв’язком - він назвав індексом ко-реляції. Згодом Карл Пірсон (Karl "
        + "Pearson) дав йому формулу, якою користуються сьогодні, - кореляцію моментів добутку.",
        "Пірсон застосував її до вивчення спадковості, а 1904 року Чарлз Спірмен (Charles Spearman) побудував теорію "
        + "інтелекту на кореляціях між результатами тестів. Кореляція стала одним із найуживаніших чисел у науці - і "
        + "одним із тих, які найчастіше тлумачать хибно. Вона вимірює, наскільки добре пряма описує дві величини "
        + "разом, і нічого більше. Лабораторія генерує пари з однаковою кореляцією з дуже різних форм, а також пари "
        + "без жодної кореляції, які все одно пов’язані між собою.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Кожна точка - одна пара (X, Y). Уздовж верхнього і правого країв - гістограми окремо X і окремо Y, "
        + "маргінальні розподіли. Для нормального сімейства пунктирні еліпси охоплюють близько 39 % і 86 % пар. "
        + "Затінена смуга вибирає пари, чия X лежить поблизу x₀; гістограма нижче показує їхню Y - умовний розподіл Y "
        + "за умови, що X поблизу x₀, - а для нормального сімейства ще й його теоретичну щільність. Коли показано "
        + "незалежну пару, кожна точка стоїть у (σₓZ₁, σᵧZ₂); якщо вимкнути цей показ, точка переходить у своє корельоване "
        + "положення - це і є дія множника Холецького.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Коваріація - це середній добуток двох відхилень від їхніх середніх: додатна, коли величини схильні бути "
        + "великими разом, від’ємна, коли одна велика, а друга мала. Її величина залежить від одиниць; поділивши на "
        + "обидва стандартні відхилення, отримуємо кореляцію ρ від −1 до 1, яка від одиниць не залежить. Кореляція "
        + "вимірює лише лінійну залежність: дві величини можуть бути тісно пов’язані й усе ж мати кореляцію 0, як "
        + "показує сімейство параболи. Для двовимірного нормального розподілу ρ = 0 означає незалежність; загалом - "
        + "ні. Чотири набори даних Анскомба (Anscombe) 1973 року показують те саме: однакові кореляції, зовсім різні "
        + "картини.";

    /// <inheritdoc />
    public override string TheoryMatrices =>
        "Коваріаційна матриця Σ містить обидві дисперсії і коваріацію. Кожна коваріаційна матриця додатно "
        + "напіввизначена: жодна комбінація змінних не має від’ємної дисперсії. У двох вимірах допустиме будь-яке ρ "
        + "від −1 до 1, але три кореляції можуть бути неможливими разом: 0.9 між A і B та між B і C, але −0.9 між A і "
        + "C не описують жодних даних. Множник Холецького L - нижньотрикутна матриця, для якої L·Lᵀ = Σ; множення "
        + "пари незалежних стандартних нормальних величин на L дає пару з коваріацією Σ - саме так отримують "
        + "корельовані нормальні величини.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMatrices];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Усі сімейства мають середні 0 і дисперсії σₓ² і σᵧ², тож різниться лише форма залежності.",
        "Сімейство t Стьюдента має важкі хвости: кілька далеких пар сильно зсувають вибіркову коваріацію, а кореляцію "
        + "- менше.",
        "Зміна значення моделі перетворює ті самі випадкові значення; більше точок додає нові в кінці.",
        "Точки за межами графіка не малюються, але враховуються під ним; показники використовують усі точки.",
        "Теорія зрізу - це значення в x₀, центрі смуги; смуга має ширину, тож вибірка стабілізується трохи осторонь "
        + "від нього.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "independent" => "Незалежні (ρ = 0)",
        "strong-positive" => "Сильна додатна (ρ = 0.8)",
        "negative" => "Від’ємна (ρ = −0.6)",
        "heavy-tails" => "Важкі хвости (t Стьюдента, ρ = 0.6)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-scale" => "Одиниці змінюють коваріацію",
        "try-same-r" => "Те саме r, інша картина",
        "try-zero-not-independent" => "Нуль - не незалежність",
        "try-small-sample" => "Кореляція з нічого",
        "try-condition" => "Знання X звужує Y",
        "try-cholesky" => "Подивіться на дію L",
        "try-near-singular" => "Майже один вимір",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-scale" =>
            "σₓ подвоюється: коваріація теж подвоюється, а r не змінюється. Кореляція - це коваріація без одиниць.",
        "try-same-r" =>
            "Сімейство суміші має те саме теоретичне ρ = 0.6, що й типове, але більшість пар незалежні; усю кореляцію "
            + "створює невеликий далекий кластер.",
        "try-zero-not-independent" =>
            "Y - це X² плюс шум: знання X багато каже про Y, проте r близьке до 0. Кореляція бачить лише прямі.",
        "try-small-sample" =>
            "Двадцять незалежних пар: r за модулем часто сягає 0.2 або більше - випадково. Збільште кількість точок n "
            + "і подивіться, як r стабілізується біля 0.",
        "try-condition" =>
            "За ρ = 0.8 пари поблизу x₀ = 2 мають Y із центром біля 1.6 і розкидом 0.6 замість 1.",
        "try-cholesky" =>
            "Це незалежні пари (σₓZ₁, σᵧZ₂). Вимкніть перемикач: кожна точка переміщується в L·(Z₁, Z₂), і коло стає "
            + "еліпсом.",
        "try-near-singular" =>
            "За ρ = 0.99 нижній правий елемент L дорівнює приблизно 0.14: пари майже лежать на прямій, і Σ близька до "
            + "виродженої.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab13.FamilyId => "Сімейство",
        Lab13.CorrelationId => "Кореляція ρ",
        Lab13.ScaleXId => "Масштаб σₓ",
        Lab13.ScaleYId => "Масштаб σᵧ",
        Lab13.PointsId => "Кількість точок n",
        Lab13.SliceCentreId => "Центр зрізу x₀ (в одиницях σₓ)",
        Lab13.IndependentId => "Показати незалежну пару (Z₁, Z₂)",
        Lab13.EllipseId => "Еліпси коваріації",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab13.CorrelationId => "ρ",
        Lab13.ScaleXId => "σₓ",
        Lab13.ScaleYId => "σᵧ",
        Lab13.PointsId => "n",
        Lab13.SliceCentreId => "x₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string FamilyLabel(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "Нормальне",
        Lab13Family.StudentT => "t Стьюдента (3 ступені вільності)",
        Lab13Family.Mixture => "Суміш із кластером викидів",
        Lab13Family.Parabola => "Парабола (Y залежить від X², плюс шум)",
        _ => throw Unknown(nameof(family), family),
    };

    /// <inheritdoc />
    public override string CorrelationParabolaNote => "Для цього сімейства кореляція дорівнює 0.";

    /// <inheritdoc />
    public override string NormalFamilyOnlyNote => "Показано лише для нормального сімейства.";

    /// <inheritdoc />
    public override string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} {PointsWord(points)}";
    }

    /// <inheritdoc />
    public override string NeedsTwoPoints => "Потрібно щонайменше 2 точки.";

    /// <inheritdoc />
    public override string NeedsOnePointInSlice => "Потрібна щонайменше 1 точка в зрізі.";

    /// <inheritdoc />
    public override string NeedsTwoPointsInSlice => "Потрібно щонайменше 2 точки в зрізі.";

    /// <inheritdoc />
    public override string SingularCovariance => "Вибіркова коваріаційна матриця вироджена.";

    /// <inheritdoc />
    public override string NoSpreadInPoints => "Точки не мають розкиду.";

    /// <inheritdoc />
    public override string SliceTheoryUnavailable => "Теорія недоступна для цього сімейства";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, bool inSlice = false) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } when inSlice => NeedsOnePointInSlice,
        NeedsAtLeastObservations { Count: 2 } when inSlice => NeedsTwoPointsInSlice,
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoPoints,
        LabEngine.SingularCovariance => SingularCovariance,
        NoSpread => NoSpreadInPoints,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Точки";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Пари, згенеровані досі, і обсяг вибірки n. Кожен показник використовує їх усі.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} {PointsWord(n)}";

    /// <inheritdoc />
    public override string SampleColumn => "Вибірка";

    /// <inheritdoc />
    public override string TheoryColumn => "Теорія";

    /// <inheritdoc />
    public override string Covariance => "Коваріація";

    /// <inheritdoc />
    public override string Correlation => "Кореляція r";

    /// <inheritdoc />
    public override string VarianceX => "Дисперсія X";

    /// <inheritdoc />
    public override string VarianceY => "Дисперсія Y";

    /// <inheritdoc />
    public override string SliceCount => "Точки в зрізі";

    /// <inheritdoc />
    public override string SliceMean => "Середнє Y у зрізі";

    /// <inheritdoc />
    public override string SliceStandardDeviation => "Станд. відхилення Y у зрізі";

    /// <inheritdoc />
    public override string CovarianceMatrix => "Коваріаційна матриця Σ";

    /// <inheritdoc />
    public override string CholeskyFactor => "Множник Холецького L";

    /// <inheritdoc />
    public override string CovarianceTooltip =>
        "Вибіркова коваріація X і Y - середній добуток їхніх відхилень від середніх, з дільником k − 1. Завжди для "
        + "корельованих пар, навіть коли показано незалежну пару.";

    /// <inheritdoc />
    public override string TrueCovarianceTooltip => "Справжня коваріація ρσₓσᵧ; 0 для сімейства параболи.";

    /// <inheritdoc />
    public override string CorrelationTooltip =>
        "Вибіркова кореляція: коваріація, поділена на обидва вибіркові стандартні відхилення. Від −1 до 1 і однакова "
        + "в будь-яких одиницях.";

    /// <inheritdoc />
    public override string TrueCorrelationTooltip => "Справжня кореляція ρ; 0 для сімейства параболи.";

    /// <inheritdoc />
    public override string VarianceXTooltip => "Вибіркова дисперсія X з дільником k − 1.";

    /// <inheritdoc />
    public override string VarianceYTooltip => "Вибіркова дисперсія Y з дільником k − 1.";

    /// <inheritdoc />
    public override string SliceCountTooltip =>
        "Точки, чия X лежить у затіненій смузі, не далі ніж 0.25σₓ від її центру x₀σₓ.";

    /// <inheritdoc />
    public override string SliceCountNoTheory => "Кількість не має теоретичного значення.";

    /// <inheritdoc />
    public override string SliceMeanTooltip => "Середнє Y за точками зрізу.";

    /// <inheritdoc />
    public override string TrueSliceMeanTooltip =>
        "Умовне середнє нормального сімейства в центрі смуги, ρσᵧx₀; 0 для незалежної пари.";

    /// <inheritdoc />
    public override string SliceSdTooltip =>
        "Стандартне відхилення Y за точками зрізу з дільником (точки в зрізі) − 1.";

    /// <inheritdoc />
    public override string TrueSliceSdTooltip =>
        "Умовне стандартне відхилення нормального сімейства, σᵧ√(1 − ρ²); σᵧ для незалежної пари.";

    /// <inheritdoc />
    public override string SigmaTooltip =>
        "Вибіркові дисперсії на діагоналі, вибіркова коваріація поза нею. Завжди для корельованих пар.";

    /// <inheritdoc />
    public override string TrueSigmaTooltip => "σₓ² і σᵧ² на діагоналі, ρσₓσᵧ поза нею.";

    /// <inheritdoc />
    public override string CholeskyTooltip => "Нижньотрикутна матриця L, для якої L·Lᵀ дорівнює вибірковій Σ.";

    /// <inheritdoc />
    public override string TrueCholeskyTooltip => "σₓ і 0 у першому рядку, ρσᵧ і σᵧ√(1 − ρ²) у другому.";

    /// <inheritdoc />
    public override string MatrixEntryName(bool theory, string matrix, int row, int column, string value) =>
        $"{(theory ? TheoryColumn : SampleColumn)}, {matrix}, рядок {row}, стовпець {column}: {value}";

    /// <inheritdoc />
    public override string ScatterAxisX => "X";

    /// <inheritdoc />
    public override string ScatterAxisY => "Y";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "Точок за межами графіка: {0} з {1}";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string IndependentCaption => "Показано незалежну пару (Z₁, Z₂)";

    /// <inheritdoc />
    public override string SliceHeadingTemplate => "Y для X поблизу {0}";

    /// <inheritdoc />
    public override string SliceHeading(double centre)
    {
        if (!double.IsFinite(centre))
        {
            return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, string.Empty);
        }

        var rounded = double.Parse(centre.ToString("G3", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, NumberFormat.Prose.Plain(rounded == 0 ? 0 : rounded));
    }

    /// <inheritdoc />
    public override string SliceAxisX => "Y";

    /// <inheritdoc />
    public override string SliceAxisY => "Щільн.";

    /// <inheritdoc />
    public override string LegendSample => "Вибірка";

    /// <inheritdoc />
    public override string LegendTheory => "Теорія (нормальне сімейство)";

    /// <inheritdoc />
    public override string SliceEmpty => "Поблизу x₀ точок поки немає.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab13Snapshot snapshot, long points)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var sliceTheory = theory is { HasSliceTheory: true, SliceMean: { } mean }
            ? $", теорія {NumberFormat.RealSpoken(mean, Powers)}"
            : string.Empty;
        var slice = snapshot.SliceCount == 1
            ? "1 точка"
            : $"{NumberFormat.Prose.Integer(snapshot.SliceCount)} {PointsWord(snapshot.SliceCount)}";

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} з {NumberFormat.Prose.Integer(points)} {PointsOf(points)}. "
            + $"Коваріація {NumberFormat.EstimateSpoken(snapshot.Covariance, Powers)}, справжня {NumberFormat.RealSpoken(theory.Covariance, Powers)}. "
            + $"Кореляція r {NumberFormat.EstimateSpoken(snapshot.Correlation, Powers)}, справжнє ρ {NumberFormat.RealSpoken(theory.Correlation, Powers)}. "
            + $"{slice} у зрізі, середнє Y {NumberFormat.EstimateSpoken(snapshot.SliceMean, Powers)}{sliceTheory}.";
    }

    /// <inheritdoc />
    public override string StripPoints => "Точки";

    /// <inheritdoc />
    public override string StripSlice => "У зрізі";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Пари (X, Y) як діаграма розсіювання з гістограмами X та Y уздовж її країв, еліпсами коваріації і смугою "
        + "зрізу";

    /// <inheritdoc />
    public override string SliceChartLabel =>
        "Гістограма Y для точок з X поблизу x₀ з теоретичною щільністю нормального сімейства";

    /// <inheritdoc />
    public override string CanvasLabel => "Пари з маргінальними гістограмами та Y у зрізі";

    /// <inheritdoc />
    public override string FamilyInProse(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "нормального сімейства",
        Lab13Family.StudentT => "сімейства t Стьюдента",
        Lab13Family.Mixture => "сімейства суміші",
        Lab13Family.Parabola => "сімейства параболи",
        _ => throw Unknown(nameof(family), family),
    };

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab13Parameters parameters, Estimate correlation, long sliceCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(correlation);
        var family = FamilyInProse(parameters.Family);
        var rho = NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation);
        var closing = EllipsesSentence(parameters) + IndependentSentence(parameters);

        if (k < 1)
        {
            return $"Точок поки немає: показано порожню діаграму розсіювання {family}, справжнє ρ = {rho}." + closing;
        }

        var pairs = k == 1 ? "1 пара" : $"{NumberFormat.Prose.Integer(k)} {Plural(k, "пара", "пари", "пар")}";
        var r = correlation.IsDefined ? NumberFormat.Prose.Real(correlation.Value) : NumberFormat.Undefined;
        var centre = NumberFormat.Prose.Real(parameters.SliceCentre * parameters.ScaleX, 3);
        var below = sliceCount switch
        {
            0 => $"Нижче: точок з X поблизу {centre} поки немає.",
            1 => $"Нижче - гістограма Y для 1 точки з X поблизу {centre}.",
            _ => $"Нижче - гістограма Y для {NumberFormat.Prose.Integer(sliceCount)} {PointsOf(sliceCount)} з X поблизу {centre}.",
        };

        return $"{pairs} (X, Y) з {family}, справжнє ρ = {rho}, σₓ = {NumberFormat.Prose.Plain(parameters.ScaleX)} "
            + $"і σᵧ = {NumberFormat.Prose.Plain(parameters.ScaleY)}, з вибірковою кореляцією r = {r} і гістограмами X "
            + $"та Y уздовж верхнього і правого країв. {below}{closing}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Забагато точок, щоб обчислити їх заздалегідь: {NumberFormat.Prose.Integer(parameters.Points)} "
            + $"{PointsWord(parameters.Points)} обчислюються у вашому браузері. Тим часом показано осі для "
            + $"{FamilyInProse(parameters.Family)}, справжнє ρ = {NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation)}."
            + EllipsesSentence(parameters) + IndependentSentence(parameters);
    }

    /// <inheritdoc />
    public override string EllipsesSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters is { Family: Lab13Family.Normal, ShowsEllipses: true }
            ? " Пунктирні еліпси коваріації охоплюють близько 39 % і 86 % пар."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string IndependentSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.IndependentView
            ? " Показано незалежну пару (Z₁, Z₂); коваріація, r і матриці й далі описують корельовані пари."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Діаграма розсіювання";

    /// <inheritdoc />
    public override string LegendPoints => "Пари (точки)";

    /// <inheritdoc />
    public override string LegendSlicePoints => "Пари в зрізі";

    /// <inheritdoc />
    public override string LegendBand => "Смуга зрізу (затінена)";

    /// <inheritdoc />
    public override string LegendMarginals => "Гістограми X та Y";

    /// <inheritdoc />
    public override string LegendEllipses => "Еліпси коваріації, близько 39 % і 86 % (пунктир)";

    /// <inheritdoc />
    public override string LegendSliceGroup => "Зріз";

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

    // After "з {n}" or "для {n}", the genitive: "точки" after a count ending in 1 (not 11), "точок" otherwise.
    private static string PointsOf(long count) => count % 10 == 1 && count % 100 != 11 ? "точки" : "точок";

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
