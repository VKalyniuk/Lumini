using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB08's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab08TextEs : Lab08Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    /// <inheritdoc />
    public override string Description =>
        "Observa cómo los precios siguen un movimiento browniano tal como los modeló Bachelier en 1900: la dispersión "
        + "crece como la raíz cuadrada del tiempo, los precios caen por debajo de cero y un modelo geométrico se separa "
        + "del aritmético.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "A finales del siglo XIX la Bolsa de París negociaba los bonos del Estado francés, las rentas, junto con "
        + "contratos a plazo y opciones sobre ellos, y sus precios se movían cada día por razones que nadie podía "
        + "prever. Louis Bachelier, que había estudiado matemáticas en la Sorbona, hizo de este mercado el tema de su "
        + "tesis doctoral sobre la teoría de la especulación, dirigida por Henri Poincaré y defendida en marzo de 1900. "
        + "El informe de Poincaré señaló que el tema se apartaba un poco de los que solían elegir los candidatos, y el "
        + "tribunal concedió a la tesis la calificación honorable, por debajo de la más alta.",
        "Bachelier trató el precio como la suma de muchas perturbaciones pequeñas e independientes. A partir de ahí "
        + "dedujo la ley del precio en una fecha posterior: una distribución normal centrada en el precio de hoy, cuya "
        + "dispersión crece con la raíz cuadrada del tiempo que queda por delante y que se difunde como el calor en la "
        + "ecuación de Fourier, una comparación que él mismo hizo. Usó esa ley para valorar las opciones negociadas en "
        + "la Bolsa y contrastó sus resultados con datos de mercado. Esas matemáticas son lo que hoy se llama "
        + "movimiento browniano, cinco años antes de que Einstein lo usara para las partículas en un líquido. El modelo "
        + "es aritmético: los precios varían en cantidades, no en porcentajes, así que pueden caer por debajo de cero.",
        "Los matemáticos llevaron el trabajo más lejos - Kolmogorov lo citó en 1931 al sentar las bases de los "
        + "procesos de Markov en tiempo continuo -, pero los economistas lo pasaron por alto durante medio siglo. En la "
        + "década de 1950 Leonard Savage dio con la tesis y llamó sobre ella la atención de Paul Samuelson; Samuelson "
        + "sustituyó más tarde el modelo aritmético por uno geométrico, en el que los precios no pueden volverse "
        + "negativos, y ese modelo pasó a ser la base de Black–Scholes. El laboratorio simula las trayectorias "
        + "aritméticas de Bachelier, de modo que la dispersión que crece con √t y las trayectorias que cruzan el cero "
        + "se pueden ver mientras se forman.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "en francés";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada trayectoria es un precio simulado. Parte de S₀ y, a lo largo de K pasos de tiempo iguales hasta el "
        + "horizonte T, suma una deriva ν por año y una perturbación normal escalada por σ. El gráfico grande dibuja "
        + "hasta 200 trayectorias - las 200 primeras cuando hay más -, con la trayectoria 1 resaltada, la media "
        + "discontinua S₀ + νt y la banda sombreada de dos desviaciones típicas, ±2σ√t. Debajo, la distribución de los M "
        + "precios en el instante actual frente a la densidad normal. Con la superposición MBG activada, cada "
        + "trayectoria dibujada tiene una gemela geométrica discontinua impulsada por las mismas perturbaciones. Con los "
        + "incrementos visibles, una tercera fila compara las perturbaciones con la normal estándar, y la media y la "
        + "varianza del movimiento browniano W con 0 y t.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "El movimiento browniano W parte de 0 y suma incrementos normales independientes: en un paso de tiempo Δt el "
        + "cambio es normal con media 0 y varianza Δt. Así, Wₜ tiene media 0 y varianza t, y su dispersión crece como "
        + "√t. El precio de Bachelier añade una deriva y escala las perturbaciones: Sₜ = S₀ + νt + σWₜ, un precio normal "
        + "con media S₀ + νt y varianza σ²t.";

    /// <inheritdoc />
    public override string TheoryNegativePrices =>
        "El modelo de Bachelier admite precios negativos. Nada impide que una perturbación normal lleve Sₜ por debajo "
        + "de 0, y el modelo nunca pone a una trayectoria un suelo en cero: cuando S₀ es pequeño frente a σ√T, una parte "
        + "visible de las trayectorias termina por debajo de cero, de acuerdo con P(Sₜ < 0). Los precios reales de las "
        + "acciones no pueden ser negativos, y esa es una de las razones por las que el modelo geométrico sustituyó al "
        + "de Bachelier para las acciones; algunos precios, como los tipos de interés y unas pocas materias primas, han "
        + "llegado a ser negativos, y para ellos se sigue usando el modelo aritmético.";

    /// <inheritdoc />
    public override string TheoryScaling =>
        "El tiempo y la dispersión están ligados: un horizonte cuatro veces mayor da el doble de dispersión, porque la "
        + "desviación típica es σ√t. Cambiar T reescala las mismas trayectorias en lugar de dibujar otras nuevas, y "
        + "cambiar el número de pasos K vuelve a trazar las trayectorias sobre una nueva malla temporal a partir de las "
        + "mismas perturbaciones.";

    /// <inheritdoc />
    public override string TheoryGbm =>
        "La gemela geométrica usa las mismas perturbaciones con la volatilidad σ/S₀ y la deriva ν/S₀, de modo que ambos "
        + "modelos empiezan con la misma deriva y la misma dispersión. En un horizonte corto con σ pequeña las dos "
        + "trayectorias se mantienen cerca; en un horizonte largo la geométrica se mantiene por encima de 0 y desarrolla "
        + "una larga cola derecha, mientras que la aritmética sigue siendo simétrica y puede volverse negativa.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryNegativePrices, TheoryScaling, TheoryGbm];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Las lecturas promedian sobre las M trayectorias en un mismo instante. Con M = 400 en los valores "
        + "predeterminados, el precio medio oscila en torno a S₀ + νt en aproximadamente σ√t/√M, alrededor de 1 en t = 1.",
        "Se dibujan como máximo 200 trayectorias, para que el gráfico sea legible; las lecturas y los histogramas "
        + "cuentan todas las trayectorias.",
        "Cambiar S₀, σ, ν o T transforma las mismas perturbaciones aleatorias; más trayectorias añaden otras nuevas al "
        + "final, y un nuevo número de pasos coloca las mismas perturbaciones sobre una nueva malla temporal.",
        "El gráfico de trayectorias muestra la banda con un pequeño margen alrededor; las pocas trayectorias que salen "
        + "de él se cortan en el borde. La distribución abarca la zona donde se espera el 99.8 % de los precios en todo "
        + "el horizonte, y los precios fuera de ella se cuentan en ◂ por debajo y por encima ▸, no se descartan.",
        "La superposición MBG se dibuja solo para S₀ > 0: su volatilidad σ/S₀ no está definida con un precio nulo.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "standard" => "Estándar (S₀ = 100, σ = 20)",
        "drift-up" => "Deriva al alza (ν = 20)",
        "drift-down" => "Deriva a la baja (ν = −20)",
        "near-zero" => "Cerca de cero (S₀ = 20)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-one-path" => "Una trayectoria no es una distribución",
        "try-scaling" => "Cuatro veces el tiempo, el doble de dispersión",
        "try-negative-prices" => "Los precios pueden ser negativos",
        "try-gbm-agrees" => "Corto y tranquilo: los modelos coinciden",
        "try-gbm-diverges" => "Largo y agitado: los modelos se separan",
        "try-increments" => "Las piezas básicas",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-one-path" =>
            "Una sola trayectoria de precio durante un año. Sus lecturas de varianza dicen «Se necesitan al menos 2 "
            + "trayectorias.»: una trayectoria muestra una historia, no una dispersión. Ahora arrastra «Trayectorias M» "
            + "hasta 400: las trayectorias se abren en abanico dentro de la banda y las lecturas empiezan a seguir su "
            + "teoría.",
        "try-scaling" =>
            "400 trayectorias durante cuatro años. La banda termina en ±80 alrededor de S₀, el doble de los ±40 de un año. "
            + "Arrastra T entre 1 y 4: las mismas trayectorias se estiran y la banda se ensancha como √T.",
        "try-negative-prices" =>
            "S₀ = 20 con σ = 20 durante cinco años. Alrededor de un tercio de las trayectorias termina por debajo de 0, "
            + "cerca de P(S_T < 0) ≈ 0.33. El modelo de Bachelier no tiene suelo en cero.",
        "try-gbm-agrees" =>
            "Con σ = 5 durante tres meses, cada gemela geométrica casi cubre su trayectoria: en un horizonte corto con "
            + "poca volatilidad, los dos modelos son casi iguales.",
        "try-gbm-diverges" =>
            "S₀ = 40 con σ = 20 durante cinco años. Alrededor de una trayectoria de cada cinco termina por debajo de 0 con "
            + "Bachelier, P(S_T < 0) ≈ 0.19, mientras que todas las gemelas geométricas se mantienen por encima de 0 y las "
            + "más altas se salen por la parte superior del gráfico.",
        "try-increments" =>
            "Las perturbaciones Z detrás de cada trayectoria, frente a la normal estándar, y la media y la varianza de W "
            + "a lo largo del tiempo frente a 0 y t: el movimiento browniano se construye con pasos normales "
            + "independientes cuyas varianzas suman t.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "Precio inicial S₀",
        Lab08.VolatilityId => "Volatilidad σ (precio/√año)",
        Lab08.DriftId => "Deriva ν (precio/año)",
        Lab08.HorizonId => "Horizonte T (años)",
        Lab08.StepsId => "Pasos K",
        Lab08.PathsId => "Trayectorias M",
        Lab08.GbmId => "Superposición MBG",
        Lab08.IncrementsId => "Mostrar incrementos",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab08.InitialPriceId => "S₀",
        Lab08.VolatilityId => "σ",
        Lab08.DriftId => "ν",
        Lab08.HorizonId => "T",
        Lab08.StepsId => "K",
        Lab08.PathsId => "M",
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
    public override string NeedsOneStep => "Se necesita al menos 1 paso.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Se necesitan al menos 2 trayectorias.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneStep,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Time => "Tiempo";

    /// <inheritdoc />
    public override string TimeTooltip => "Tiempo transcurrido y el horizonte T.";

    /// <inheritdoc />
    public override string TimeProgress(double t, double horizon) => $"{Years(t)} / {Years(horizon)} años";

    /// <inheritdoc />
    public override string StepOfSteps(long k, long steps) =>
        $"paso {NumberFormat.Integer(k)} de {NumberFormat.Integer(steps)}";

    /// <inheritdoc />
    public override string MeanPrice => "Precio medio";

    /// <inheritdoc />
    public override string MeanPriceTooltip => "La media de Sₜ sobre las M trayectorias.";

    /// <inheritdoc />
    public override string VarianceOfPrices => "Varianza de los precios";

    /// <inheritdoc />
    public override string VarianceOfPricesUnit => "precio²";

    /// <inheritdoc />
    public override string VarianceOfPricesTooltip =>
        "La varianza muestral de Sₜ sobre las M trayectorias, dividiendo por M − 1.";

    /// <inheritdoc />
    public override string MeanOfW => "Media de W";

    /// <inheritdoc />
    public override string MeanOfWTooltip => "La media del movimiento browniano Wₜ sobre las M trayectorias.";

    /// <inheritdoc />
    public override string VarianceOfW => "Varianza de W";

    /// <inheritdoc />
    public override string VarianceOfWUnit => "años";

    /// <inheritdoc />
    public override string VarianceOfWTooltip => "La varianza muestral de Wₜ sobre las M trayectorias.";

    /// <inheritdoc />
    public override string ShareBelowZero => "Proporción por debajo de 0";

    /// <inheritdoc />
    public override string ShareBelowZeroTooltip =>
        "Proporción de las M trayectorias cuyo precio está ahora por debajo de 0.";

    /// <inheritdoc />
    public override string PathsBelowZero(long count, long paths) =>
        PathsProgress(count, paths) + " por debajo de 0";

    /// <inheritdoc />
    public override string NegativeProbabilityTooltip => "Φ(−(S₀ + νt)/(σ√t)), 0 en t = 0.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab08Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.NegativeShare.IsDefined
            ? $", {PathsProgress(snapshot.NegativeCount, snapshot.Paths)}"
            : string.Empty;

        return $"{Years(theory.TimeAt(k))} / {Years(theory.Horizon)} años. "
            + $"{MeanPrice} {NumberFormat.EstimateSpoken(snapshot.PriceMean, Powers)}, "
            + $"{ExpectedPrice} {NumberFormat.RealSpoken(theory.PriceMeanAt(k), Powers)}. "
            + $"{VarianceOfPrices} {NumberFormat.EstimateSpoken(snapshot.PriceVariance, Powers)}, "
            + $"{PriceVariance} {NumberFormat.RealSpoken(theory.PriceVarianceAt(k), Powers)}. "
            + $"{ShareBelowZero} {NumberFormat.EstimateSpoken(snapshot.NegativeShare, Powers)}{counts}, "
            + $"{NegativeProbability} {NumberFormat.RealSpoken(theory.NegativeShareAt(k), Powers)}.";
    }

    /// <inheritdoc />
    public override string StripMean => "Media | teoría";

    /// <inheritdoc />
    public override string StripBelowZero => "Bajo 0 | teoría";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Trayectorias de precio simuladas a lo largo del tiempo, con la media y una banda de dos desviaciones típicas";

    /// <inheritdoc />
    public override string DistributionChartLabel =>
        "Distribución de los precios en el instante actual frente a la densidad normal";

    /// <inheritdoc />
    public override string IncrementsChartLabel => "Histograma de las perturbaciones frente a la normal estándar";

    /// <inheritdoc />
    public override string MomentsChartLabel =>
        "Media y varianza del movimiento browniano a lo largo del tiempo frente a 0 y t";

    /// <inheritdoc />
    public override string CanvasLabel => "Trayectorias de precio, su distribución y sus perturbaciones";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab08Parameters parameters, double mean, long belowZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = Lab08Theory.For(parameters);
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var s0 = NumberFormat.Prose.Plain(parameters.InitialPrice);
        var horizon = Years(parameters.Horizon);
        var one = parameters.Paths == 1;

        if (k < 1)
        {
            return $"No ha pasado tiempo: {m} {(one ? "trayectoria de precio, en" : "trayectorias de precio, todas en")} "
                + $"S₀ = {s0}. La media y la banda se dibujan sobre el horizonte de {horizon} años."
                + GbmUndefinedSentence(parameters);
        }

        var t = Years(theory.TimeAt((int)k));
        var drawn = parameters.Paths > DrawnPaths
            ? $"se dibujan las {NumberFormat.Prose.Integer(DrawnPaths)} primeras, "
            : string.Empty;
        var gbm = parameters.ShowGbm && theory.GbmVolatility.IsDefined
            ? (one ? ", con su gemela geométrica" : ", cada una con su gemela geométrica")
            : string.Empty;
        var increments = parameters.ShowIncrements ? ", y las perturbaciones y los momentos de W" : string.Empty;
        return $"{m} {(one ? "trayectoria de precio simulada" : "trayectorias de precio simuladas")} desde S₀ = {s0}, "
            + $"transcurridos {t} de {horizon} años, con volatilidad σ = {NumberFormat.Prose.Plain(parameters.Volatility)} "
            + $"y deriva ν = {NumberFormat.Prose.Plain(parameters.Drift)}; {drawn}con la media S₀ + νt y una banda de dos "
            + $"desviaciones típicas{gbm}. En t = {t} su media es {NumberFormat.Prose.Real(mean)} frente a "
            + $"{NumberFormat.Prose.Real(theory.PriceMeanAt((int)k))}, y {NumberFormat.Prose.Integer(belowZero)} de "
            + $"{m} {(one ? "está" : "están")} por debajo de 0. Debajo, la distribución de {(one ? "su precio" : "sus precios")} "
            + $"frente a la densidad normal{increments}.{GbmUndefinedSentence(parameters)}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long k, Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        var t = Years(Lab08Theory.For(parameters).TimeAt((int)k));
        return $"Demasiados pasos para calcularlos de antemano: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{(one ? "trayectoria" : "trayectorias")} de {NumberFormat.Prose.Integer(parameters.Steps)} pasos se "
            + $"{(one ? "calcula" : "calculan")} en tu navegador. Mientras tanto se muestran la media y la banda, y la "
            + $"densidad normal en t = {t}.{GbmUndefinedSentence(parameters)}";
    }

    /// <inheritdoc />
    public override string LegendPathsGroup => "Trayectorias";

    /// <inheritdoc />
    public override string LegendHighlight => "Trayectoria 1 (resaltada)";

    /// <inheritdoc />
    public override string LegendOtherPaths => "Otras trayectorias";

    /// <inheritdoc />
    public override string LegendGbmTwins => "Gemelas MBG (discontinuas)";

    /// <inheritdoc />
    public override string LegendMeanLine => "Media S₀ + νt (discontinua)";

    /// <inheritdoc />
    public override string LegendBand => "Banda ± 2σ√t (sombreada)";

    /// <inheritdoc />
    public override string LegendDistributionGroup => "Distribución";

    /// <inheritdoc />
    public override string LegendPriceBars => "Trayectorias en cada precio (barras rellenas)";

    /// <inheritdoc />
    public override string LegendNormalDensity => "Densidad normal (discontinua)";

    /// <inheritdoc />
    public override string LegendBelowZero => "Por debajo de 0 (coloreado)";

    /// <inheritdoc />
    public override string LegendIncrementsGroup => "Incrementos";

    /// <inheritdoc />
    public override string LegendShockBars => "Perturbaciones (barras rellenas)";

    /// <inheritdoc />
    public override string LegendStandardNormal => "N(0, 1) (discontinua)";

    /// <inheritdoc />
    public override string LegendMomentLines => "Var(Wₜ) y media de Wₜ (líneas)";

    /// <inheritdoc />
    public override string LegendMomentTheory => "t y 0 (discontinuas)";

    /// <inheritdoc />
    public override string PathsAxisX => "Tiempo t (años)";

    /// <inheritdoc />
    public override string PathsAxisY => "Precio S";

    /// <inheritdoc />
    public override string DistributionHeading => "Distribución de Sₜ";

    /// <inheritdoc />
    public override string IncrementsHeading => "Perturbaciones Z";

    /// <inheritdoc />
    public override string MomentsHeading => "Momentos de Wₜ";

    /// <inheritdoc />
    public override string DistributionAxisX => "Precio S";

    /// <inheritdoc />
    public override string DistributionAxisY => "Dens.";

    /// <inheritdoc />
    public override string IncrementsAxisX => "Perturbación Z";

    /// <inheritdoc />
    public override string IncrementsAxisY => "Densidad";

    /// <inheritdoc />
    public override string MomentsAxisX => "Tiempo t (años)";

    /// <inheritdoc />
    public override string MomentsAxisY => "Media (√año) y var. (año) de Wₜ";

    /// <inheritdoc />
    public override string ShowingPathsTemplate => "Se muestran 200 de {0} trayectorias";

    /// <inheritdoc />
    public override string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <inheritdoc />
    public override string GbmUndefinedCaption => "La superposición MBG necesita S₀ > 0.";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} por encima ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string DistributionCaptionTemplate => "En t = {0} años, paso {1} de {2}";

    /// <inheritdoc />
    public override string DistributionCaption(double t, long k, long steps) =>
        string.Format(
            CultureInfo.InvariantCulture,
            DistributionCaptionTemplate,
            Years(t),
            NumberFormat.Prose.Plain(k),
            NumberFormat.Prose.Plain(steps));

    /// <inheritdoc />
    public override string NoStepsYet => "Aún no hay pasos.";

    /// <inheritdoc />
    public override string MeanLineLabel => "media de Wₜ";

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeros {0} de {1} pasos";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " paso" : " pasos");

    // "125 / 400 trayectorias", "0 / 1 trayectoria": the count of paths with its noun, singular at M = 1.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + (paths == 1 ? " trayectoria" : " trayectorias");

    // The summary's closing sentence while the overlay is on and undefined, after a space; empty otherwise.
    private string GbmUndefinedSentence(Lab08Parameters parameters) =>
        GbmReason(parameters) is { } reason ? $" {reason}" : string.Empty;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
