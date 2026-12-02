using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB07's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab07TextEs : Lab07Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Estima π con puntos aleatorios, observa cómo se asienta la estimación y comprueba cómo un estimador mejor "
        + "y más puntos reducen su error.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "El muestreo se usaba para estimar números mucho antes de los ordenadores: en 1777 Buffon describió cómo "
        + "dejar caer una aguja sobre un suelo de tablas paralelas, y más tarde otros usaron su aguja para estimar π. "
        + "Pero la idea siguió siendo una curiosidad hasta la década de 1940, cuando los físicos de Los Álamos "
        + "necesitaban saber cómo viajan los neutrones a través de la materia, un problema con demasiados pasos "
        + "aleatorios para cualquier fórmula. Cada neutrón se dispersa, es absorbido o divide un núcleo, y las "
        + "probabilidades de cada paso dependen de su velocidad y de lo que encuentra.",
        "Stanislaw Ulam, mientras se recuperaba de una enfermedad en 1946 y jugaba al solitario, se preguntó si la "
        + "probabilidad de ganar sería más fácil de hallar jugando muchas partidas que contando. Con John von Neumann "
        + "convirtió la idea en una forma de seguir miles de neutrones simulados en el nuevo ordenador electrónico "
        + "ENIAC, y Nicholas Metropolis propuso el nombre de Monte Carlo, por el casino. Su artículo de 1949 expuso "
        + "el método en general: estimar una cantidad como el promedio de muchos ensayos aleatorios, con un error "
        + "que a su vez puede estimarse a partir de los propios ensayos.",
        "Los métodos de Monte Carlo se extendieron a la física, la ingeniería, las finanzas y la estadística a "
        + "medida que los ordenadores ganaban velocidad, y el algoritmo de Metropolis de 1953 los amplió a "
        + "distribuciones conocidas solo salvo una constante. Su fuerza es que el error se reduce al mismo ritmo sea "
        + "cual sea el número de dimensiones; su debilidad, que reducirlo a la mitad exige cuatro veces más puntos. "
        + "El laboratorio estima π a partir de puntos aleatorios en un cuadrado, por acierto o fallo y por valor "
        + "medio, para que se vea cómo el error se reduce a medida que aumentan los puntos.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada punto es un par de números aleatorios uniformes (U₁, U₂) en el cuadrado unidad. El gráfico grande muestra "
        + "los puntos de la ejecución principal: con acierto o fallo, los que caen dentro del cuarto de círculo en un "
        + "color y los de fuera en otro, y a partir de los primeros 20 000, una densidad sombreada; con valor medio, cada "
        + "punto se desplaza sobre la curva √(1 − x²) en su propia x. El gráfico de convergencia sigue la estimación π̂ "
        + "de la ejecución principal a medida que se acumulan los puntos, en escala logarítmica, dentro de la banda "
        + "π ± 1.96·√(v/k), donde v es la varianza por punto y k el número de puntos hasta el momento. El gráfico de "
        + "dispersión muestra las estimaciones de R réplicas independientes - entre ellas la ejecución principal - con "
        + "el mismo número de puntos, frente a la curva normal a la que se aproximan. Junto a los gráficos, cada lectura "
        + "aparece al lado de su valor teórico.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "El cuarto de círculo cubre π/4 del cuadrado unidad. Así, la proporción de puntos uniformes que caen dentro de "
        + "él estima π/4, y cuatro veces esa proporción estima π. Un segundo estimador usa solo U₁: el promedio de "
        + "4·√(1 − U₁²) también es π, porque el área bajo √(1 − x²) entre 0 y 1 es π/4. Ambos son promedios de valores "
        + "independientes, así que ambos se asientan en π, y su error se reduce como 1/√k.";

    /// <inheritdoc />
    public override string TheoryVarianceReduction =>
        "Los dos estimadores usan los mismos puntos, así que pasar de uno a otro solo cambia lo que se promedia. "
        + "Acierto o fallo promedia valores que son 0 o 4; valor medio promedia la altura de la curva, que varía mucho "
        + "menos. La varianza por punto de valor medio es de unos 0.797 frente a 2.697, así que su error es unas 1.84 veces menor con "
        + "el mismo k: tan bueno como acierto o fallo con unas 3.4 veces más puntos.";

    /// <inheritdoc />
    public override string TheoryOneRun =>
        "Una sola ejecución no puede mostrar su propia precisión. El error estándar √(v/k) indica a qué distancia de π "
        + "suele caer π̂ a lo largo de muchas ejecuciones; una ejecución concreta puede tener suerte o no tenerla. El "
        + "gráfico de dispersión repite el experimento R veces con puntos independientes y muestra dónde caen las "
        + "estimaciones: la precisión la demuestran estas réplicas, no está garantizada para ninguna ejecución concreta.";

    /// <inheritdoc />
    public override string TheoryRate =>
        "Cuadruplicar los puntos reduce el error a la mitad: el error estándar cae como 1/√k. Cien veces más puntos "
        + "dan aproximadamente una cifra correcta más. Ese ritmo lento es el precio de un estimador que funciona igual "
        + "en cualquier dimensión.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryVarianceReduction, TheoryOneRun, TheoryRate];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "La banda π ± 1.96·√(v/k) es donde se sitúan alrededor del 95 % de las ejecuciones con k puntos, no una "
        + "garantía para esta ejecución. Al principio, una estimación por acierto o fallo solo puede tomar valores en "
        + "saltos de 4/k, así que avanza a saltos.",
        "El cuadrado dibuja uno a uno los primeros 20 000 puntos; con acierto o fallo, el resto como una densidad "
        + "sombreada, y con valor medio, el resto no se dibuja. Todos los recuentos y estimaciones usan todos los puntos.",
        "Cambiar N conserva los puntos ya extraídos y añade o quita puntos al final; cambiar R añade o quita réplicas "
        + "enteras. La ejecución principal es la réplica 1 y está entre las R réplicas de la dispersión.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "hit-or-miss" => "Acierto o fallo",
        "mean-value" => "Valor medio",
        "few-points" => "1 000 puntos",
        "many-points" => "100 000 puntos, 1 réplica",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-switch-estimator" => "Mismos puntos, menor error",
        "try-four-times-n" => "Cuatro veces más puntos",
        "try-one-run-vs-many" => "Una ejecución puede tener suerte",
        "try-first-points" => "Los primeros cien puntos",
        "try-long-run" => "Una ejecución larga",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-switch-estimator" =>
            "50 réplicas de 2 000 puntos con acierto o fallo. Cambia el estimador a valor medio: cada punto se desplaza "
            + "sobre la curva, la banda se estrecha y la dispersión de las 50 estimaciones se vuelve unas 1.84 veces más "
            + "estrecha, con los mismos números aleatorios.",
        "try-four-times-n" =>
            "50 réplicas de 500 puntos. Fíjate en la lectura Dispersión, pon Puntos N en 2 000 y pulsa Reproducir: con "
            + "cuatro veces más puntos la dispersión es más o menos la mitad. Observa cómo se juntan las marcas del eje "
            + "del gráfico de dispersión y cómo se estrecha la banda del gráfico de convergencia.",
        "try-one-run-vs-many" =>
            "100 réplicas de 1 000 puntos. El π̂ de la ejecución principal (el triángulo) es una de las 100 estimaciones "
            + "de la dispersión; unas caen cerca de π y otras lejos. El error estándar describe el conjunto, no una "
            + "ejecución concreta.",
        "try-first-points" =>
            "100 puntos en cada una de 200 réplicas. Vuelve al inicio con la barra de progreso y avanza paso a paso: con "
            + "acierto o fallo, π̂ se mueve en saltos de 4/k y puede empezar lejos de π; la trayectoria entra en la banda "
            + "a medida que crece k.",
        "try-long-run" =>
            "Una ejecución de 100 000 puntos. La trayectoria se asienta hacia π dentro de una banda cada vez más "
            + "estrecha, el error se reduce como 1/√k y el cuadrado se llena hasta formar una densidad. Con una sola "
            + "réplica, el gráfico de dispersión no tiene nada con qué comparar.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string EstimatorHitOrMiss => "Acierto o fallo";

    /// <inheritdoc />
    public override string EstimatorMeanValue => "Valor medio";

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
        Lab07.PointsId => "Puntos N",
        Lab07.EstimatorId => "Estimador",
        Lab07.ReplicatesId => "Réplicas R",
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
        "Ejecuciones independientes del mismo experimento; la ejecución principal es la réplica 1.";

    /// <inheritdoc />
    public override string PointsLimitMessage(long replicates, long max) =>
        $"N × R no puede superar {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: con R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"N puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long points, long max) =>
        $"N × R no puede superar {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: con N = {NumberFormat.Prose.Integer(points)}, "
        + $"R puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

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
        return $"N × R = {NumberFormat.Prose.WorkTotal(points * replicates)} puntos";
    }

    /// <inheritdoc />
    public override string NeedsOnePoint => "Necesita al menos 1 punto.";

    /// <inheritdoc />
    public override string NeedsTwoReplicates => "Necesita al menos 2 réplicas.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoReplicates,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Puntos";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Puntos de la ejecución principal hasta el momento, de un total de N. Todos los recuentos y estimaciones los "
        + "usan todos.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " punto" : " puntos");

    /// <inheritdoc />
    public override string Hits => "Aciertos";

    /// <inheritdoc />
    public override string HitsTooltip => "Puntos de la ejecución principal dentro del cuarto de círculo.";

    /// <inheritdoc />
    public override string HitsLine(long hits, long points) => NumberFormat.Progress(hits, points) + " dentro";

    /// <inheritdoc />
    public override string Estimate => "Estimación π̂";

    /// <inheritdoc />
    public override string EstimateTooltip => "La estimación de π de la ejecución principal con sus puntos hasta el momento.";

    /// <inheritdoc />
    public override string PiTooltip => "π, el número que se estima.";

    /// <inheritdoc />
    public override string Error => "Error |π̂ − π|";

    /// <inheritdoc />
    public override string ErrorTooltip => "A qué distancia de π está la estimación de esta ejecución.";

    /// <inheritdoc />
    public override string StandardError => "Error estándar √(v/k)";

    /// <inheritdoc />
    public override string StandardErrorTooltip =>
        "A qué distancia de π suelen caer las estimaciones con k puntos, a lo largo de muchas ejecuciones.";

    /// <inheritdoc />
    public override string Spread => "Dispersión de R réplicas";

    /// <inheritdoc />
    public override string SpreadTooltip => "La desviación típica de las estimaciones de las R réplicas con k puntos.";

    /// <inheritdoc />
    public override string SpreadTheoryTooltip => "El error estándar al que debería acercarse la dispersión.";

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
            ? $"Dispersión de {Replicates(1)}: necesita al menos 2 réplicas. {SpreadTheory} {standardError}."
            : $"Dispersión de {Replicates(parameters.Replicates, prose: false)} "
                + $"{NumberFormat.EstimateSpoken(snapshot.ReplicateStandardDeviation, Powers)}, {SpreadTheory} {standardError}.";

        return $"{PointsProgress(snapshot.Progress, parameters.Points)}. "
            + hits
            + $"{Estimate} {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, {Pi} {NumberFormat.RealSpoken(theory.Pi, Powers)}. "
            + $"Error {NumberFormat.EstimateSpoken(snapshot.AbsoluteError, Powers)}, error estándar {standardError}. "
            + spread;
    }

    /// <inheritdoc />
    public override string StripSpread => "Dispersión | √(v/k)";

    /// <inheritdoc />
    public override string StageChartLabel => "Puntos de la ejecución principal en el cuadrado unidad, con el cuarto de círculo";

    /// <inheritdoc />
    public override string ConvergenceChartLabel =>
        "Estimación de π tras cada número de puntos, en escala logarítmica, con la banda π ± 1.96·√(v/k)";

    /// <inheritdoc />
    public override string SpreadChartLabel => "Estimaciones de π de R réplicas con el número actual de puntos";

    /// <inheritdoc />
    public override string CanvasLabel => "Puntos, convergencia de la estimación y dispersión de las ejecuciones";

    /// <inheritdoc />
    public override string ChartSummary(Lab07Snapshot snapshot, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var k = snapshot.Prefix;
        var progress = NumberFormat.Prose.Progress(k, parameters.Points);
        var estimator = EstimatorSummaryName(parameters.Estimator);
        var replicates = Replicates(parameters.Replicates);

        if (k < 1)
        {
            return $"Aún no hay puntos: {progress} puntos, estimando π por {estimator} con {replicates}.";
        }

        var spread = parameters.Replicates == 1
            ? $"la curva normal de la dispersión con {AtPoints(k)}; una réplica: la dispersión necesita al menos 2."
            : $"las estimaciones de {replicates} con {AtPoints(k)} cada una, con desviación típica "
                + $"{NumberFormat.Estimate(snapshot.ReplicateStandardDeviation)}.";

        return $"{progress} puntos de la ejecución principal, estimando π por {estimator}: "
            + $"π̂ = {NumberFormat.Estimate(snapshot.Estimate)}, a {NumberFormat.Estimate(snapshot.AbsoluteError)} de π, "
            + $"con error estándar {NumberFormat.Estimate(snapshot.StandardError)}. La convergencia de π̂ en escala "
            + $"logarítmica dentro de la banda π ± 1.96·√(v/k), y {spread}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Demasiados puntos para calcularlos de antemano: {NumberFormat.Prose.Progress(k, parameters.Points)} puntos "
            + $"por réplica, en {Replicates(parameters.Replicates)}, se calculan en tu navegador. Abajo: el cuarto de "
            + "círculo, la recta π con su banda y la curva normal de la dispersión.";
    }

    /// <inheritdoc />
    public override string LegendSquareGroup => "Cuadrado";

    /// <inheritdoc />
    public override string LegendInside => "Punto dentro del cuarto de círculo (relleno)";

    /// <inheritdoc />
    public override string LegendOutside => "Punto fuera del cuarto de círculo (relleno)";

    /// <inheritdoc />
    public override string LegendDensity => "Densidad de puntos tras los primeros 20 000 (sombreada)";

    /// <inheritdoc />
    public override string LegendQuarterCircle => "Cuarto de círculo x² + y² = 1 (discontinuo)";

    /// <inheritdoc />
    public override string LegendOnCurve => "Punto desplazado sobre la curva √(1 − x²) (valor medio)";

    /// <inheritdoc />
    public override string LegendConvergenceGroup => "Convergencia";

    /// <inheritdoc />
    public override string LegendTrace => "Estimación π̂ de la ejecución principal (línea)";

    /// <inheritdoc />
    public override string LegendPiLine => "π (discontinua)";

    /// <inheritdoc />
    public override string LegendBand => "Banda π ± 1.96·√(v/k) (sombreada)";

    /// <inheritdoc />
    public override string LegendSpreadGroup => "Dispersión";

    /// <inheritdoc />
    public override string LegendSpreadBars => "Estimaciones de R réplicas (barras)";

    /// <inheritdoc />
    public override string LegendNormalCurve => "Curva normal N(π, v/k) (discontinua)";

    /// <inheritdoc />
    public override string LegendMainMarker => "Estimación de la ejecución principal (triángulo)";

    /// <inheritdoc />
    public override string SquareAxisYMeanValue => "Altura √(1 − U₁²)";

    /// <inheritdoc />
    public override string SquareAxisY(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => SquareAxisYHitOrMiss,
        Lab07Estimator.MeanValue => SquareAxisYMeanValue,
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <inheritdoc />
    public override string ConvergenceAxisX => "Puntos k (log)";

    /// <inheritdoc />
    public override string SpreadAxisY => "Densidad";

    /// <inheritdoc />
    public override string ConvergenceHeading => "Convergencia";

    /// <inheritdoc />
    public override string SpreadHeading => "Dispersión de las réplicas";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} por encima ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string SquareCaptionHitOrMissTemplate =>
        "Los primeros 20 000 de {0} puntos, uno a uno; el resto, como densidad.";

    /// <inheritdoc />
    public override string SquareCaptionMeanValueTemplate => "Se muestran los primeros 20 000 de {0} puntos.";

    /// <inheritdoc />
    public override string SquareCaption(long k, Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => Fill(SquareCaptionHitOrMissTemplate, k),
        Lab07Estimator.MeanValue => Fill(SquareCaptionMeanValueTemplate, k),
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <inheritdoc />
    public override string SpreadCaptionTemplate => "{0} réplicas de {1} puntos cada una";

    /// <inheritdoc />
    public override string SpreadCaptionOnePointTemplate => "{0} réplicas de {1} punto cada una";

    /// <inheritdoc />
    public override string SpreadCaption(long replicates, long k) =>
        Fill(k == 1 ? SpreadCaptionOnePointTemplate : SpreadCaptionTemplate, replicates, k);

    /// <inheritdoc />
    public override string NoPointsYet => "Aún no hay puntos.";

    /// <inheritdoc />
    public override string OneReplicate => "Una réplica: la dispersión necesita al menos 2.";

    // "5 réplicas", "1 réplica"; grouped by U+00A0 in a sentence (prose, DEC-183), by U+202F in the
    // live region's announcement.
    private static string Replicates(long replicates, bool prose = true) =>
        (prose ? NumberFormat.Prose.Integer(replicates) : NumberFormat.Integer(replicates))
        + (replicates == 1 ? " réplica" : " réplicas");

    // "20 000 puntos", "1 punto", after "con".
    private static string AtPoints(long k) => NumberFormat.Prose.Integer(k) + (k == 1 ? " punto" : " puntos");

    // The estimator as the summary names it.
    private static string EstimatorSummaryName(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => "acierto o fallo",
        Lab07Estimator.MeanValue => "valor medio",
        _ => throw Unknown(nameof(estimator), estimator),
    };

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
