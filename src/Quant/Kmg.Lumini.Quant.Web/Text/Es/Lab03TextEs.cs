using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB03's UI strings in Spanish (spec Q-060, R11): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English. The discrete
/// Source chart's y title is "Masa de prob.", a short form of the glossary's "masa de
/// probabilidad", so it fits the lab's title column (DEC-443).
/// </summary>
public sealed class Lab03TextEs : Lab03Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Promedia unas pocas extracciones de casi cualquier distribución, una y otra vez, y observa cómo los promedios "
        + "se acumulan en una curva de campana - más deprisa para unas distribuciones de origen que para otras.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Abraham de Moivre, protestante francés que se había instalado en Londres tras abandonar Francia, se ganaba la "
        + "vida dando clases de matemáticas y resolviendo problemas para jugadores y aseguradores, y escribió un "
        + "tratado sobre la doctrina del azar que fue el libro de referencia de probabilidad en inglés. Un problema se "
        + "le resistía: la probabilidad de que unos pocos miles de lanzamientos de moneda den un número de caras dentro "
        + "de cierto margen en torno a la mitad exige sumar miles de términos binomiales enormes, algo muy lejos del "
        + "alcance del cálculo a mano. Trabajó en él, de forma intermitente, durante más de una década.",
        "En 1733 imprimió un breve artículo en latín sobre la aproximación a la suma de los términos del binomio y lo "
        + "repartió entre sus amigos. Mostraba que, con muchos ensayos, las probabilidades binomiales siguen una curva "
        + "suave en forma de campana, la que hoy llamamos normal, cuya anchura crece con la raíz cuadrada del número de "
        + "ensayos, de modo que una suma de muchos términos se convierte en un área bajo la curva. Añadió el resultado, "
        + "en inglés, a la edición de 1738 de su libro.",
        "Hacia 1810, Laplace extendió el resultado de los lanzamientos de moneda a sumas de casi cualesquiera "
        + "magnitudes independientes; Lyapunov en 1901 y Lindeberg en 1922 lo demostraron en condiciones generales, y "
        + "Pólya lo bautizó como teorema central del límite en 1920. Por eso los promedios de distribuciones muy "
        + "distintas parecen normales en cuanto hay suficientes extracciones. El laboratorio promedia extracciones de "
        + "la distribución de origen elegida, de modo que puede verse cómo una distribución asimétrica o plana se "
        + "convierte en una campana a medida que crece el número de observaciones por réplica.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "en latín";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada réplica extrae n observaciones de la distribución de origen que elijas y las promedia. El histograma grande "
        + "recoge un valor por réplica: su media, estandarizada como Z = √n·(x̄ − μ)/σ, para que todas las distribuciones "
        + "de origen y todos los n compartan una misma escala. La curva discontinua es la densidad normal estándar φ(z) "
        + "que predice el teorema central del límite. Elige Medias brutas para ver las propias medias x̄ frente a la "
        + "curva normal N(μ, σ²/n): las mismas réplicas, otra escala. El gráfico más pequeño de abajo es la propia "
        + "distribución de origen, para que compares lo que entra con lo que sale. A la derecha, la forma de las "
        + "réplicas aparece junto a la teoría.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Toma n extracciones independientes de una misma distribución con media μ y desviación típica finita σ > 0, y "
        + "promédialas. Una vez estandarizado como Z = √n·(x̄ − μ)/σ, el promedio tiene media 0 y desviación típica 1 "
        + "para toda distribución de origen y todo n. El teorema central del límite dice más: a medida que n crece, la "
        + "distribución de Z se acerca a la normal estándar N(0, 1).";

    /// <inheritdoc />
    public override string TheorySpeed =>
        "La rapidez con que Z parece normal depende de la distribución de origen y de n. Una distribución simétrica "
        + "como la Uniforme parece acampanada tras unas pocas extracciones. Una asimétrica como la Exponencial, o una "
        + "Poisson con una tasa pequeña, necesita muchas más: su asimetría solo se desvanece como 1/√n. Con n = 1 no se "
        + "promedia nada, y el histograma es la propia distribución de origen estandarizada.";

    /// <inheritdoc />
    public override string TheoryNoExactPromise =>
        "El teorema describe un límite. Para cualquier n finito, la curva normal es una aproximación, nunca un ajuste "
        + "exacto - salvo con una distribución de origen Normal, cuyas medias son normales para todo n.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheorySpeed, TheoryNoExactPromise];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Aunque Z esté muy cerca de la normal, las barras oscilan alrededor de la curva: R réplicas son una muestra "
        + "finita, y la oscilación solo se reduce como 1/√R.",
        "Una distribución de origen discreta da una retícula de medias posibles. Las barras se apoyan en esa retícula y "
        + "nunca llegan a ser una curva suave, aunque su contorno se acerca a φ(z).",
        "Las colas son lo último en ajustarse. Lejos de 0, las medias de una distribución asimétrica siguen "
        + "descompensadas mucho después de que el centro parezca normal.",
        "El histograma cubre Z aproximadamente de −4 a 4. Las réplicas fuera de ese rango se cuentan en «◂ por debajo» "
        + "y «por encima ▸» y en todas las lecturas; no se descartan.",
        "Z y Medias brutas muestran las mismas réplicas. El selector cambia la escala, no los datos.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Curva de campana",
        "flat" => "Plana",
        "waiting-times" => "Tiempos de espera",
        "coin-flips" => "Lanzamientos de moneda",
        "rare-events" => "Sucesos raros",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-drag-n" => "De asimétrica a campana",
        "try-normal-in" => "Entra normal, sale normal",
        "try-uniform-fast" => "Lo plano se vuelve campana enseguida",
        "try-rare-events" => "n = 30 no siempre basta",
        "try-raw-means" => "Las medias se estrechan",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-drag-n" =>
            "Arrastra n despacio de 1 a 50. El histograma asimétrico de la Exponencial se inclina cada vez menos y se "
            + "asienta cerca de la curva. Cada réplica conserva sus extracciones y solo suma otras nuevas.",
        "try-normal-in" =>
            "Con una distribución de origen Normal, el histograma sigue la curva ya con n = 1. Arrastra n: la asimetría "
            + "y la curtosis que predice la teoría siguen en 0, porque las medias de extracciones normales son normales "
            + "para todo n.",
        "try-uniform-fast" =>
            "Arrastra n hacia arriba desde 1. Una distribución simétrica sin cola larga parece acampanada tras solo unas "
            + "pocas extracciones por réplica, mucho antes que la Exponencial.",
        "try-rare-events" =>
            "Cada réplica son 30 lanzamientos de una moneda que sale cara 1 vez de cada 100, así que la mayoría de las "
            + "medias son 0 o 1/30. Las barras se apoyan en una retícula gruesa y se inclinan mucho hacia la derecha. La "
            + "asimetría que predice la teoría, γ₁/√n, sigue siendo de aproximadamente 1.8 con n = 30 - lejos del 0 de "
            + "la normal.",
        "try-raw-means" =>
            "Alterna entre Z y Medias brutas mientras n crece. Las medias brutas se apiñan cada vez más alrededor de μ, "
            + "con dispersión σ/√n, mientras que Z mantiene una misma anchura. Estandarizar es lo que hace comparables "
            + "las formas.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DistributionName(Lab03Distribution distribution) => distribution switch
    {
        Lab03Distribution.Normal => "Normal",
        Lab03Distribution.Uniform => "Uniforme",
        Lab03Distribution.Exponential => "Exponencial",
        Lab03Distribution.Binomial => "Binomial",
        Lab03Distribution.Poisson => "Poisson",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab03.DistributionId => "Distribución",
        Lab03.MuId => "Media μ",
        Lab03.SigmaId => "Desv. típica σ",
        Lab03.AId => "Límite inferior a",
        Lab03.BId => "Límite superior b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "Tasa λ",
        Lab03.TrialsId => "Ensayos m",
        Lab03.ProbabilityId => "Probabilidad de éxito p",
        Lab03.ObservationsId => "Observaciones por réplica n",
        Lab03.ReplicatesId => "Réplicas R",
        Lab03.ShowId => "El histograma muestra",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab03.MuId => "μ",
        Lab03.SigmaId => "σ",
        Lab03.AId => "a",
        Lab03.BId => "b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "λ",
        Lab03.TrialsId => "m",
        Lab03.ProbabilityId => "p",
        Lab03.ObservationsId => "n",
        Lab03.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ShowMean => "Medias brutas";

    /// <inheritdoc />
    public override string ShowName(Lab03Show show) => show switch
    {
        Lab03Show.Z => ShowZ,
        Lab03Show.Mean => ShowMean,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R debe ser como máximo {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: con R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"n puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R debe ser como máximo {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: con n = {NumberFormat.Prose.Integer(observations)}, "
        + $"R puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab03.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab03.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"n × R = {NumberFormat.Prose.WorkTotal(observations * replicates)} extracciones";
    }

    /// <inheritdoc />
    public override string NoSpreadReason => "No definido - todas las medias de las réplicas son iguales.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Se necesita al menos 1 réplica.",
        NeedsAtLeastObservations needs => $"Se necesitan al menos {NumberFormat.Prose.Integer(needs.Count)} réplicas.",
        NoSpread => NoSpreadReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string LegendZBars => "Medias estandarizadas Z (barras rellenas)";

    /// <inheritdoc />
    public override string LegendZCurve => "Curva normal φ(z) (discontinua)";

    /// <inheritdoc />
    public override string LegendRawBars => "Medias de las réplicas x̄ (barras rellenas)";

    /// <inheritdoc />
    public override string LegendRawCurve => "Curva normal N(μ, σ²/n) (discontinua)";

    /// <inheritdoc />
    public override string LegendSourceDensity => "Densidad de la distribución de origen (discontinua)";

    /// <inheritdoc />
    public override string LegendSourceMass => "Probabilidades de la distribución de origen (marcadores huecos)";

    /// <inheritdoc />
    public override string LegendBars(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZBars,
        Lab03Show.Mean => LegendRawBars,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string LegendCurve(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZCurve,
        Lab03Show.Mean => LegendRawCurve,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string LegendSource(bool isDiscrete) => isDiscrete ? LegendSourceMass : LegendSourceDensity;

    /// <inheritdoc />
    public override string ZChartLabel => "Histograma de las medias estandarizadas Z con la curva normal";

    /// <inheritdoc />
    public override string RawChartLabel => "Histograma de las medias de las réplicas x̄ con la curva normal";

    /// <inheritdoc />
    public override string SourceDensityChartLabel => "Densidad de la distribución de origen";

    /// <inheritdoc />
    public override string SourceMassChartLabel => "Probabilidades de la distribución de origen";

    /// <inheritdoc />
    public override string CanvasLabel => "Histograma de las medias de las réplicas y la distribución de origen";

    /// <inheritdoc />
    public override string HistogramChartLabel(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZChartLabel,
        Lab03Show.Mean => RawChartLabel,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string SourceChartLabel(bool isDiscrete) => isDiscrete ? SourceMassChartLabel : SourceDensityChartLabel;

    /// <inheritdoc />
    public override string ChartSummary(Lab03Distribution distribution, long r, long replicates, long n, Lab03Show show)
    {
        var draws = n == 1 ? "cada una de una sola extracción" : $"cada una la media de {NumberFormat.Prose.Integer(n)} extracciones";
        var bars = show == Lab03Show.Mean ? "las medias de las réplicas x̄" : "las medias estandarizadas Z";
        var curve = show == Lab03Show.Mean ? "la densidad normal N(μ, σ²/n)" : "la densidad normal estándar φ(z)";
        var source = IsDiscrete(distribution)
            ? "las probabilidades de la distribución de origen como marcadores huecos"
            : "la densidad de la distribución de origen como curva discontinua";
        return $"Histograma de {NumberFormat.Prose.Progress(r, replicates)} réplicas, {draws}, de la distribución "
            + $"{DistributionName(distribution)}: {bars} como barras rellenas, {curve} como curva discontinua; "
            + $"debajo, {source}.";
    }

    /// <inheritdoc />
    public override string StripZStandardDeviation => "DT Z | 1";

    /// <inheritdoc />
    public override string StripZSkewness => "Asim. Z | γ₁/√n";

    /// <inheritdoc />
    public override string StripRawStandardDeviation => "DT x̄ | σ/√n";

    /// <inheritdoc />
    public override string StripRawSkewness => "Asim. x̄ | γ₁/√n";

    /// <inheritdoc />
    public override string StripStandardDeviation(Lab03Show show) =>
        show == Lab03Show.Mean ? StripRawStandardDeviation : StripZStandardDeviation;

    /// <inheritdoc />
    public override string StripSkewness(Lab03Show show) => show == Lab03Show.Mean ? StripRawSkewness : StripZSkewness;

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab03Snapshot snapshot, long replicates, Lab03Show show)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var raw = show == Lab03Show.Mean;
        string Spoken(Lab03Readout readout) =>
            Lab03ReadoutRoll.TargetOf(readout, snapshot, show) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{(raw ? RawMean : ZMean)} {Spoken(Lab03Readout.Mean)}, "
            + $"{(raw ? RawMeanTheory : ZMeanTheory)} {Spoken(Lab03Readout.MeanTheory)}. "
            + $"{(raw ? RawStandardDeviation : ZStandardDeviation)} {Spoken(Lab03Readout.StandardDeviation)}, "
            + $"{(raw ? RawStandardDeviationTheory : ZStandardDeviationTheory)} {Spoken(Lab03Readout.StandardDeviationTheory)}. "
            + $"{(raw ? RawSkewness : ZSkewness)} {Spoken(Lab03Readout.Skewness)}, {SkewnessTheory} {Spoken(Lab03Readout.SkewnessTheory)}. "
            + $"{(raw ? RawExcessKurtosis : ZExcessKurtosis)} {Spoken(Lab03Readout.ExcessKurtosis)}, "
            + $"{ExcessKurtosisTheory} {Spoken(Lab03Readout.ExcessKurtosisTheory)}.";
    }

    /// <inheritdoc />
    public override string Replicates => "Réplicas";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Réplicas calculadas hasta ahora, de un total de R. Cada una es la media de n extracciones.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + (total == 1 ? " réplica" : " réplicas");

    /// <inheritdoc />
    public override string ZMean => "Media de Z";

    /// <inheritdoc />
    public override string ZMeanTooltip => "Promedio de los valores de Z obtenidos hasta ahora.";

    /// <inheritdoc />
    public override string ZMeanTheoryTooltip =>
        "Z está estandarizada, así que su media es 0 para toda distribución de origen y todo n.";

    /// <inheritdoc />
    public override string ZStandardDeviation => "Desv. típica de Z";

    /// <inheritdoc />
    public override string ZStandardDeviationTooltip =>
        "Dispersión de los valores de Z obtenidos hasta ahora, dividiendo entre r − 1.";

    /// <inheritdoc />
    public override string ZStandardDeviationTheoryTooltip => "Z está estandarizada, así que su desviación típica es 1.";

    /// <inheritdoc />
    public override string ZSkewness => "Asimetría de Z";

    /// <inheritdoc />
    public override string ZSkewnessTooltip =>
        "Grado de asimetría de los valores de Z: 0 para una forma simétrica, positivo cuando la cola derecha es "
        + "más larga.";

    /// <inheritdoc />
    public override string ZExcessKurtosis => "Exceso de curtosis de Z";

    /// <inheritdoc />
    public override string ZExcessKurtosisTooltip =>
        "Cuán pesadas son las colas de los valores de Z en comparación con una normal, que tiene 0.";

    /// <inheritdoc />
    public override string SkewnessTheoryTooltip =>
        "La asimetría de la distribución de origen dividida entre √n: la asimetría exacta de Z, que se reduce hacia "
        + "el 0 de la normal.";

    /// <inheritdoc />
    public override string ExcessKurtosisTheoryTooltip =>
        "El exceso de curtosis de la distribución de origen dividido entre n: el valor exacto para Z, que se reduce "
        + "hacia el 0 de la normal.";

    /// <inheritdoc />
    public override string RawMean => "Media de x̄";

    /// <inheritdoc />
    public override string RawMeanTooltip => "Promedio de las medias de las réplicas x̄ obtenidas hasta ahora.";

    /// <inheritdoc />
    public override string RawMeanTheory => "Media E[X]";

    /// <inheritdoc />
    public override string RawMeanTheoryTooltip => "La media que predice la distribución: el promedio a largo plazo.";

    /// <inheritdoc />
    public override string RawStandardDeviation => "Desv. típica de x̄";

    /// <inheritdoc />
    public override string RawStandardDeviationTooltip =>
        "Dispersión de las medias de las réplicas x̄ obtenidas hasta ahora, dividiendo entre r − 1.";

    /// <inheritdoc />
    public override string RawStandardDeviationTheory => "Error estándar σ/√n";

    /// <inheritdoc />
    public override string RawStandardDeviationTheoryTooltip =>
        "La σ de la distribución de origen dividida entre √n: la dispersión típica de una media de n extracciones.";

    /// <inheritdoc />
    public override string RawSkewness => "Asimetría de x̄";

    /// <inheritdoc />
    public override string RawSkewnessTooltip =>
        "Grado de asimetría de las medias de las réplicas x̄: 0 para una forma simétrica, positivo cuando la cola "
        + "derecha es más larga. Estandarizar no cambia la forma, así que coincide con la asimetría de Z.";

    /// <inheritdoc />
    public override string RawExcessKurtosis => "Exceso de curtosis de x̄";

    /// <inheritdoc />
    public override string RawExcessKurtosisTooltip =>
        "Cuán pesadas son las colas de las medias de las réplicas x̄ en comparación con una normal, que tiene 0. "
        + "Estandarizar no cambia la forma, así que coincide con el exceso de curtosis de Z.";

    /// <inheritdoc />
    public override string BelowRange => "Por debajo del rango";

    /// <inheritdoc />
    public override string BelowRangeTooltip =>
        "Réplicas a la izquierda de la primera barra. Cuentan en todas las lecturas, pero no se dibujan.";

    /// <inheritdoc />
    public override string AboveRange => "Por encima del rango";

    /// <inheritdoc />
    public override string AboveRangeTooltip =>
        "Réplicas a la derecha de la última barra. Cuentan en todas las lecturas, pero no se dibujan.";

    /// <inheritdoc />
    public override string ZAxisX => "Media estandarizada Z";

    /// <inheritdoc />
    public override string RawAxisX => "Media de la réplica x̄";

    /// <inheritdoc />
    public override string HistogramAxisY => "Densidad";

    /// <inheritdoc />
    public override string SourceAxisX => "Valor x";

    /// <inheritdoc />
    public override string SourceAxisYDensity => "Densidad";

    /// <inheritdoc />
    public override string SourceAxisYProbabilityMass => "Masa de prob.";

    /// <inheritdoc />
    public override string HistogramAxisX(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZAxisX,
        Lab03Show.Mean => RawAxisX,
        _ => throw Unknown(nameof(show), show),
    };

    /// <inheritdoc />
    public override string SourceAxisY(bool isDiscrete) => isDiscrete ? SourceAxisYProbabilityMass : SourceAxisYDensity;

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} réplicas";

    private static bool IsDiscrete(Lab03Distribution distribution) =>
        distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson;

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
