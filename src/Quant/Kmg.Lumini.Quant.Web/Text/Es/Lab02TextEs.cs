using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB02's UI strings in Spanish (spec Q-060, R8): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab02TextEs : Lab02Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Observa cómo las medias acumuladas de extracciones aleatorias se asientan en la media verdadera, comprueba lo "
        + "rápido que se reduce el error y conoce una distribución en la que nunca se asientan.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Los juegos de azar dieron a la probabilidad sus primeros cálculos en el siglo XVII, de la mano de Pascal, "
        + "Fermat y Huygens, pero en un juego las probabilidades se conocen de antemano: un dado equilibrado muestra "
        + "cada cara con la misma frecuencia. Jakob Bernoulli, profesor de matemáticas en Basilea, se planteó la "
        + "pregunta inversa, que importa en casi todo lo que queda fuera de los juegos: cuando las probabilidades son "
        + "desconocidas, como las del tiempo atmosférico o la duración de una vida, ¿pueden aprenderse de la "
        + "frecuencia con la que algo ha ocurrido antes?",
        "Su respuesta, sobre la que según dijo había reflexionado durante veinte años, apareció en Ars conjectandi, "
        + "El arte de conjeturar, impreso en 1713, ocho años después de su muerte, en una edición que supervisó su "
        + "sobrino Nicolaus. Su cuarta parte demuestra que, a medida que crece el número de ensayos, la proporción de "
        + "éxitos se acerca tanto como se quiera a la verdadera probabilidad, con una probabilidad tan cercana a la "
        + "certeza como se quiera. Bernoulli no se detuvo en el límite: calculó cuántos ensayos bastarían para una "
        + "cercanía y una certeza dadas, y el número le resultó incómodamente grande.",
        "Poisson dio al resultado el nombre de ley de los grandes números en la década de 1830, y Chebyshev, Markov "
        + "y Kolmogorov lo demostraron más tarde bajo condiciones cada vez más débiles. La ley es la razón por la que "
        + "se puede confiar en la media de muchas extracciones, y también por la que puede fallar: exige que la "
        + "distribución tenga media, y la distribución de Cauchy no la tiene. El laboratorio dibuja las medias "
        + "acumuladas de muchas secuencias de extracciones, de modo que se ve cómo la banda se estrecha alrededor de "
        + "la media mientras las medias de Cauchy nunca se asientan.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "en latín";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada línea es una secuencia de extracciones independientes de la distribución que elijas. En cada paso k "
        + "muestra la media de las primeras k extracciones. La línea horizontal discontinua es la media E[X] que predice "
        + "la distribución, y la banda sombreada a su alrededor se estrecha como 1.96·σ/√k: para una fuente normal, "
        + "alrededor del 95 % de las medias quedan dentro de ella en cualquier k. La primera secuencia está resaltada; "
        + "sus valores están a la derecha. El gráfico más pequeño de abajo muestra a qué distancia está cada media de "
        + "E[X], en ejes log-log, junto a la recta de referencia σ/√k.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Si las extracciones son independientes y provienen de una misma distribución con media finita, su media "
        + "acumulada converge a esa media a medida que crece k: es la ley de los grandes números. No dice nada sobre un "
        + "paso concreto: el error puede crecer durante un tiempo antes de volver a reducirse. Cuando además la varianza "
        + "es finita, el error típico disminuye como σ/√k, así que con cuatro veces más extracciones se reduce a la mitad.";

    /// <inheritdoc />
    public override string CauchyMomentsUndefined => "E[X] y σ no están definidas.";

    /// <inheritdoc />
    public override string CauchyText =>
        "La distribución de Cauchy no tiene media finita, así que la ley de los grandes números no se aplica: una sola "
        + "extracción extrema puede mover la media en cualquier momento, por muchas extracciones que haya habido antes. "
        + "La media de k extracciones de Cauchy tiene la misma distribución que una sola extracción, sea cual sea k.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal or Lab02Distribution.Uniform or Lab02Distribution.Exponential
            or Lab02Distribution.Binomial or Lab02Distribution.Poisson => [],
        Lab02Distribution.Cauchy => [CauchyMomentsUndefined, CauchyText],
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "La banda es una aproximación normal: para una fuente asimétrica o discreta, su cobertura real con un k pequeño "
        + "no es exactamente del 95 %.",
        "La proporción dentro de la banda varía de una ejecución a otra; con 50 secuencias suele quedar a pocos puntos "
        + "del 95 %, no exactamente en el 95 %.",
        "Un eje x logarítmico separa los primeros pasos, donde las medias se mueven más.",
        "La banda se refiere a las medias en un k concreto, no a trayectorias completas: en una ejecución larga, la "
        + "mayoría de las trayectorias salen de ella en algún momento.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Curva de campana",
        "waiting-times" => "Tiempos de espera",
        "coin-flips" => "Lanzamientos de moneda",
        "rare-events" => "Sucesos raros",
        "heavy-tails" => "Colas pesadas",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-more-sequences" => "La mayoría de las trayectorias quedan en la banda",
        "try-long-run" => "A largo plazo",
        "try-no-noise" => "Sin dispersión, sin banda",
        "try-cauchy" => "Medias que nunca se asientan",
        "try-one-sequence" => "Una trayectoria deambula",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-more-sequences" =>
            "Cerca del 95 % de las 50 medias terminan dentro de la banda. Pulsa Nueva semilla varias veces: la proporción "
            + "cambia, pero se mantiene cerca de 0.95.",
        "try-long-run" =>
            "En el gráfico de errores, los errores caen aproximadamente a lo largo de la recta σ/√k: con diez veces más "
            + "extracciones se reducen unas tres veces.",
        "try-no-noise" =>
            "Con p = 1 cada extracción vale 20: la banda se reduce a la línea y cada media es igual a E[X].",
        "try-cauchy" =>
            "Recorre la ejecución arrastrando el progreso: de vez en cuando, una extracción extrema desvía una media, "
            + "incluso al final de la ejecución.",
        "try-one-sequence" =>
            "Recorre la ejecución arrastrando el progreso: la media no se acerca en cada paso; puede alejarse durante un "
            + "tiempo antes de volver. Pulsa Nueva semilla para ver otra trayectoria.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DistributionName(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal => "Normal",
        Lab02Distribution.Uniform => "Uniforme",
        Lab02Distribution.Exponential => "Exponencial",
        Lab02Distribution.Binomial => "Binomial",
        Lab02Distribution.Poisson => "Poisson",
        Lab02Distribution.Cauchy => "Cauchy",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab02.DistributionId => "Distribución",
        Lab02.MuId => "Media μ",
        Lab02.SigmaId => "Desv. típica σ",
        Lab02.AId => "Límite inferior a",
        Lab02.BId => "Límite superior b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "Tasa λ",
        Lab02.TrialsId => "Ensayos m",
        Lab02.ProbabilityId => "Probabilidad de éxito p",
        Lab02.CauchyLocationId => "Posición x₀",
        Lab02.CauchyScaleId => "Escala γ",
        Lab02.ObservationsId => "Observaciones n",
        Lab02.SequencesId => "Secuencias M",
        Lab02.XAxisId => "Eje x de las medias acumuladas",
        Lab02.BandId => "Mostrar banda",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab02.MuId => "μ",
        Lab02.SigmaId => "σ",
        Lab02.AId => "a",
        Lab02.BId => "b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "λ",
        Lab02.TrialsId => "m",
        Lab02.ProbabilityId => "p",
        Lab02.CauchyLocationId => "x₀",
        Lab02.CauchyScaleId => "γ",
        Lab02.ObservationsId => "n",
        Lab02.SequencesId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string XAxisLog => "Log";

    /// <inheritdoc />
    public override string XAxisLinear => "Lineal";

    /// <inheritdoc />
    public override string XAxisName(Lab02XAxis axis) => axis switch
    {
        Lab02XAxis.Log => XAxisLog,
        Lab02XAxis.Linear => XAxisLinear,
        _ => throw Unknown(nameof(axis), axis),
    };

    /// <inheritdoc />
    public override string BandUnavailable => "Sin banda: Cauchy no tiene media finita.";

    /// <inheritdoc />
    public override string WorkWarning(long observations, long sequences)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(sequences);
        return $"n × M = {NumberFormat.Prose.WorkTotal(observations * sequences)} extracciones";
    }

    /// <inheritdoc />
    public override string ErrorAllZero => "Todos los errores son 0: no hay nada que mostrar en escala logarítmica.";

    /// <inheritdoc />
    public override string TooFewObservations => "Se necesitan al menos 2 observaciones para mostrar una tendencia.";

    /// <inheritdoc />
    public override string LegendHighlight => "Secuencia 1";

    /// <inheritdoc />
    public override string LegendOthers => "Otras secuencias";

    /// <inheritdoc />
    public override string LegendBand => "Banda ≈ 95 % (aproximación normal)";

    /// <inheritdoc />
    public override string LegendReference => "Error típico σ/√k";

    /// <inheritdoc />
    public override string Observations => "Observaciones";

    /// <inheritdoc />
    public override string ObservationsTooltip => "Observaciones extraídas hasta ahora en cada secuencia, de un total de n.";

    /// <inheritdoc />
    public override string RunningMean => "Media acumulada x̄ₖ";

    /// <inheritdoc />
    public override string RunningMeanTooltip => "Media de las primeras k extracciones de la secuencia 1.";

    /// <inheritdoc />
    public override string Mean => "Media E[X]";

    /// <inheritdoc />
    public override string MeanTooltip => "La media que predice la distribución: el promedio a largo plazo.";

    /// <inheritdoc />
    public override string Error => "Error |x̄ₖ − E[X]|";

    /// <inheritdoc />
    public override string ErrorTooltip => "A qué distancia está de E[X] la media acumulada de la secuencia 1.";

    /// <inheritdoc />
    public override string StandardError => "Error estándar σ/√k";

    /// <inheritdoc />
    public override string StandardErrorTooltip => "El error típico de una media de k extracciones: σ dividida entre √k.";

    /// <inheritdoc />
    public override string InsideBand => "Dentro de la banda";

    /// <inheritdoc />
    public override string InsideBandTooltip =>
        "Proporción de secuencias cuya media acumulada está dentro de la banda en k, bordes incluidos.";

    /// <inheritdoc />
    public override string ObservationsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " observación" : " observaciones");

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab02Snapshot snapshot, long observations)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $"{ObservationsProgress(snapshot.Progress, observations)}. "
            + $"{RunningMean} {Announced(Lab02Readout.RunningMean, snapshot)}, {Mean} {Announced(Lab02Readout.Mean, snapshot)}. "
            + $"{Error} {Announced(Lab02Readout.Error, snapshot)}, {StandardError} {Announced(Lab02Readout.StandardError, snapshot)}. "
            + $"{InsideBand} {Announced(Lab02Readout.InsideBandShare, snapshot)}.";
    }

    /// <inheritdoc />
    public override string RunningMeansAxisX => "Observaciones k";

    /// <inheritdoc />
    public override string RunningMeansAxisY => "Media x̄ₖ";

    /// <inheritdoc />
    public override string ErrorAxisX => "Observaciones k";

    /// <inheritdoc />
    public override string ErrorAxisY => "Error |x̄ₖ − E[X]|";

    /// <inheritdoc />
    public override string RunningMeansChartLabel => "Medias acumuladas de las secuencias";

    /// <inheritdoc />
    public override string ErrorChartLabel => "Errores de las medias acumuladas en ejes log-log";

    /// <inheritdoc />
    public override string StageChartsLabel =>
        RunningMeansChartLabel + ", y debajo, " + char.ToLowerInvariant(ErrorChartLabel[0]) + ErrorChartLabel[1..];

    /// <inheritdoc />
    public override string ChartSummary(
        Lab02Distribution distribution, long k, long n, int sequences, bool showBand, double sigma, Lab02ErrorMessage errorMessage)
    {
        var paths = sequences == 1 ? "1 secuencia" : $"{NumberFormat.Prose.Integer(sequences)} secuencias";
        var cauchy = distribution == Lab02Distribution.Cauchy;
        var tooFew = n == 1 && !cauchy;
        var band = showBand && sigma > 0;
        var allZero = !cauchy && !tooFew && k > 0 && errorMessage == Lab02ErrorMessage.AllZero;
        var theory = cauchy
            ? "sin línea de la media ni banda, ya que Cauchy no tiene media finita"
            : tooFew
                ? band
                    ? "la media E[X] como línea discontinua, cruzada en k = 1 por la banda ≈ 95 % dibujada como barra vertical"
                    : "la media E[X] como línea discontinua"
                : band
                    ? "la media E[X] como línea discontinua dentro de la banda sombreada ≈ 95 %"
                    : "la media E[X] como línea discontinua";
        var errors = cauchy
            ? "sin errores, ya que no hay media respecto a la cual medirlos"
            : tooFew
                ? "el gráfico de errores está vacío: necesita al menos 2 observaciones para mostrar una tendencia"
                : allZero
                    ? sigma > 0
                        ? "todos los errores son 0 por ahora, algo que una escala logarítmica no puede mostrar, así que solo se dibuja el error típico σ/√k"
                        : "el gráfico de errores está vacío: todos los errores son 0, así que no hay nada que mostrar en escala logarítmica"
                    : "el error de cada secuencia en ejes log-log junto al error típico σ/√k";
        return $"Medias acumuladas de {paths} a lo largo de {ObservationsProse(k, n)} de la distribución {DistributionName(distribution)}: "
            + $"la secuencia 1 resaltada, {theory}; debajo, {errors}.";
    }

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} observaciones";

    // The progress with its unit inside the summary sentence, grouped for the body face (DEC-183).
    private static string ObservationsProse(long k, long n) =>
        NumberFormat.Prose.Progress(k, n) + (n == 1 ? " observación" : " observaciones");

    private string Announced(Lab02Readout readout, Lab02Snapshot snapshot) =>
        Lab02ReadoutRoll.TargetOf(readout, snapshot) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
