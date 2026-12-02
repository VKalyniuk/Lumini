using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB09's UI strings in Spanish, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English. Two y titles are
/// shortened to fit three lines (DEC-443): the scatter's names the asset by y, the Security Market
/// Line's abbreviates "rentabilidad".
/// </summary>
public sealed class Lab09TextEs : Lab09Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    /// <inheritdoc />
    public override string Description =>
        "Simula las rentabilidades mensuales de un activo frente al mercado, estima su beta y su alfa por regresión y "
        + "descubre qué parte de su riesgo remunera el mercado.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "En 1952 Harry Markowitz mostró cómo debe elegir su cartera un inversor: sopesando la rentabilidad esperada "
        + "frente a la varianza y manteniendo muchos activos cuyas subidas y bajadas se compensan en parte. Su método "
        + "necesitaba la covarianza de cada par de activos, una carga pesada para los ordenadores de la época, y no "
        + "decía nada de los precios que resultarían si todos los inversores lo siguieran. William Sharpe, doctorando "
        + "en la UCLA, conoció a Markowitz en la RAND Corporation, y su tesis simplificó el método al ligar cada activo "
        + "a un único índice de mercado.",
        "El artículo de 1964 dio el paso siguiente: de un inversor al mercado entero. Si todos los inversores coinciden "
        + "en las perspectivas de cada activo y pueden prestar y pedir prestado a una única tasa libre de riesgo, todos "
        + "mantienen la misma combinación de activos con riesgo - en equilibrio, el propio mercado - y solo difieren en "
        + "cuánto prestan o piden prestado. La rentabilidad esperada en exceso de cualquier activo es entonces su beta, "
        + "la parte de su riesgo que se mueve con el mercado, multiplicada por la rentabilidad en exceso del mercado. "
        + "El riesgo que elimina la diversificación no recibe prima alguna.",
        "Jack Treynor, John Lintner y Jan Mossin llegaron al mismo modelo de forma independiente en pocos años, y en "
        + "1990 Sharpe compartió el Premio Nobel de Economía con Markowitz y Merton Miller. Las pruebas con "
        + "rentabilidades reales hallaron una relación más plana de lo que predice la teoría, y trabajos posteriores "
        + "añadieron otros factores además del mercado; aun así, el modelo sigue siendo el punto de partida habitual "
        + "para estimar el coste de capital y para juzgar el desempeño de un fondo. El laboratorio extrae "
        + "rentabilidades mensuales del propio modelo, de modo que una beta estimada puede compararse con la "
        + "verdadera.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada punto es un mes, con la rentabilidad en exceso del mercado en horizontal y la del activo en vertical. La "
        + "recta discontinua es la relación verdadera y = α + βx; la continua es el ajuste por mínimos cuadrados a los "
        + "puntos hasta ahora, cuya pendiente y ordenada en el origen son las estimaciones β̂ y α̂. Abajo a la "
        + "izquierda, la varianza del activo dividida en riesgo de mercado β²sₓ² y riesgo propio s_ε², en teoría y en "
        + "la muestra. Abajo a la derecha, cinco activos más con α = 0 y betas de 0.5 a 2, y el activo estudiado "
        + "resaltado, situados según su beta estimada y su rentabilidad media en exceso junto a la línea del mercado "
        + "de valores E[y] = β·mₓ. Con las rentabilidades totales a la vista, los puntos y las rectas del diagrama de "
        + "dispersión se desplazan hacia arriba y a la derecha en R_f, y la línea del mercado de valores y sus puntos "
        + "suben en R_f.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Aquí se encuentran dos afirmaciones distintas. El CAPM es una afirmación de equilibrio sobre las "
        + "rentabilidades esperadas: E[Rᵢ] − R_f = βᵢ(E[Rₘ] − R_f), de modo que un activo solo gana más si asume "
        + "más riesgo de mercado, y su alfa es 0. Aquí E[Rₘ] − R_f es mₓ. La regresión y = α + βx + ε es una forma de "
        + "medir β y α a partir de los datos; puede estimarse para cualquier activo, se cumpla o no el CAPM. Un α̂ "
        + "distinto de cero es evidencia contra el CAPM solo cuando es grande frente a su ruido de estimación, su "
        + "error estándar.";

    /// <inheritdoc />
    public override string TheoryRiskSplit =>
        "La varianza de y es β²sₓ² + s_ε². La primera parte se mueve con el mercado y no puede eliminarse "
        + "diversificando; la segunda es propia del activo y se compensa en una cartera de muchos activos. R² es la "
        + "parte que corresponde al mercado.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryRiskSplit];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Un mes es un punto. Con los 120 meses predeterminados, β̂ suele desviarse de β en torno a 0.1 y α̂ de α en "
        + "torno a 0.5 % al mes; con cuatro veces más meses, ambas desviaciones se reducen a la mitad.",
        "Todas las rentabilidades son en exceso sobre R_f salvo que se muestren las totales; las lecturas siempre usan "
        + "rentabilidades en exceso.",
        "Cambiar un valor del modelo transforma las mismas perturbaciones aleatorias; más meses añaden otras nuevas al "
        + "final.",
        "Los puntos fuera de los bordes del gráfico no se dibujan, pero se cuentan debajo de él; las lecturas usan "
        + "todos los meses.",
        "Las rentabilidades se simulan con el modelo anterior, no son datos de mercado; las rentabilidades reales "
        + "tienen colas más gruesas y betas que cambian con el tiempo.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "typical" => "Acción típica (β = 1.2)",
        "defensive" => "Acción defensiva (β = 0.6)",
        "aggressive" => "Acción agresiva (β = 1.8)",
        "index-fund" => "Fondo indexado (β = 1, sin riesgo propio)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-year" => "Un año no basta",
        "try-noise-alpha" => "Alfa de la nada",
        "try-true-alpha" => "Un alfa real",
        "try-diversifiable" => "Sobre todo riesgo propio",
        "try-sml" => "La línea del mercado de valores",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-year" =>
            "Doce meses de rentabilidades: β̂ tiene un error estándar de unos 0.3. Sube Periodos n a 600 y observa "
            + "cómo los errores estándar se reducen como 1/√n: unas siete veces.",
        "try-noise-alpha" =>
            "El α verdadero es 0 y, sin embargo, α̂ no lo es. Su estadístico t indica si destaca sobre el ruido de "
            + "estimación: con un α verdadero de 0, aproximadamente una ejecución de cada 20 sigue pareciendo "
            + "significativa al 5 %. Cambia la semilla para ver otras ejecuciones.",
        "try-true-alpha" =>
            "Un α verdadero de 0.5 % al mes con poco riesgo propio, s_ε = 2 %. A lo largo de 240 meses - 20 años - α̂ "
            + "suele quedar a varios errores estándar de 0.",
        "try-diversifiable" =>
            "Con β = 1 y s_ε = 10 %, la mayor parte de la varianza es propia del activo: R² ronda 0.17. En una cartera "
            + "de muchos activos así, el riesgo propio se compensa y solo queda el riesgo de mercado.",
        "try-sml" =>
            "A lo largo de 2" + Nbsp + "000 meses - unos 170 años - los cinco activos se asientan cerca de la recta "
            + "E[y] = β·mₓ: más beta, más rentabilidad media. Aún se dispersan un poco, porque ni siquiera 170 años "
            + "fijan una media más que de forma aproximada.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "Rentabilidad media en exceso del mercado mₓ (% al mes)",
        Lab09.MarketVolatilityId => "Volatilidad del mercado sₓ (% al mes)",
        Lab09.BetaId => "Beta verdadera β",
        Lab09.AlphaId => "Alfa verdadero α (% al mes)",
        Lab09.IdiosyncraticVolatilityId => "Volatilidad idiosincrática s_ε (% al mes)",
        Lab09.RiskFreeId => "Tasa libre de riesgo R_f (% al mes)",
        Lab09.PeriodsId => "Periodos n (meses)",
        Lab09.RawId => "Mostrar rentabilidades totales (sumar R_f)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab09.MarketMeanId => "mₓ",
        Lab09.MarketVolatilityId => "sₓ",
        Lab09.BetaId => "β",
        Lab09.AlphaId => "α",
        Lab09.IdiosyncraticVolatilityId => "s_ε",
        Lab09.RiskFreeId => "R_f",
        Lab09.PeriodsId => "n",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long periods)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(periods);
        return $"n = {NumberFormat.Prose.WorkTotal(periods)} {Months(periods)}";
    }

    /// <inheritdoc />
    public override string NeedsTwoMonths => "Necesita al menos 2 meses.";

    /// <inheritdoc />
    public override string NeedsThreeMonths => "Necesita al menos 3 meses.";

    /// <inheritdoc />
    public override string MarketNoSpread => "Las rentabilidades del mercado no tienen dispersión.";

    /// <inheritdoc />
    public override string ResidualsNoSpread => "Los residuos no tienen dispersión.";

    /// <inheritdoc />
    public override string AssetNoSpread => "Las rentabilidades del activo no tienen dispersión.";

    /// <inheritdoc />
    public override string AssetNoVariance => "El activo no tiene varianza: β = 0 y s_ε = 0.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, Lab09NoSpread noSpread = Lab09NoSpread.Market) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoMonths,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreeMonths,
        NoSpread => noSpread switch
        {
            Lab09NoSpread.Market => MarketNoSpread,
            Lab09NoSpread.Residuals => ResidualsNoSpread,
            Lab09NoSpread.Asset => AssetNoSpread,
            Lab09NoSpread.Theory => AssetNoVariance,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Periods => "Periodos";

    /// <inheritdoc />
    public override string PeriodsTooltip => "Meses simulados y tamaño de la muestra n.";

    /// <inheritdoc />
    public override string PeriodsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} {Months(n)}";

    /// <inheritdoc />
    public override string BetaEstimateTooltip => "Pendiente por mínimos cuadrados con su error estándar.";

    /// <inheritdoc />
    public override string TrueBetaTooltip => "La beta verdadera.";

    /// <inheritdoc />
    public override string AlphaEstimateTooltip =>
        "Ordenada en el origen por mínimos cuadrados con su error estándar, su estadístico t y su valor p bilateral, "
        + "según la t de Student con k − 2 grados de libertad sobre los k meses transcurridos.";

    /// <inheritdoc />
    public override string TrueAlphaTooltip => "El alfa verdadero.";

    /// <inheritdoc />
    public override string RSquared => "R² (parte de la varianza debida al mercado)";

    /// <inheritdoc />
    public override string RSquaredTooltip =>
        "β̂²·Var(x)/Var(y), la parte de la varianza muestral explicada por el mercado.";

    /// <inheritdoc />
    public override string WithStandardError(string estimate, string standardError) => $"{estimate} (SE {standardError})";

    /// <inheritdoc />
    public override string AlphaTest(string t, string p) => $"t = {t}, p = {p}";

    /// <inheritdoc />
    public override string AlphaNoiseLabel => "No significativo al 5 %: dentro del ruido de estimación.";

    /// <inheritdoc />
    public override string AlphaMissedLabel =>
        "No significativo al 5 %: el α verdadero no es 0, pero los datos aún no permiten distinguirlo del ruido.";

    /// <inheritdoc />
    public override string AlphaFoundLabel => "Significativo al 5 %.";

    /// <inheritdoc />
    public override string AlphaFalsePositiveLabel =>
        "Significativo al 5 %, aunque el α verdadero es 0: un falso positivo, aproximadamente 1 ejecución de cada 20.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab09Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var label = AlphaLabel(snapshot.AlphaSignificant, theory.Alpha) is { } text
            ? $", {text.TrimEnd('.')}"
            : string.Empty;

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} de {NumberFormat.Prose.Integer(snapshot.Periods)} {Months(snapshot.Periods)}. "
            + $"Beta estimada {NumberFormat.EstimateSpoken(snapshot.Beta, Powers)}, verdadera {NumberFormat.RealSpoken(theory.Beta, Powers)}. "
            + $"Alfa estimado {PercentSpoken(snapshot.Alpha)}, verdadero {PercentSpoken(Estimate.Of(theory.Alpha))}, "
            + $"t {NumberFormat.EstimateSpoken(snapshot.AlphaT, Powers)}{label}. "
            + $"R² {NumberFormat.EstimateSpoken(snapshot.RSquared, Powers)}, teoría {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    /// <inheritdoc />
    public override string StripPeriods => "Periodos";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Rentabilidades mensuales del activo frente a las del mercado, con la recta verdadera y la ajustada";

    /// <inheritdoc />
    public override string DecompositionChartLabel =>
        "Varianza del activo dividida en riesgo de mercado y riesgo propio, en teoría y en la muestra";

    /// <inheritdoc />
    public override string SmlChartLabel =>
        "Rentabilidad media en exceso frente a la beta de cinco activos y del activo estudiado, con la línea del "
        + "mercado de valores";

    /// <inheritdoc />
    public override string CanvasLabel => "Rentabilidades, división del riesgo y línea del mercado de valores";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab09Parameters parameters, Estimate fittedSlope)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(fittedSlope);
        var beta = NumberFormat.Prose.Plain(parameters.Beta);

        if (k < 1)
        {
            return $"Aún no hay meses: se dibujan la recta verdadera de pendiente β = {beta} y la línea del mercado de "
                + "valores." + RawSentence(parameters);
        }

        var b = fittedSlope.IsDefined ? NumberFormat.Prose.Real(fittedSlope.Value) : NumberFormat.Undefined;
        var returns = k == 1 ? "rentabilidad mensual" : "rentabilidades mensuales";
        return $"{NumberFormat.Prose.Integer(k)} {returns} de un activo frente al mercado, con la recta verdadera de "
            + $"pendiente β = {beta} y la recta ajustada de pendiente {b}. Abajo, la varianza dividida en riesgo de "
            + "mercado y riesgo propio, y cinco activos junto a la línea del mercado de valores."
            + RawSentence(parameters);
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Demasiados meses para calcularlos de antemano: se calculan {NumberFormat.Prose.Integer(parameters.Periods)} "
            + "meses en tu navegador. Mientras tanto se muestran la recta verdadera de pendiente β = "
            + $"{NumberFormat.Prose.Plain(parameters.Beta)}, la barra teórica de la división de la varianza y la línea "
            + "del mercado de valores."
            + RawSentence(parameters);
    }

    /// <inheritdoc />
    public override string RawSentence(Lab09Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.ShowRaw
            ? $" Se muestran las rentabilidades totales: cada rentabilidad incluye R_f = {NumberFormat.Prose.Plain(PercentOf(Lab09.RiskFreeId, parameters.RiskFree))} %."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Dispersión";

    /// <inheritdoc />
    public override string LegendMonths => "Meses (puntos)";

    /// <inheritdoc />
    public override string LegendNewestMonth => "Mes más reciente";

    /// <inheritdoc />
    public override string LegendTrueLine => "Recta verdadera α + βx (discontinua)";

    /// <inheritdoc />
    public override string LegendFittedLine => "Recta ajustada α̂ + β̂x";

    /// <inheritdoc />
    public override string LegendRiskSplitGroup => "División del riesgo";

    /// <inheritdoc />
    public override string LegendMarketRisk => "Riesgo de mercado";

    /// <inheritdoc />
    public override string LegendOwnRisk => "Riesgo propio";

    /// <inheritdoc />
    public override string LegendSmlGroup => "LMV";

    /// <inheritdoc />
    public override string LegendFiveAssets => "Cinco activos (estimados)";

    /// <inheritdoc />
    public override string LegendStudiedAsset => "Activo estudiado";

    /// <inheritdoc />
    public override string LegendTruePosition => "Posición verdadera (marca)";

    /// <inheritdoc />
    public override string LegendSmlLineExcess => "E[y] = β·mₓ (discontinua)";

    /// <inheritdoc />
    public override string LegendSmlLineRaw => "E[R] = R_f + β·mₓ (discontinua)";

    /// <inheritdoc />
    public override string ScatterAxisXExcess => "Rentabilidad en exceso del mercado x (% al mes)";

    /// <inheritdoc />
    public override string ScatterAxisXRaw => "Rentabilidad del mercado (% al mes)";

    /// <inheritdoc />
    public override string ScatterAxisYExcess => "Rentabilidad en exceso y (% al mes)";

    /// <inheritdoc />
    public override string ScatterAxisYRaw => "Rentabilidad del activo (% al mes)";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "{0} de {1} meses fuera de los bordes del gráfico";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string DecompositionHeading => "Varianza de y: riesgo de mercado y riesgo propio";

    /// <inheritdoc />
    public override string TheoryBar => "Teoría";

    /// <inheritdoc />
    public override string SampleBar => "Muestra";

    /// <inheritdoc />
    public override string DecompositionAxisY => "Varianza ((% al mes)²)";

    /// <inheritdoc />
    public override string BarRSquared(string value) =>
        string.Format(CultureInfo.InvariantCulture, BarRSquaredTemplate, value);

    /// <inheritdoc />
    public override string SampleBarUndefined => NeedsTwoMonths;

    /// <inheritdoc />
    public override string SmlHeading => "Línea del mercado de valores";

    /// <inheritdoc />
    public override string SmlAxisX => "Beta β";

    /// <inheritdoc />
    public override string SmlAxisYExcess => "Rent. media en exceso (% al mes)";

    /// <inheritdoc />
    public override string SmlAxisYRaw => "Rentabilidad media (% al mes)";

    /// <inheritdoc />
    public override string SmlOutsideTemplate => "{0} de 6 activos fuera de los bordes del gráfico";

    /// <inheritdoc />
    public override string SmlOutside(long outside) => Fill(SmlOutsideTemplate, outside);

    // "mes" after a count of 1, "meses" otherwise.
    private static string Months(long count) => count == 1 ? "mes" : "meses";

    // A stored return in percent, as its control shows it (decimal maths, so 0.0025 is 0.25).
    private static double PercentOf(string parameterId, double stored) => Lab09Controls.Spec(parameterId).ToDisplay(stored);

    // An alpha in percent as assistive technology reads it, followed by " %"; "—" when undefined.
    private string PercentSpoken(Estimate alpha) =>
        alpha.IsDefined
            ? NumberFormat.RealSpoken(PercentOf(Lab09.AlphaId, alpha.Value), Powers) + " %"
            : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
