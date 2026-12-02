using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB01's UI strings in Spanish (spec Q-060, R8): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab01TextEs : Lab01Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Extrae una muestra de una distribución y observa cómo se acerca a la forma de la distribución.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "A finales del siglo XIX la curva normal se tomaba como la forma de casi cualquier conjunto de "
        + "mediciones, desde la estatura de los soldados hasta los errores de los astrónomos. Los biólogos que "
        + "reunían datos sobre la evolución, como Walter Weldon con sus mediciones de cangrejos de la bahía de "
        + "Nápoles, encontraban una y otra vez recuentos asimétricos o con dos jorobas, que la curva normal no "
        + "podía describir. Karl Pearson, matemático del University College de Londres, abordó el problema en una "
        + "serie de memorias sobre la teoría matemática de la evolución.",
        "La segunda memoria, de 1895, propuso una familia de curvas lo bastante amplia para ajustar datos "
        + "asimétricos además de simétricos. Cada curva se elige igualando unos pocos números que resumen la "
        + "muestra - su media, su dispersión y su asimetría - y Pearson clasificó las curvas en tipos según las "
        + "formas que adoptan. Las ajustó a tablas de frecuencias observadas, dibujadas como barras sobre "
        + "intervalos, y comparó cada curva con sus barras. En una nota a pie de página explicó que había "
        + "introducido la palabra histograma en sus clases precisamente para este tipo de gráfico.",
        "Las curvas de Pearson se difundieron rápidamente por la biología y más tarde por la economía, y el método "
        + "de los momentos que usó para elegirlas siguió en uso durante décadas, aunque Ronald Fisher demostró más "
        + "tarde que la máxima verosimilitud suele elegir mejor los parámetros. La pregunta de fondo - cuánto se "
        + "ajustan las barras de una muestra a una curva - llevó a Pearson en 1900 a la prueba de bondad de ajuste "
        + "chi-cuadrado. En el laboratorio, una muestra mayor de la distribución elegida muestra cómo las barras del "
        + "histograma se asientan sobre la curva dibujada encima.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "El laboratorio extrae observaciones una a una de la distribución que elijas, y cada una cae en su barra del "
        + "histograma. La teoría se dibuja encima: una curva de densidad discontinua para una distribución continua, o "
        + "marcadores huecos con la probabilidad de cada valor para una discreta. Con Densidad en el eje Y, las áreas de "
        + "las barras se pueden comparar con el área bajo la curva; con Frecuencia relativa, cada barra es la proporción "
        + "de observaciones que contiene. Los valores fuera del rango dibujado se cuentan en «por debajo» y «por "
        + "encima», no se descartan. La franja bajo el gráfico muestra las últimas 60 observaciones sobre una recta "
        + "numérica, con la más reciente resaltada. A la derecha, cada estadístico de la muestra aparece junto al valor "
        + "que predice la teoría.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Cada observación se extrae de forma independiente de la misma distribución. Los estadísticos de la muestra de "
        + "la derecha estiman la media y la varianza de la distribución, y se acercan a ellas a medida que crece la "
        + "muestra.";

    /// <inheritdoc />
    public override string Theory(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal =>
            "La curva de campana: los valores se agrupan simétricamente alrededor de la media μ, con dispersión σ. "
            + "Aparece siempre que se suman muchos efectos pequeños e independientes.",
        Lab01Distribution.Uniform =>
            "Todos los valores entre a y b son igual de probables; fuera de ese intervalo no puede ocurrir nada.",
        Lab01Distribution.Exponential =>
            "El tiempo de espera hasta el siguiente suceso cuando los sucesos ocurren a una tasa media constante λ. "
            + "Las esperas cortas son las más frecuentes, pero también hay largas, lo que hace que la forma sea "
            + "asimétrica hacia la derecha.",
        Lab01Distribution.Binomial =>
            "El número de éxitos en m ensayos independientes, cada uno con probabilidad de éxito p - por ejemplo, "
            + "las caras en m lanzamientos de una moneda.",
        Lab01Distribution.Poisson =>
            "El número de sucesos raros e independientes en un intervalo fijo cuando ocurren a una tasa media λ - "
            + "por ejemplo, las llamadas por minuto.",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-small-sample" => "Las muestras pequeñas son ruidosas",
        "try-large-sample" => "Más datos, mejor ajuste",
        "try-bins" => "Los intervalos cambian la imagen",
        "try-shift-scale" => "Las mismas extracciones, otros parámetros",
        "try-binomial-shape" => "Un recuento que parece normal",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-small-sample" =>
            "Pulsa Nueva semilla varias veces: la forma salta de una muestra a otra, aunque la distribución nunca cambia.",
        "try-large-sample" =>
            "Reproduce a 64x y observa cómo las barras se asientan sobre la curva mientras se reduce la diferencia entre x̄ y E[X].",
        "try-bins" =>
            "Arrastra Intervalos de 10 a 100: los mismos datos parecen suaves y luego irregulares - solo cambió el dibujo, no la muestra.",
        "try-shift-scale" =>
            "Arrastra μ y todo el histograma se desplaza sin cambiar de forma; arrastra σ y se estira alrededor de μ "
            + "- cada observación es la misma extracción, reescalada.",
        "try-binomial-shape" =>
            "Ahora arrastra p hacia 0.02 y observa cómo la campana simétrica se vuelve asimétrica y se acumula cerca de 0.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Una muestra finita nunca coincide exactamente con la curva. Las diferencias son grandes en muestras pequeñas y "
        + "se reducen aproximadamente como 1/√n, así que nunca desaparecen del todo.",
        "La imagen depende de los intervalos: muy pocos ocultan la forma, demasiados hacen que el ruido parezca "
        + "estructura. Los datos son los mismos en ambos casos.",
        "Las barras no siempre cubren toda la distribución. Donde la distribución tiene un límite estricto, las barras se "
        + "detienen en ese límite: 0 para la Exponencial, a y b para la Uniforme. En los demás casos se detienen en los "
        + "puntos del 0.1% y del 99.9%. Así, las barras contienen el 99.8% central de una Normal, toda una Uniforme y el "
        + "99.9% de una Exponencial. Para una distribución discreta hay una barra por valor desde su punto del 0.05% "
        + "hasta su punto del 99.95%, lo que contiene al menos el 99.9% de la probabilidad. Las observaciones fuera de "
        + "las barras no se descartan: se cuentan en «◂ Por debajo del rango» y «Por encima del rango ▸» y siguen "
        + "contando en los totales.",
        "Los números provienen de un generador pseudoaleatorio: se comportan como extracciones aleatorias, pero la "
        + "misma semilla da siempre la misma muestra, y eso es lo que hace reproducible un enlace.",
        "Los datos reales rara vez siguen exactamente alguna de estas cinco distribuciones; son modelos, no "
        + "descripciones del mundo.",
    ];

    /// <inheritdoc />
    public override string DistributionName(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal => "Normal",
        Lab01Distribution.Uniform => "Uniforme",
        Lab01Distribution.Exponential => "Exponencial",
        Lab01Distribution.Binomial => "Binomial",
        Lab01Distribution.Poisson => "Poisson",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab01.DistributionId => "Distribución",
        Lab01.MuId => "Media μ",
        Lab01.SigmaId => "Desv. típica σ",
        Lab01.AId => "Límite inferior a",
        Lab01.BId => "Límite superior b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "Tasa λ",
        Lab01.TrialsId => "Ensayos m",
        Lab01.ProbabilityId => "Probabilidad de éxito p",
        Lab01.SampleSizeId => "Tamaño de la muestra n",
        Lab01.BinsId => "Intervalos",
        Lab01.YAxisId => "Eje Y",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab01.MuId => "μ",
        Lab01.SigmaId => "σ",
        Lab01.AId => "a",
        Lab01.BId => "b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "λ",
        Lab01.TrialsId => "m",
        Lab01.ProbabilityId => "p",
        Lab01.SampleSizeId => "n",
        Lab01.BinsId => "El número de intervalos",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string YAxisDensity => "Densidad";

    /// <inheritdoc />
    public override string YAxisFrequency => "Frecuencia relativa";

    /// <inheritdoc />
    public override string YAxisProbabilityMass => "Masa de probabilidad";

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
    public override string Observations => "Observaciones";

    /// <inheritdoc />
    public override string ObservationsTooltip => "Observaciones extraídas hasta ahora, del tamaño de muestra n.";

    /// <inheritdoc />
    public override string SampleMean => "Media muestral x̄";

    /// <inheritdoc />
    public override string SampleMeanTooltip => "Promedio de las observaciones extraídas hasta ahora.";

    /// <inheritdoc />
    public override string Mean => "Media E[X]";

    /// <inheritdoc />
    public override string MeanTooltip => "La media que predice la distribución: el promedio a largo plazo.";

    /// <inheritdoc />
    public override string SampleVariance => "Varianza muestral s²";

    /// <inheritdoc />
    public override string SampleVarianceTooltip => "Distancia cuadrática media a x̄, dividiendo entre k − 1.";

    /// <inheritdoc />
    public override string Variance => "Varianza Var[X]";

    /// <inheritdoc />
    public override string VarianceTooltip => "La dispersión que predice la distribución.";

    /// <inheritdoc />
    public override string SampleStandardDeviation => "Desv. típica muestral s";

    /// <inheritdoc />
    public override string StandardDeviation => "Desv. típica √Var[X]";

    /// <inheritdoc />
    public override string StandardDeviationTooltip => "Raíz cuadrada de la varianza, en las mismas unidades que los datos.";

    /// <inheritdoc />
    public override string BelowRange => "Por debajo del rango";

    /// <inheritdoc />
    public override string BelowRangeTooltip =>
        "Observaciones menores que la primera barra. Cuentan en todas las proporciones, pero no se dibujan.";

    /// <inheritdoc />
    public override string ProbabilityBelowRange => "P(X por debajo del rango)";

    /// <inheritdoc />
    public override string ProbabilityBelowRangeTooltip => "Probabilidad de que un valor caiga por debajo de la primera barra.";

    /// <inheritdoc />
    public override string AboveRange => "Por encima del rango";

    /// <inheritdoc />
    public override string AboveRangeTooltip =>
        "Observaciones mayores que la última barra. Cuentan en todas las proporciones, pero no se dibujan.";

    /// <inheritdoc />
    public override string ProbabilityAboveRange => "P(X por encima del rango)";

    /// <inheritdoc />
    public override string ProbabilityAboveRangeTooltip => "Probabilidad de que un valor caiga por encima de la última barra.";

    /// <inheritdoc />
    public override string ObservationsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " observación" : " observaciones");

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab01Snapshot snapshot, long sampleSize)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var statistics = snapshot.Statistics;
        var theory = snapshot.Theory;
        return $"{ObservationsProgress(snapshot.Progress, sampleSize)}. "
            + $"{SampleMean} {NumberFormat.EstimateSpoken(statistics.Mean, Powers)}, {Mean} {NumberFormat.RealSpoken(theory.Mean, Powers)}. "
            + $"{SampleVariance} {NumberFormat.EstimateSpoken(statistics.Variance, Powers)}, {Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}.";
    }

    /// <inheritdoc />
    public override string ChartSummary(Lab01Distribution distribution, long k, long n)
    {
        var theory = distribution is Lab01Distribution.Binomial or Lab01Distribution.Poisson
            ? "marcadores huecos con la probabilidad de cada valor"
            : "una curva de densidad discontinua";
        return $"Histograma de {NumberFormat.Prose.Progress(k, n)}{(n == 1 ? " observación" : " observaciones")} "
            + $"de la distribución {DistributionName(distribution)}: la muestra como barras rellenas, la teoría como {theory}.";
    }

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} observaciones";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
