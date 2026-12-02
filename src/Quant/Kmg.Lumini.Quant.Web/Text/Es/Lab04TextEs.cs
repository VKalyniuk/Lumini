using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB04's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab04TextEs : Lab04Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Extrae una muestra tras otra de una población normal, construye un intervalo de confianza con cada una y cuenta "
        + "con qué frecuencia los intervalos atrapan la media verdadera; y descubre por qué la varianza muestral divide "
        + "entre n − 1.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "En la década de 1930 los estadísticos daban habitualmente una estimación con un margen a su alrededor, pero "
        + "qué significaba ese margen era objeto de discusión. William Gosset, que firmaba como Student, había mostrado "
        + "en 1908 cómo tener en cuenta la incertidumbre adicional cuando la propia dispersión se estima a partir de una "
        + "muestra pequeña: la t de Student que ofrece el laboratorio. Ronald Fisher interpretaba esos rangos como "
        + "probabilidades fiduciales sobre el propio valor desconocido, una lectura que a muchos les resultaba difícil "
        + "de precisar.",
        "Jerzy Neyman, estadístico polaco que entonces trabajaba en el University College de Londres, dio al margen un "
        + "significado que no requiere ninguna creencia sobre el valor desconocido. En su artículo de 1937, un intervalo "
        + "de confianza es una regla que construye un intervalo a partir de los datos de modo que, en muestras "
        + "repetidas, cubra el valor verdadero con una frecuencia establecida, por ejemplo 95 veces de cada 100. La "
        + "promesa se refiere al método, no a un intervalo concreto: una vez calculado, un intervalo dado cubre la "
        + "media verdadera o no la cubre.",
        "Neyman se trasladó a Berkeley en 1938 y allí creó uno de los principales departamentos de estadística. Su "
        + "interpretación frecuentista se convirtió en la habitual en los libros de texto y en la presentación de "
        + "resultados, aunque confundirla con una probabilidad sobre el valor desconocido sigue siendo un error "
        + "frecuente. El laboratorio construye un intervalo tras otro a partir de muestras nuevas, de modo que se puede "
        + "ver cómo la proporción que cubre la media verdadera se asienta cerca de la confianza elegida, y cómo los "
        + "intervalos z ingenuos se quedan cortos con muestras pequeñas.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada réplica extrae n observaciones de una población normal N(μ, σ²) y, solo a partir de esas extracciones, "
        + "construye el intervalo x̄ ± q·s/√n para la media. El gráfico grande apila los últimos 100 intervalos, el más "
        + "reciente arriba, alrededor de una recta vertical discontinua en la μ verdadera. Un intervalo que contiene μ "
        + "la cubre y es verde; uno que no la contiene falla, se dibuja en rosa y se marca en la columna de fallos. El "
        + "primer gráfico pequeño es la cobertura acumulada: la proporción de todos los intervalos completados que "
        + "cubren μ, frente a la cobertura teórica y su banda. El segundo es la media acumulada de dos estimaciones de "
        + "la varianza, s²ₙ₋₁ y s²ₙ, frente a σ² y (n − 1)σ²/n. Junto a los gráficos, cada lectura aparece al lado de "
        + "su teoría.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Extrae n observaciones independientes de una distribución normal con media μ y desviación típica σ. La media "
        + "muestral x̄ estima μ, y la desviación típica muestral s, que divide entre n − 1, estima σ. El intervalo "
        + "x̄ ± q·s/√n se construye solo a partir de los datos: nunca usa μ ni σ. Si q es el cuantil t de Student "
        + "t₁₋α/₂, n−1, el procedimiento cubre μ con probabilidad exactamente 1 − α, sean cuales sean n, μ y σ.";

    /// <inheritdoc />
    public override string TheoryProcedure =>
        "El nivel de confianza es una promesa sobre el procedimiento, no sobre un intervalo. Antes de las extracciones, "
        + "un intervalo construido así contendrá μ con probabilidad 1 − α. Una vez construido, un intervalo completado "
        + "contiene μ o no la contiene: cada uno de la pila cubre o falla, y ninguno acierta en un 95 %. 1 − α describe "
        + "el procedimiento a lo largo de muestras repetidas: a la larga, aproximadamente esa proporción de los "
        + "intervalos cubre μ, que es lo que muestra la cobertura acumulada.";

    /// <inheritdoc />
    public override string TheoryTAgainstZ =>
        "Por qué t y no z. s se estima a partir de las mismas n extracciones y a menudo es menor que σ, así que "
        + "x̄ ± z·s/√n resulta demasiado estrecho con demasiada frecuencia. El cuantil t es mayor que z justo lo "
        + "necesario para compensarlo. El intervalo ingenuo se queda más corto con n pequeño - con n = 3 y 0.95 su "
        + "cobertura es de alrededor de 0.81 - y la diferencia se desvanece a medida que n crece y s se acerca a σ.";

    /// <inheritdoc />
    public override string TheoryVariance =>
        "Estimar la varianza. El gráfico del sesgo promedia dos estimaciones de σ² sobre las réplicas. Dividir entre "
        + "n − 1 da s²ₙ₋₁, cuyo promedio se acerca a σ²: es insesgado. Dividir entre n da s²ₙ, cuyo promedio se acerca "
        + "a (n − 1)σ²/n, algo demasiado pequeño, porque las desviaciones se miden desde x̄, que está más cerca de los "
        + "datos que μ. Son promedios de estimaciones puntuales, no un intervalo: el laboratorio no construye ningún "
        + "intervalo de confianza para σ², que necesitaría otro procedimiento.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryProcedure, TheoryTAgainstZ, TheoryVariance];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "La cobertura es una proporción a largo plazo. Con r intervalos oscila alrededor de la teoría en "
        + "aproximadamente √(c(1 − c)/r): con r = 200 y 0.95 eso es alrededor de 0.015, así que una ejecución que "
        + "termina en 0.93 o 0.97 es normal. La banda muestra hasta dónde suele llegar la oscilación, y es ancha en "
        + "las primeras réplicas.",
        "El intervalo t es exacto aquí porque las extracciones son normales. Para otras poblaciones su cobertura es "
        + "solo aproximada, mejor con n grande; este laboratorio extrae solo de una población normal.",
        "La pila muestra los últimos 100 intervalos. La cobertura y todas las lecturas cuentan todos los intervalos "
        + "completados.",
        "Un intervalo más ancho que el gráfico llega hasta su borde y termina en una flecha. Con n = 2 el cuantil t es "
        + "grande - 12.71 con 0.95, 636.6 con 0.999 -, así que la mayoría de los intervalos se salen del gráfico: eso "
        + "es lo poco que pueden decir dos extracciones.",
        "μ y σ se conocen aquí solo para que el laboratorio pueda juzgar cada intervalo. En la práctica son "
        + "desconocidas, y un intervalo a partir de una sola muestra es todo lo que tienes.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "conf-90" => "90 % de confianza",
        "conf-95" => "95 % de confianza",
        "conf-99" => "99 % de confianza",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-drag-confidence" => "Arrastra la confianza",
        "try-move-mu-sigma" => "μ y σ no importan",
        "try-naive-z" => "El z ingenuo se queda corto",
        "try-large-n" => "Las muestras grandes ocultan el error",
        "try-bias-small-n" => "Por qué dividir entre n − 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-drag-confidence" =>
            "Arrastra Confianza 1 − α despacio hacia abajo, hasta 0.5, y hacia arriba, hasta 0.999. Cada intervalo se "
            + "estira o se encoge alrededor de su propia x̄, y cambia de color justo cuando uno de sus extremos cruza μ. "
            + "Las extracciones nunca cambian; solo cambia q.",
        "try-move-mu-sigma" =>
            "Arrastra μ o σ. Las extracciones y los intervalos se desplazan y se estiran juntos, y al soltar el gráfico "
            + "vuelve a la misma imagen. La cobertura no cambia en absoluto: medida desde μ en unidades de σ, cada "
            + "réplica sigue siendo la misma. El procedimiento es pivotal.",
        "try-naive-z" =>
            "Cada réplica tiene solo 3 extracciones, y el intervalo usa z₁₋α/₂ = 1.96 como si s fuera σ. s suele ser "
            + "demasiado pequeño, así que los intervalos son demasiado estrechos y fallan mucho más a menudo: la "
            + "cobertura teórica es de alrededor de 0.81, no 0.95. Cambia Método a t de Student: las mismas "
            + "extracciones dan intervalos más anchos, y la cobertura vuelve hacia 0.95.",
        "try-large-n" =>
            "Con 100 extracciones por réplica, s está cerca de σ, y la cobertura teórica del intervalo z ingenuo es de "
            + "alrededor de 0.947, casi 0.95. El error que pesaba con n = 3 casi desaparece, y por eso los intervalos z "
            + "son habituales con muestras grandes.",
        "try-bias-small-n" =>
            "Con n = 2 el sesgo es máximo. Observa el gráfico del sesgo: la media de s²ₙ₋₁ se asienta alrededor de σ², "
            + "mientras que la media de s²ₙ se asienta alrededor de la mitad, (n − 1)σ²/n = σ²/2. Dividir entre n − 1 "
            + "compensa que la dispersión se mida desde x̄ en lugar de desde μ.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string MethodStudentT => "t de Student";

    /// <inheritdoc />
    public override string MethodNaiveZ => "z ingenuo";

    /// <inheritdoc />
    public override string MethodName(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodStudentT,
        Lab04Method.NaiveZ => MethodNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string MethodHelperStudentT => "q = t₁₋α/₂, n−1 - tiene en cuenta que σ se estima con s.";

    /// <inheritdoc />
    public override string MethodHelperNaiveZ => "q = z₁₋α/₂ - trata s como si fuera σ.";

    /// <inheritdoc />
    public override string MethodHelper(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodHelperStudentT,
        Lab04Method.NaiveZ => MethodHelperNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab04.MuId => "Media μ",
        Lab04.SigmaId => "Desv. típica σ",
        Lab04.ObservationsId => "Observaciones por réplica n",
        Lab04.ConfidenceId => "Confianza 1 − α",
        Lab04.MethodId => "Método",
        Lab04.ReplicatesId => "Réplicas R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab04.MuId => "μ",
        Lab04.SigmaId => "σ",
        Lab04.ObservationsId => "n",
        Lab04.ConfidenceId => "1 − α",
        Lab04.ReplicatesId => "R",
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
    public override string NeedsOneReplicate => "Necesita al menos 1 réplica.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicate,
        NeedsAtLeastObservations needs => $"Necesita al menos {NumberFormat.Prose.Integer(needs.Count)} réplicas.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string LegendStackGroup => "Pila de intervalos";

    /// <inheritdoc />
    public override string LegendCovers => "Intervalo que cubre μ";

    /// <inheritdoc />
    public override string LegendMisses => "Intervalo que no cubre μ (marcado en la columna de fallos)";

    /// <inheritdoc />
    public override string LegendMu => "Media verdadera μ (discontinua)";

    /// <inheritdoc />
    public override string LegendChevron => "Intervalo que sale del gráfico (flecha)";

    /// <inheritdoc />
    public override string LegendCoverageGroup => "Cobertura acumulada";

    /// <inheritdoc />
    public override string LegendRunningCoverage => "Cobertura acumulada (continua)";

    /// <inheritdoc />
    public override string LegendTheoreticalCoverage => "Cobertura teórica (discontinua)";

    /// <inheritdoc />
    public override string LegendBand => "Banda ≈ 95 % (aproximación normal)";

    /// <inheritdoc />
    public override string LegendNominal => "1 − α nominal (línea fina)";

    /// <inheritdoc />
    public override string LegendBiasGroup => "Sesgo del estimador";

    /// <inheritdoc />
    public override string LegendUnbiased => "Media de s²ₙ₋₁ (gruesa)";

    /// <inheritdoc />
    public override string LegendBiased => "Media de s²ₙ (fina)";

    /// <inheritdoc />
    public override string LegendVariance => "σ² (discontinua)";

    /// <inheritdoc />
    public override string LegendBiasedExpectation => "(n − 1)σ²/n (punteada)";

    /// <inheritdoc />
    public override string StackChartLabel =>
        "Intervalos de confianza de las últimas réplicas alrededor de la media verdadera μ";

    /// <inheritdoc />
    public override string CoverageChartLabel => "Cobertura acumulada de los intervalos frente a la cobertura teórica";

    /// <inheritdoc />
    public override string BiasChartLabel =>
        "Medias acumuladas de las dos estimaciones de la varianza frente a σ² y (n − 1)σ²/n";

    /// <inheritdoc />
    public override string CanvasLabel =>
        "Intervalos de confianza, su cobertura acumulada y las estimaciones de la varianza";

    /// <inheritdoc />
    public override string ChartSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, long covered, double coverage)
    {
        var draws = $"{NumberFormat.Prose.Integer(observations)} {DrawsWord(observations)} con un nivel de confianza "
            + $"{NumberFormat.Prose.Real(confidence)} y {SummaryQuantile(method)}";
        var c = NumberFormat.Prose.Real(coverage);
        if (r < 1)
        {
            return $"Aún no hay intervalos: {NumberFormat.Prose.Progress(r, replicates)} {ReplicatesWord(replicates)}, "
                + $"cada una con {draws}. Debajo, la cobertura teórica {c} con su banda, y las rectas de la varianza σ² "
                + "y (n − 1)σ²/n.";
        }

        var shown = Math.Min(r, Lab04.IntervalStackSize);
        return $"Los últimos {NumberFormat.Prose.Integer(shown)} de {NumberFormat.Prose.Progress(r, replicates)} intervalos "
            + $"de confianza, cada uno con {draws}, como segmentos horizontales alrededor de una recta vertical "
            + $"discontinua en μ; {NumberFormat.Prose.Integer(covered)} de {NumberFormat.Prose.Integer(r)} cubren μ y cada "
            + $"fallo se marca en la columna de fallos. Debajo, la cobertura acumulada frente a la cobertura teórica {c} "
            + "con su banda, y las medias acumuladas de s²ₙ₋₁ y s²ₙ frente a σ² y (n − 1)σ²/n.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, double coverage)
    {
        return $"Demasiadas extracciones para calcularlas de antemano: {NumberFormat.Prose.Progress(r, replicates)} "
            + $"{ReplicatesWord(replicates)}, cada una con {NumberFormat.Prose.Integer(observations)} "
            + $"{DrawsWord(observations)} con un nivel de confianza {NumberFormat.Prose.Real(confidence)} y "
            + $"{SummaryQuantile(method)}, se calculan en tu navegador. Debajo, la cobertura teórica "
            + $"{NumberFormat.Prose.Real(coverage)} con su banda, y las rectas de la varianza σ² y (n − 1)σ²/n.";
    }

    /// <inheritdoc />
    public override string StripCoverage => "Cobertura | teoría";

    /// <inheritdoc />
    public override string StripWidth => "Ancho | E[ancho]";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab04Snapshot snapshot, long replicates)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var counts = snapshot.Completed >= 1 ? $", {CoverageCounts(snapshot.Covered, snapshot.Completed)}" : string.Empty;
        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{Coverage} {NumberFormat.EstimateSpoken(snapshot.Coverage, Powers)}{counts}, "
            + $"{TheoreticalCoverage} {NumberFormat.RealSpoken(theory.Coverage, Powers)}. "
            + $"{MeanWidth} {NumberFormat.EstimateSpoken(snapshot.MeanWidth, Powers)}, "
            + $"{ExpectedWidth} {NumberFormat.RealSpoken(theory.ExpectedWidth, Powers)}. "
            + $"{MeanUnbiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanUnbiasedVariance, Powers)}, "
            + $"{Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}. "
            + $"{MeanBiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanBiasedVariance, Powers)}, "
            + $"{ExpectedBiasedVariance} {NumberFormat.RealSpoken(theory.ExpectedBiasedVariance, Powers)}.";
    }

    /// <inheritdoc />
    public override string Replicates => "Réplicas";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Réplicas calculadas hasta ahora, de un total de R. Cada una extrae n observaciones y construye un intervalo.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + " " + ReplicatesWord(total);

    /// <inheritdoc />
    public override string Coverage => "Cobertura";

    /// <inheritdoc />
    public override string CoverageTooltip => "Proporción de los intervalos completados que contienen μ, extremos incluidos.";

    /// <inheritdoc />
    public override string CoverageCounts(long covered, long completed) =>
        NumberFormat.Progress(covered, completed) + " cubren μ";

    /// <inheritdoc />
    public override string TheoreticalCoverage => "Cobertura teórica";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltipStudentT =>
        "Con el cuantil t, el procedimiento cubre μ con probabilidad exactamente 1 − α, para cualquier n, μ y σ.";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltipNaiveZ =>
        "Con el cuantil z y una σ estimada, el procedimiento cubre μ con probabilidad 2·F_t,n−1(z₁₋α/₂) − 1, menor que "
        + "1 − α; la diferencia se cierra a medida que crece n.";

    /// <inheritdoc />
    public override string TheoreticalCoverageTooltip(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => TheoreticalCoverageTooltipStudentT,
        Lab04Method.NaiveZ => TheoreticalCoverageTooltipNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <inheritdoc />
    public override string MeanWidth => "Ancho medio";

    /// <inheritdoc />
    public override string MeanWidthTooltip =>
        "Longitud media de los intervalos completados: extremo superior menos extremo inferior.";

    /// <inheritdoc />
    public override string ExpectedWidth => "E[ancho]";

    /// <inheritdoc />
    public override string ExpectedWidthTooltip =>
        "Longitud esperada de un intervalo, 2·q·σ·c₄(n)/√n. c₄(n) compensa que s sea, en promedio, algo menor que σ.";

    /// <inheritdoc />
    public override string MeanUnbiasedVariance => "Media de s²ₙ₋₁";

    /// <inheritdoc />
    public override string MeanUnbiasedVarianceTooltip =>
        "Promedio sobre las réplicas de la varianza muestral, dividiendo entre n − 1.";

    /// <inheritdoc />
    public override string VarianceTooltip =>
        "La varianza verdadera. Dividir entre n − 1 hace que la varianza muestral sea insesgada: su promedio se acerca a σ².";

    /// <inheritdoc />
    public override string MeanBiasedVariance => "Media de s²ₙ";

    /// <inheritdoc />
    public override string MeanBiasedVarianceTooltip => "Promedio sobre las réplicas de la varianza muestral, dividiendo entre n.";

    /// <inheritdoc />
    public override string ExpectedBiasedVarianceTooltip =>
        "Lo que da en promedio dividir entre n: se queda corto por el factor (n − 1)/n.";

    /// <inheritdoc />
    public override string StackAxisX => "Valor x";

    /// <inheritdoc />
    public override string StackAxisY => "Réplicas, la última arriba";

    /// <inheritdoc />
    public override string CoverageAxisX => "Réplicas r";

    /// <inheritdoc />
    public override string CoverageAxisY => "Cobertura";

    /// <inheritdoc />
    public override string BiasAxisX => "Réplicas r";

    /// <inheritdoc />
    public override string BiasAxisY => "Varianza";

    /// <inheritdoc />
    public override string CoverageHeading => "Cobertura acumulada";

    /// <inheritdoc />
    public override string BiasHeading => "Sesgo del estimador";

    /// <inheritdoc />
    public override string MissLabel => "fallo";

    /// <inheritdoc />
    public override string SubsetNoteTemplate => "Últimos 100 de {0} intervalos";

    /// <inheritdoc />
    public override string SubsetNote(long completed) =>
        string.Format(CultureInfo.InvariantCulture, SubsetNoteTemplate, NumberFormat.Prose.Plain(completed));

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} réplicas";

    // The quantile inside the summary, after "y".
    private static string SummaryQuantile(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => "el cuantil t de Student",
        Lab04Method.NaiveZ => "el cuantil z ingenuo",
        _ => throw Unknown(nameof(method), method),
    };

    private static string ReplicatesWord(long count) => count == 1 ? "réplica" : "réplicas";

    private static string DrawsWord(long count) => count == 1 ? "extracción" : "extracciones";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
