using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB06's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab06TextEs : Lab06Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Sigue paso a paso cientos de paseos de lanzamientos de moneda, compara un paseo con la multitud y observa "
        + "cuánto se aleja un paseo: su dispersión crece como la raíz cuadrada del número de pasos.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "En el verano de 1905 Karl Pearson, que estudiaba cómo los mosquitos podrían propagar la malaria a través de "
        + "un bosque, necesitaba saber cuánto se aleja una criatura que se mueve al azar. Planteó la pregunta a los "
        + "lectores de Nature en una breve carta sobre el problema del paseo aleatorio: un hombre camina una distancia "
        + "fija, gira en una dirección al azar, vuelve a caminar la misma distancia, y así sucesivamente; ¿cuál es la "
        + "probabilidad de que, tras muchos de esos pasos, se encuentre a menos de una distancia dada de su punto de "
        + "partida?",
        "Lord Rayleigh respondió en el número siguiente que había resuelto el mismo problema en 1880, para ondas "
        + "sonoras de un mismo tono y fase aleatoria: tras muchos pasos, la distancia al punto de partida se reparte "
        + "en forma de campana, cuya anchura crece con la raíz cuadrada del número de pasos. Pearson sacó la lección "
        + "de que, en campo abierto, el lugar más probable para encontrar a un borracho que aún se tiene en pie está "
        + "en algún punto cerca de donde empezó.",
        "El paseo aleatorio se convirtió en uno de los modelos centrales de la probabilidad. Bachelier había usado la "
        + "misma idea para los precios cinco años antes, Einstein la usó ese mismo año para partículas en un líquido, "
        + "y en 1921 George Pólya demostró que un caminante sobre una recta o una red plana vuelve a casa con "
        + "certeza, mientras que en tres dimensiones puede no volver. El laboratorio mueve cada paseo un paso arriba "
        + "o abajo cada vez, de modo que se ve vagar un solo paseo mientras la multitud de paseos se dispersa como la "
        + "raíz cuadrada de los pasos.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada trayectoria es un paseo aleatorio: empieza en 0 y en cada paso sube 1 con probabilidad p o baja 1 en "
        + "caso contrario. El gráfico grande dibuja hasta 200 paseos paso a paso - los primeros 200 cuando hay más - "
        + "con la trayectoria 1 resaltada, la línea discontinua de la posición esperada k(2p − 1) y la banda sombreada "
        + "de dos desviaciones típicas a su alrededor. Debajo, el gráfico de posiciones muestra dónde están los M "
        + "paseos en el paso actual frente a las probabilidades binomiales exactas, y el gráfico del tiempo por encima "
        + "de cero muestra, para cada paseo, la proporción de sus pasos que pasó por encima de 0. Junto a los gráficos, "
        + "cada lectura aparece al lado de su teoría.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Un paseo aleatorio suma pasos independientes de +1 y −1. Con probabilidad de subida p, un paso tiene media "
        + "2p − 1 y varianza 4p(1 − p), así que tras k pasos la posición Sₖ tiene media k(2p − 1) y varianza "
        + "4kp(1 − p). El número de pasos hacia arriba entre los k primeros es binomial, Bin(k, p), y Sₖ es el doble "
        + "de ese número menos k, de modo que Sₖ siempre tiene la paridad de k.";

    /// <inheritdoc />
    public override string TheorySpread =>
        "La dispersión crece como √k, no como k. Con p = 0.5 un paseo no tiene deriva, y tras 10 000 pasos la "
        + "desviación típica de su posición es 100. Con p ≠ 0.5 la deriva k(2p − 1) crece como k y acaba superando a "
        + "la dispersión: con p = 0.55 la posición esperada tras 5 000 pasos es 500, mientras que la banda solo "
        + "alcanza unos ±140 a su alrededor, así que toda la banda queda muy por encima de 0.";

    /// <inheritdoc />
    public override string TheoryCrowd =>
        "Un paseo frente a la multitud. Un solo paseo es impredecible: tras muchos pasos puede estar muy por encima o "
        + "muy por debajo de 0, y puede quedarse de un lado durante mucho tiempo. La multitud es predecible: la media "
        + "de M paseos suele estar cerca de k(2p − 1), su varianza cerca de 4kp(1 − p), y la distribución de sus "
        + "posiciones cerca de las probabilidades binomiales. Cada lectura y los dos gráficos pequeños usan los M "
        + "paseos, no solo los dibujados.";

    /// <inheritdoc />
    public override string TheoryArcsine =>
        "Con p = 0.5 un paseo está por encima de 0 tan a menudo como por debajo en promedio, pero un paseo concreto "
        + "rara vez reparte su tiempo por igual. Para k grande, la proporción del tiempo por encima de 0 sigue la ley "
        + "del arcoseno, con densidad 1/(π√(x(1 − x))): las proporciones cerca de 0 y cerca de 1 son las más probables, "
        + "y un reparto equitativo, la menos. La curva es una aproximación para k grande. Un paso que termina "
        + "exactamente en 0 no cuenta ni por encima ni por debajo.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheorySpread, TheoryCrowd, TheoryArcsine];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Las lecturas promedian sobre las M trayectorias en un mismo paso. Con M = 200 y p = 0.5, la posición media "
        + "oscila alrededor de 0 en aproximadamente √(k/M) - unos 1.6 con k = 500.",
        "Se dibujan como máximo 200 paseos, para que el gráfico se pueda leer; las lecturas y los dos gráficos "
        + "pequeños cuentan todos los paseos.",
        "Más pasos alargan cada paseo sin cambiar sus pasos anteriores, y más paseos añaden otros nuevos al final. "
        + "Cambiar p vuelve a generar cada paseo a partir de las mismas extracciones aleatorias: un paso sube "
        + "exactamente cuando su extracción es menor que p.",
        "El gráfico de posiciones cubre un rango indicado. Los paseos fuera de él se cuentan en «◂ por debajo» y "
        + "«por encima ▸», no se descartan.",
        "Las probabilidades binomiales son exactas; la curva del arcoseno es una aproximación para muchos pasos y "
        + "solo se muestra con p = 0.5.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "fair" => "Moneda equilibrada (p = 0.5)",
        "slight-drift" => "Deriva ligera (p = 0.55)",
        "drift-down" => "Deriva hacia abajo (p = 0.45)",
        "strong-drift" => "Deriva fuerte (p = 0.75)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-vs-crowd" => "Un paseo, luego una multitud",
        "try-sqrt-spread" => "La dispersión crece como √k",
        "try-drift-wins" => "La deriva vence a la dispersión",
        "try-arcsine" => "La mayoría de los paseos elige un lado",
        "try-certain" => "Sin azar con p = 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-vs-crowd" =>
            "Un solo paseo equilibrado de 500 pasos. Vaga sin ningún patrón que puedas predecir, y puede quedarse por "
            + "encima o por debajo de 0 durante cientos de pasos. Ahora arrastra Trayectorias M hasta 200: cada paseo es "
            + "igual de errático, pero la posición media se mantiene cerca de su teoría E[Sₖ] = 0, y en cualquier paso "
            + "alrededor del 95 % de los paseos queda dentro de la banda.",
        "try-sqrt-spread" =>
            "50 paseos equilibrados de 2 000 pasos. La banda se ensancha rápido al principio y luego cada vez más "
            + "despacio: cuatro veces más pasos dan solo el doble de dispersión. Observa cómo la lectura de la varianza "
            + "sigue aproximadamente 4kp(1 − p), que aquí es k.",
        "try-drift-wins" =>
            "Con p = 0.55 cada paso deriva hacia arriba 0.1 en promedio. Al principio la dispersión oculta la deriva y "
            + "un paseo está por debajo de 0 casi tan a menudo como por encima; en el paso 5 000 la posición esperada es "
            + "500, la banda alcanza unos ±140 a su alrededor y P(Sₖ > 0) es prácticamente 1.",
        "try-arcsine" =>
            "100 paseos equilibrados de 1 000 pasos. La curva del arcoseno es alta en ambos extremos y baja en el "
            + "centro, y las barras del tiempo por encima de cero la siguen aproximadamente: la mayoría de los paseos "
            + "pasa la mayor parte de su tiempo a un lado de 0. Un reparto equitativo es el resultado menos probable.",
        "try-certain" =>
            "Con p = 1 cada paso sube: cada paseo es la recta Sₖ = k, la lectura de la varianza es 0 y la banda se "
            + "reduce a la recta. Ahora baja p a 0.9: los paseos se abren en abanico y la banda se abre alrededor de la "
            + "recta k(2p − 1).",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "Probabilidad de subida p",
        Lab06.StepsId => "Pasos K",
        Lab06.PathsId => "Trayectorias M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "p",
        Lab06.StepsId => "K",
        Lab06.PathsId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string StepsLimitMessage(long paths, long max) =>
        $"K × M debe ser como máximo {NumberFormat.Prose.Integer(Lab06.WorkLimit)} pasos: con M = {NumberFormat.Prose.Integer(paths)}, "
        + $"K puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string PathsLimitMessage(long steps, long max) =>
        $"K × M debe ser como máximo {NumberFormat.Prose.Integer(Lab06.WorkLimit)} pasos: con K = {NumberFormat.Prose.Integer(steps)}, "
        + $"M puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab06.StepsId => StepsLimitMessage(otherSize, max),
        Lab06.PathsId => PathsLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long steps, long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"K × M = {NumberFormat.Prose.WorkTotal(steps * paths)} pasos";
    }

    /// <inheritdoc />
    public override string NeedsOneStep => "Requiere al menos 1 paso.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Requiere al menos 2 trayectorias.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneStep,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Steps => "Pasos";

    /// <inheritdoc />
    public override string StepsTooltip => "Pasos dados hasta ahora por cada paseo, de K.";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " paso" : " pasos");

    /// <inheritdoc />
    public override string MeanPosition => "Posición media";

    /// <inheritdoc />
    public override string MeanPositionTooltip => "El promedio de Sₖ sobre las M trayectorias en el paso actual.";

    /// <inheritdoc />
    public override string ExpectedPositionTooltip => "La posición esperada k(2p − 1).";

    /// <inheritdoc />
    public override string VarianceOfPositions => "Varianza de las posiciones";

    /// <inheritdoc />
    public override string VarianceOfPositionsTooltip =>
        "La varianza muestral de Sₖ sobre las M trayectorias, dividiendo entre M − 1.";

    /// <inheritdoc />
    public override string PositionVarianceTooltip => "La varianza de la posición de un paseo, 4kp(1 − p).";

    /// <inheritdoc />
    public override string ShareAboveZero => "Proporción por encima de 0";

    /// <inheritdoc />
    public override string ShareAboveZeroTooltip =>
        "Proporción de las M trayectorias cuya posición está por encima de 0 en el paso actual.";

    /// <inheritdoc />
    public override string PathsAboveZero(long count, long paths) =>
        PathsProgress(count, paths) + " por encima de 0";

    /// <inheritdoc />
    public override string PositiveProbabilityTooltip =>
        "La probabilidad de que un paseo esté por encima de 0 tras k pasos, según la distribución binomial.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab06Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.PositiveShare.IsDefined
            ? $", {PathsProgress(snapshot.PositiveCount, snapshot.Paths)}"
            : string.Empty;

        return $"{StepsProgress(k, theory.Steps)}. "
            + $"{MeanPosition} {NumberFormat.EstimateSpoken(snapshot.Mean, Powers)}, "
            + $"{ExpectedPosition} {NumberFormat.RealSpoken(theory.MeanAt(k), Powers)}. "
            + $"{VarianceOfPositions} {NumberFormat.EstimateSpoken(snapshot.Variance, Powers)}, "
            + $"{PositionVariance} {NumberFormat.RealSpoken(theory.VarianceAt(k), Powers)}. "
            + $"{ShareAboveZero} {NumberFormat.EstimateSpoken(snapshot.PositiveShare, Powers)}{counts}, "
            + $"{PositiveProbability} {NumberFormat.RealSpoken(theory.PositiveShareAt(k), Powers)}.";
    }

    /// <inheritdoc />
    public override string StripMean => "Media | teoría";

    /// <inheritdoc />
    public override string StripAboveZero => "Por encima de 0 | teoría";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Paseos aleatorios a lo largo de los pasos, con la posición esperada y una banda de dos desviaciones típicas";

    /// <inheritdoc />
    public override string PositionsChartLabel =>
        "Distribución de las posiciones de los paseos en el paso actual frente a las probabilidades binomiales";

    /// <inheritdoc />
    public override string TimeChartLabel => "Proporción de pasos que cada paseo pasó por encima de 0";

    /// <inheritdoc />
    public override string CanvasLabel => "Paseos aleatorios, sus posiciones y su tiempo por encima de 0";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab06Parameters parameters, Lab06Theory theory, double mean, long aboveZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(k, parameters.Steps);
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var p = NumberFormat.Prose.Real(parameters.UpProbability);
        var one = parameters.Paths == 1;
        var walks = one ? "paseo aleatorio" : "paseos aleatorios";

        if (k < 1)
        {
            return $"Todavía no hay pasos: {m} {walks} de {progress} pasos con probabilidad de subida p = {p}, {(one ? "en" : "todos en")} 0. "
                + "La posición esperada k(2p − 1) y su banda se dibujan sobre los pasos que faltan.";
        }

        var drawn = parameters.Paths > DrawnPaths ? $"los primeros {NumberFormat.Prose.Integer(DrawnPaths)} dibujados, " : string.Empty;
        var arcsine = theory.IsFair ? " frente a la ley del arcoseno" : string.Empty;
        return $"{m} {walks} de {progress} pasos con probabilidad de subida p = {p}; {drawn}con la posición esperada "
            + $"k(2p − 1) y una banda de dos desviaciones típicas. En el paso {NumberFormat.Prose.Integer(k)} "
            + "su posición media es "
            + $"{NumberFormat.Prose.Real(mean)} frente a {NumberFormat.Prose.Real(theory.MeanAt((int)k))}, y "
            + $"{NumberFormat.Prose.Integer(aboveZero)} de {m} {(one ? "está" : "están")} por encima de 0. Debajo, la distribución de "
            + $"{(one ? "su posición" : "sus posiciones")} frente a las probabilidades binomiales, y la proporción de pasos que "
            + $"{(one ? "pasó" : "cada paseo pasó")} por encima de 0{arcsine}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab06Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        return $"Demasiados pasos para calcularlos por adelantado: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{(one ? "paseo" : "paseos")} de {NumberFormat.Prose.Integer(parameters.Steps)} pasos con probabilidad de subida p = "
            + $"{NumberFormat.Prose.Real(parameters.UpProbability)} {(one ? "se calcula" : "se calculan")} en tu navegador. Mientras tanto se "
            + $"muestran la posición esperada y su banda, y las probabilidades binomiales en el paso {NumberFormat.Prose.Integer(k)}.";
    }

    /// <inheritdoc />
    public override string LegendPathsGroup => "Trayectorias";

    /// <inheritdoc />
    public override string LegendHighlight => "Trayectoria 1 (resaltada)";

    /// <inheritdoc />
    public override string LegendOtherPaths => "Otras trayectorias";

    /// <inheritdoc />
    public override string LegendMeanLine => "Posición esperada k(2p − 1) (discontinua)";

    /// <inheritdoc />
    public override string LegendBand => "Banda ± 2 desviaciones típicas (sombreada)";

    /// <inheritdoc />
    public override string LegendPositionsGroup => "Posiciones";

    /// <inheritdoc />
    public override string LegendPositionBars => "Paseos en cada posición (barras rellenas)";

    /// <inheritdoc />
    public override string LegendPositionMasses => "Probabilidad binomial (marcadores huecos)";

    /// <inheritdoc />
    public override string LegendTimeGroup => "Tiempo por encima de 0";

    /// <inheritdoc />
    public override string LegendTimeBars => "Paseos según su proporción de pasos por encima de 0 (barras rellenas)";

    /// <inheritdoc />
    public override string LegendArcsine => "Ley del arcoseno, solo con p = 0.5 (discontinua)";

    /// <inheritdoc />
    public override string StageAxisX => "Paso k";

    /// <inheritdoc />
    public override string StageAxisY => "Posición S";

    /// <inheritdoc />
    public override string PositionsAxisX => "Posición Sₖ";

    /// <inheritdoc />
    public override string PositionsAxisY => "Probabilidad";

    /// <inheritdoc />
    public override string TimeAxisX => "Proporción de pasos por encima de 0";

    /// <inheritdoc />
    public override string TimeAxisY => "Densidad";

    /// <inheritdoc />
    public override string PositionsHeading => "Posiciones en el paso k";

    /// <inheritdoc />
    public override string TimeHeading => "Tiempo por encima de 0";

    /// <inheritdoc />
    public override string ShowingPathsTemplate => "Se muestran 200 de {0} trayectorias";

    /// <inheritdoc />
    public override string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "por encima {0} ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string StepOfTemplate => "Paso {0} de {1}";

    /// <inheritdoc />
    public override string StepOf(long k, long steps) => Fill(StepOfTemplate, k, steps);

    /// <inheritdoc />
    public override string ArcsineLabel => "arcoseno (k grande)";

    /// <inheritdoc />
    public override string ArcsineOnlyAtHalf => "La curva del arcoseno solo se aplica con p = 0.5.";

    /// <inheritdoc />
    public override string NoStepsYet => "Todavía no hay pasos.";

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeros {0} de {1} pasos";

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    // "96 / 200 trayectorias", "0 / 1 trayectoria": the count of paths with its noun, singular at M = 1.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + (paths == 1 ? " trayectoria" : " trayectorias");

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
