using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB15's UI strings in Spanish, both tabs (Smile and Paths), written by the recipe with the
/// glossary (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated
/// and the citation kept as published (DEC-445); symbols and numbers stay as in English. The spot
/// chart's y title is "Precio S", as on LAB08's and LAB10's price paths.
/// </summary>
public sealed class Lab15TextEs : Lab15Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Deja que la volatilidad se mueva al azar y observa cómo aparece la sonrisa de volatilidad implícita: cambia la "
        + "correlación, la volatilidad de la volatilidad y la reversión a la media y mira qué hace cada una con la "
        + "sonrisa, su estructura temporal y la superficie completa.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "A finales de la década de 1980 los operadores sabían que a Black–Scholes le faltaba algo. Desde el crac de "
        + "1987, las opciones sobre una misma acción con distintos precios de ejercicio cotizaban a distintas "
        + "volatilidades implícitas - una asimetría que una única volatilidad constante no puede producir. Dejar que la "
        + "volatilidad se moviera al azar era el remedio evidente, pero los modelos anteriores o no tenían un precio en "
        + "forma cerrada o dejaban que la volatilidad se moviera con independencia de la acción, así que no podían "
        + "producir la asimetría.",
        "El artículo de Steven Heston de 1993 dio un modelo de volatilidad estocástica con una fórmula de precio. La "
        + "varianza sigue un proceso de raíz cuadrada con reversión a la media, y sus perturbaciones aleatorias pueden "
        + "estar correlacionadas con las de la acción. Escribió el precio de la call como en Black–Scholes - la acción "
        + "por una probabilidad menos el precio de ejercicio descontado por otra -, halló en forma cerrada las "
        + "funciones características que hay detrás de las dos probabilidades y recuperó cada probabilidad con una "
        + "sola integral numérica. La correlación producía la asimetría; la volatilidad de la varianza, la curvatura "
        + "de la sonrisa.",
        "El artículo aplicó el mismo método a las opciones sobre bonos y sobre divisas, pero su efecto duradero se vio "
        + "en los derivados de renta variable: el modelo de Heston se convirtió en el primer paso habitual más allá de "
        + "Black–Scholes y en la referencia para la calibración. Su función característica es también la razón por la "
        + "que se extendió la valoración por Fourier - el método que Carr y Madan convirtieron en una FFT seis años "
        + "después, en el último laboratorio de este grupo.",
    ];

    /// <inheritdoc />
    public override string TheoryDynamics =>
        "Bajo la medida neutral al riesgo la acción y su varianza se mueven juntas: dS = r S dt + √v S dW^S, "
        + "dv = κ(θ − v) dt + ξ √v dW^v, con correlación ρ entre las dos perturbaciones.";

    /// <inheritdoc />
    public override string TheoryParameters =>
        "v₀ es la varianza de hoy y θ la varianza de largo plazo hacia la que tiende a la velocidad κ; ξ, la "
        + "volatilidad de la volatilidad, fija cuánto se mueve la propia varianza.";

    /// <inheritdoc />
    public override string TheorySkewTitle => "ρ fija la asimetría.";

    /// <inheritdoc />
    public override string TheorySkew =>
        "Con ρ < 0 la varianza sube cuando la acción cae, así que los precios de ejercicio bajos valen más de lo que dice "
        + "Black–Scholes y la sonrisa desciende hacia la derecha. Con ρ > 0 asciende; con ρ = 0 es simétrica.";

    /// <inheritdoc />
    public override string TheoryCurvatureTitle => "ξ fija la curvatura.";

    /// <inheritdoc />
    public override string TheoryCurvature =>
        "Una volatilidad de la volatilidad mayor engorda las dos colas de la distribución de la acción y hace más "
        + "profunda la sonrisa; cuando ξ se acerca a 0 la varianza sigue una trayectoria fija y la sonrisa se aplana en "
        + "el precio de ejercicio, como en Black–Scholes.";

    /// <inheritdoc />
    public override string TheoryTermStructureTitle => "κ y θ fijan la estructura temporal.";

    /// <inheritdoc />
    public override string TheoryTermStructure =>
        "La volatilidad en el dinero empieza cerca de √v₀ y se mueve hacia √θ; con una κ grande llega enseguida, y los "
        + "vencimientos más largos muestran sonrisas más pequeñas porque la varianza tiene tiempo de promediarse.";

    /// <inheritdoc />
    public override string TheoryFellerTitle => "La condición de Feller";

    /// <inheritdoc />
    public override string TheoryFeller =>
        "2κθ ≥ ξ² mantiene la varianza lejos de 0. Los parámetros realistas a menudo la incumplen; el modelo sigue "
        + "valorando, pero la varianza simulada toca 0 (la pestaña Trayectorias).";

    /// <inheritdoc />
    public override string TheoryPricingTitle => "Cómo se calculan los precios.";

    /// <inheritdoc />
    public override string TheoryPricing =>
        "La función característica de ln S_T se conoce en forma cerrada; una integral numérica sobre ella da cada "
        + "precio de la call, e invertir Black–Scholes da la volatilidad implícita. Esa misma función característica es "
        + "la que invierte la FFT de Carr–Madan en LAB12, para toda una serie de precios de ejercicio a la vez.";

    /// <inheritdoc />
    public override string PriceFormulaNote =>
        "P₁, P₂: probabilidades recuperadas de la función característica (Heston 1993)";

    /// <inheritdoc />
    public override string LewisFormulaLead => "Calculado aquí como una sola integral (Lewis):";

    /// <inheritdoc />
    public override IReadOnlyList<string> WhatYouSee { get; } =
    [
        "El gráfico de la sonrisa muestra la volatilidad implícita frente al precio de ejercicio dividido por el spot "
        + "para tres vencimientos: T (continua), T/2 (discontinua) y T/4 (punteada), cada una rotulada en su extremo "
        + "derecho.",
        "La estructura temporal muestra la volatilidad en el dinero desde hoy hasta T, con √θ como línea discontinua.",
        "La superficie muestra la volatilidad implícita según el precio de ejercicio y el vencimiento; una celda rayada "
        + "tiene un precio demasiado pequeño para dar una volatilidad.",
    ];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Opciones call europeas sobre una acción sin dividendos y con un tipo de interés constante; el modelo se "
        + "plantea solo bajo Q.",
        "Una volatilidad implícita requiere un precio con valor temporal que se pueda calcular con precisión: cuando la "
        + "opción fuera del dinero vale menos de 10⁻⁹ veces el precio spot (lejos del dinero a vencimientos cortos), "
        + "es demasiado pequeño para la precisión del cálculo (varianza muy pequeña con una volatilidad de la "
        + "volatilidad grande) o ninguna volatilidad reproduce su precio, la lectura muestra — y la celda de la "
        + "superficie aparece rayada (DEC-533).",
        "Una condición de Feller incumplida no detiene la valoración: la fórmula vale en ambos casos, y ningún "
        + "parámetro se recorta.",
        "Los precios y las volatilidades implícitas no dependen de la semilla.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "equity-skew" => "Asimetría de renta variable",
        "symmetric-smile" => "Sonrisa simétrica",
        "near-black-scholes" => "Casi Black–Scholes",
        "rising-term" => "Estructura temporal creciente",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-flip-skew" => "Invierte la asimetría",
        "try-vol-of-vol" => "Más volatilidad de la volatilidad",
        "try-fast-reversion" => "Reversión a la media rápida",
        "try-falling-term" => "Estructura temporal decreciente",
        "try-black-scholes" => "Vuelta a Black–Scholes",
        "try-variance-hits-zero" => "La varianza llega a cero",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-flip-skew" => "Fija ρ en +0.6: ahora la sonrisa asciende hacia la derecha. ρ fija el signo de la asimetría.",
        "try-vol-of-vol" =>
            "Sube ξ a 1.2: la sonrisa se curva con más fuerza y, con ρ en −0.7, los precios de ejercicio bajos son los "
            + "que más suben.",
        "try-fast-reversion" =>
            "Fija κ en 8: la estructura temporal alcanza √θ casi de inmediato y las sonrisas largas se aplanan.",
        "try-falling-term" =>
            "Empieza en v₀ = 0.09: la volatilidad en el dinero baja de alrededor del 30 % hacia el 20 %.",
        "try-black-scholes" => "Fija ξ en 0.01 y ρ en 0: una sonrisa casi plana al 20 %.",
        "try-variance-hits-zero" =>
            "Fija ξ en 1 y κ en 1: la condición de Feller no se cumple (2κθ = 0.08 < ξ² = 1), las trayectorias "
            + "resaltadas muestran la varianza tocando 0 y la lectura de la proporción sube.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "Precio spot S₀",
        Lab15.RateId => "Tipo de interés r",
        Lab15.InitialVarianceId => "Varianza inicial v₀",
        Lab15.LongRunVarianceId => "Varianza de largo plazo θ",
        Lab15.MeanReversionId => "Reversión a la media κ",
        Lab15.VolOfVolId => "Volatilidad de la volatilidad ξ",
        Lab15.CorrelationId => "Correlación ρ",
        Lab15.MaturityId => "Vencimiento máximo T",
        Lab15.TabId => "Pestaña",
        Lab15.CheckMoneynessId => "Precio de ejercicio de control K/S₀",
        Lab15.PathsId => "Trayectorias de Monte Carlo",
        Lab15.StepsId => "Pasos por año",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab15.SpotId => "S₀",
        Lab15.RateId => "r",
        Lab15.InitialVarianceId => "v₀",
        Lab15.LongRunVarianceId => "θ",
        Lab15.MeanReversionId => "κ",
        Lab15.VolOfVolId => "ξ",
        Lab15.CorrelationId => "ρ",
        Lab15.MaturityId => "T",
        Lab15.CheckMoneynessId => "K/S₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ApproximateVolatility(double variance) => $"≈ {RootPercent(variance)} % de vol.";

    /// <inheritdoc />
    public override string AtmVolatility => "Volatilidad implícita en el dinero (T)";

    /// <inheritdoc />
    public override string Skew => "Asimetría en T: IV(0.9 S₀) − IV(1.1 S₀)";

    /// <inheritdoc />
    public override string SkewUnit => "p. p.";

    /// <inheritdoc />
    public override string FellerComparisonTemplate => "2κθ = {0} frente a ξ² = {1}";

    /// <inheritdoc />
    public override string FellerComparison(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return string.Format(CultureInfo.InvariantCulture, FellerComparisonTemplate, left, right);
    }

    /// <inheritdoc />
    public override string FellerHolds => "Se cumple la condición de Feller";

    /// <inheritdoc />
    public override string FellerViolated => "Condición de Feller incumplida: la varianza puede llegar a 0";

    /// <inheritdoc />
    public override string NoImpliedVolatilityReason => "No hay volatilidad implícita para este precio.";

    /// <inheritdoc />
    public override string NoData => "No hay volatilidad implícita para estos parámetros.";

    /// <inheritdoc />
    public override string NeedsOnePath => "Requiere al menos 1 trayectoria.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Requiere al menos 2 trayectorias.";

    /// <inheritdoc />
    public override string PayoffsNoSpread =>
        "Los pagos descontados no tienen dispersión: todas las trayectorias pagan lo mismo.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoImpliedVolatility => NoImpliedVolatilityReason,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string SharedModelLine(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "Precios de calls europeas · modelo de Heston bajo Q, sin dividendos · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(parameters.Rate)} % · "
            + $"v₀ = {Plain(parameters.InitialVariance)} · θ = {Plain(parameters.LongRunVariance)} · "
            + $"κ = {Plain(parameters.MeanReversion)} · ξ = {Plain(parameters.VolOfVol)} · "
            + $"ρ = {Plain(parameters.Correlation)} · "
            + $"T = {Plain(parameters.Maturity)} {Years(parameters.Maturity)}";
    }

    /// <inheritdoc />
    public override string StrikeAxisX => "Precio de ejercicio / spot (K/S₀)";

    /// <inheritdoc />
    public override string VolatilityAxisY => "Volatilidad implícita";

    /// <inheritdoc />
    public override string MaturityAxis => "Vencimiento T (años)";

    /// <inheritdoc />
    public override string TermHeading => "Volatilidad en el dinero por vencimiento";

    /// <inheritdoc />
    public override string SurfaceHeading => "Superficie de volatilidad implícita";

    /// <inheritdoc />
    public override string AtmLabel => "en el dinero";

    /// <inheritdoc />
    public override string MaturityLabelTemplate => "T = {0}";

    /// <inheritdoc />
    public override string MaturityLabel(double maturity) =>
        string.Format(CultureInfo.InvariantCulture, MaturityLabelTemplate, Plain(maturity));

    /// <inheritdoc />
    public override string RootThetaLabel => "√θ a largo plazo";

    /// <inheritdoc />
    public override string RootV0Label => "√v₀";

    /// <inheritdoc />
    public override string UndefinedCaptionTemplate => "{0} celdas sin volatilidad implícita";

    /// <inheritdoc />
    public override string UndefinedCaptionOne => "1 celda sin volatilidad implícita";

    /// <inheritdoc />
    public override string? UndefinedCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => UndefinedCaptionOne,
            _ => string.Format(CultureInfo.InvariantCulture, UndefinedCaptionTemplate, NumberFormat.Prose.Integer(count)),
        };
    }

    /// <inheritdoc />
    public override string SurfaceHeldTagWide => "La superficie se actualiza al soltar";

    /// <inheritdoc />
    public override string SmileHeldTagWide => "La sonrisa se actualiza al soltar";

    /// <inheritdoc />
    public override string TermHeldTagWide => "La estructura temporal se actualiza al soltar";

    /// <inheritdoc />
    public override string HeldTagNarrow => "Se actualiza al soltar";

    /// <inheritdoc />
    public override string StageChartLabel => "Volatilidad implícita frente al precio de ejercicio para tres vencimientos";

    /// <inheritdoc />
    public override string TermChartLabel => "Volatilidad implícita en el dinero frente al vencimiento";

    /// <inheritdoc />
    public override string SurfaceChartLabel =>
        "Mapa de calor de la volatilidad implícita según el precio de ejercicio y el vencimiento";

    /// <inheritdoc />
    public override string CanvasLabel => "Sonrisa, estructura temporal y superficie de volatilidad implícita";

    /// <inheritdoc />
    public override string Summary(Lab15Parameters parameters, long undefinedCells)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        var maturity = Plain(parameters.Maturity);
        return "Volatilidad implícita frente al precio de ejercicio / spot de 0.7 a 1.4 en el modelo de Heston (neutral al "
            + $"riesgo, Q) con S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, "
            + $"v₀ = {Plain(parameters.InitialVariance)}, θ = {Plain(parameters.LongRunVariance)}, "
            + $"κ = {Plain(parameters.MeanReversion)}, ξ = {Plain(parameters.VolOfVol)} y ρ = {Plain(parameters.Correlation)}, "
            + $"a los vencimientos T = {maturity}, {Plain(Fraction(parameters.Maturity, 2))} y "
            + $"{Plain(Fraction(parameters.Maturity, 4))}. A la izquierda, la volatilidad en el dinero por vencimiento hasta "
            + $"T = {maturity}, que empieza en √v₀ = {RootPercent(parameters.InitialVariance)} % y se mueve hacia "
            + $"√θ = {RootPercent(parameters.LongRunVariance)} % a largo plazo. A la derecha, la superficie de volatilidad "
            + $"implícita según el precio de ejercicio y el vencimiento; {NumberFormat.Prose.Integer(undefinedCells)} de "
            + $"{NumberFormat.Prose.Integer(SurfaceCellCount)} celdas no tienen volatilidad implícita.";
    }

    /// <inheritdoc />
    public override string Announcement(
        double maturity, string? atmVolatility, string? skew, bool fellerHolds, long undefinedCells)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(undefinedCells);
        return $"En T = {Plain(maturity)}, volatilidad implícita en el dinero {atmVolatility ?? NoImpliedVolatilityReason}, "
            + $"asimetría {skew ?? NoImpliedVolatilityReason}. {FellerLine(fellerHolds)}. "
            + $"{NumberFormat.Prose.Integer(undefinedCells)} de {NumberFormat.Prose.Integer(SurfaceCellCount)} celdas no "
            + "tienen volatilidad implícita.";
    }

    /// <inheritdoc />
    public override string LegendSmileGroup => "Sonrisa";

    /// <inheritdoc />
    public override string LegendSmileSolidTemplate => "T = {0} (continua)";

    /// <inheritdoc />
    public override string LegendSmileDashedTemplate => "T = {0} (discontinua)";

    /// <inheritdoc />
    public override string LegendSmileDottedTemplate => "T = {0} (punteada)";

    /// <inheritdoc />
    public override IReadOnlyList<string> LegendSmiles(double maturity) =>
    [
        string.Format(CultureInfo.InvariantCulture, LegendSmileSolidTemplate, Plain(maturity)),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDashedTemplate, Plain(Fraction(maturity, 2))),
        string.Format(CultureInfo.InvariantCulture, LegendSmileDottedTemplate, Plain(Fraction(maturity, 4))),
    ];

    /// <inheritdoc />
    public override string LegendAtTheMoney => "En el dinero (línea discontinua)";

    /// <inheritdoc />
    public override string LegendSkewPoints => "Puntos de la asimetría en 0.9 y 1.1 (puntos)";

    /// <inheritdoc />
    public override string LegendTermGroup => "Estructura temporal";

    /// <inheritdoc />
    public override string LegendTermLine => "Volatilidad en el dinero (línea)";

    /// <inheritdoc />
    public override string LegendRootTheta => "√θ a largo plazo (línea discontinua)";

    /// <inheritdoc />
    public override string LegendRootV0 => "√v₀ (punto)";

    /// <inheritdoc />
    public override string LegendSurfaceGroup => "Superficie";

    /// <inheritdoc />
    public override string LegendColourScale => "Escala de colores";

    /// <inheritdoc />
    public override string LegendNoImpliedVolatility => "Sin volatilidad implícita (rayada)";

    /// <inheritdoc />
    public override string SmileTab => "Sonrisa";

    /// <inheritdoc />
    public override string PathsTab => "Trayectorias";

    /// <inheritdoc />
    public override string TabLabel(Lab15Tab tab) => tab switch
    {
        Lab15Tab.Smile => SmileTab,
        Lab15Tab.Paths => PathsTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override IReadOnlyList<string> PathsWhatYouSee { get; } =
    [
        "El gráfico superior muestra las primeras 50 trayectorias simuladas de la acción bajo la medida neutral al "
        + "riesgo; una trayectoria dibujada en el color de resaltado tuvo una varianza que llegó a 0 en algún momento.",
        "El gráfico central muestra la varianza de esas mismas trayectorias, atraída hacia θ (discontinua). La varianza "
        + "nunca se dibuja por debajo de 0: la simulación usa solo su parte positiva. Incluso cuando se cumple la "
        + "condición de Feller unas pocas trayectorias pueden tocar 0: el proceso exacto no lo haría, pero un paso de "
        + "tiempo puede pasarse de largo. La proporción de trayectorias que llegan a 0 depende de los pasos por año y "
        + "disminuye a medida que aumentan.",
        "El gráfico inferior compara la distribución de ln S_T sobre todas las trayectorias con la curva normal que "
        + "daría Black–Scholes con la volatilidad implícita en el dinero. Con ρ < 0 la cola izquierda es más pesada; "
        + "con una ξ grande lo son las dos.",
        "La comprobación valora una call en K por simulación y en forma semicerrada. El error de la simulación "
        + "disminuye como 1/√trayectorias; la forma semicerrada no depende de la semilla.",
    ];

    /// <inheritdoc />
    public override string CheckStrikeTemplate => "K = {0}";

    /// <inheritdoc />
    public override string CheckStrikePrice(double strike) =>
        string.Format(CultureInfo.InvariantCulture, CheckStrikeTemplate, Plain(strike));

    /// <inheritdoc />
    public override string? StepsRungName(int stepsPerYear) => stepsPerYear switch
    {
        12 => "12 · mensual",
        52 => "52 · semanal",
        126 => "126 · cada 2 días",
        252 => "252 · diario",
        504 => "504 · dos veces al día",
        _ => null,
    };

    /// <inheritdoc />
    public override string PathsWorkWarning(long paths, long stepCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(stepCount);
        return $"{NumberFormat.Prose.WorkTotal(paths)} {(paths == 1 ? "trayectoria" : "trayectorias")} × "
            + $"{NumberFormat.Prose.WorkTotal(stepCount)} {(stepCount == 1 ? "paso" : "pasos")} = "
            + $"{NumberFormat.Prose.WorkTotal(paths * stepCount)} pasos de trayectoria";
    }

    /// <inheritdoc />
    public override string PathsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " trayectoria" : " trayectorias");

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} trayectorias";

    /// <inheritdoc />
    public override string MonteCarloPrice => "Precio de Monte Carlo en K";

    /// <inheritdoc />
    public override string PlusMinusStandardError => "± SE";

    /// <inheritdoc />
    public override string SemiClosedPrice => "Precio en forma semicerrada en K";

    /// <inheritdoc />
    public override string ErrorInStandardErrors => "Error en errores estándar";

    /// <inheritdoc />
    public override string ZeroShare => "Trayectorias cuya varianza llegó a 0";

    /// <inheritdoc />
    public override string QuadratureBoundTemplate => "Error de cuadratura como máximo {0}";

    /// <inheritdoc />
    public override string QuadratureBound(string bound)
    {
        ArgumentNullException.ThrowIfNull(bound);
        return string.Format(CultureInfo.InvariantCulture, QuadratureBoundTemplate, bound);
    }

    /// <inheritdoc />
    public override string MonteCarloPriceTooltip =>
        "Pago descontado medio de una call en K sobre las trayectorias hasta ahora, ± un error estándar.";

    /// <inheritdoc />
    public override string SemiClosedPriceTooltip =>
        "Precio de Heston de la misma call, calculado como una sola integral; no depende de la semilla.";

    /// <inheritdoc />
    public override string ErrorInStandardErrorsTooltip =>
        "|Monte Carlo − forma semicerrada| dividido por el error estándar; normalmente menor que 2.";

    /// <inheritdoc />
    public override string ZeroShareTooltip =>
        "Proporción de las trayectorias hasta ahora cuya varianza simulada fue igual o menor que 0 en algún paso de tiempo.";

    /// <inheritdoc />
    public override string TimeAxisX => "Tiempo t (años)";

    /// <inheritdoc />
    public override string SpotAxisY => "Precio S";

    /// <inheritdoc />
    public override string VarianceHeading => "Varianza v bajo Q";

    /// <inheritdoc />
    public override string VarianceAxisY => "Varianza v";

    /// <inheritdoc />
    public override string ThetaLabel => "θ a largo plazo";

    /// <inheritdoc />
    public override string TerminalHeading => "ln S_T frente a Black–Scholes";

    /// <inheritdoc />
    public override string TerminalAxisX => "ln S_T";

    /// <inheritdoc />
    public override string StrikeLabel => "K";

    /// <inheritdoc />
    public override string StrikeBelowLabel => "◂ K";

    /// <inheritdoc />
    public override string StrikeAboveLabel => "K ▸";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) =>
        string.Format(CultureInfo.InvariantCulture, BelowTemplate, NumberFormat.Prose.Integer(below));

    /// <inheritdoc />
    public override string AboveTemplate => "{0} por encima ▸";

    /// <inheritdoc />
    public override string Above(long above) =>
        string.Format(CultureInfo.InvariantCulture, AboveTemplate, NumberFormat.Prose.Integer(above));

    /// <inheritdoc />
    public override string PathsChartLabel =>
        "Trayectorias simuladas de la acción a lo largo del tiempo, las primeras 50, con las trayectorias cuya varianza "
        + "llegó a 0 resaltadas";

    /// <inheritdoc />
    public override string VarianceChartLabel =>
        "Varianza de esas mismas trayectorias a lo largo del tiempo, con el nivel de largo plazo θ";

    /// <inheritdoc />
    public override string TerminalChartLabel =>
        "Distribución de ln S_T sobre todas las trayectorias frente a la curva normal de Black–Scholes con la volatilidad "
        + "implícita en el dinero, con el precio de ejercicio de control K";

    /// <inheritdoc />
    public override string PathsCanvasLabel =>
        "Trayectorias de la acción en el modelo de Heston, su varianza y la distribución de ln S_T";

    /// <inheritdoc />
    public override string PathsSummary(Lab15Parameters parameters, Lab15Snapshot snapshot, long drawnZeroCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnZeroCount);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var k = paths.Prefix;
        var model = ModelList(parameters);
        var theta = Plain(parameters.LongRunVariance);
        var strike = Plain(CheckStrike(parameters));
        var semiClosed = NumberFormat.Prose.Real(paths.CheckPrice);
        if (k < 1)
        {
            return $"Aún no hay trayectorias de {NumberFormat.Prose.Integer(parameters.Paths)}, en el modelo de Heston "
                + $"(neutral al riesgo, Q) con {model}. Dibujado: la línea de largo plazo θ = {theta}, la curva normal de "
                + $"Black–Scholes y el precio de ejercicio de control K = {strike}; el precio en forma semicerrada en K es "
                + $"{semiClosed}.";
        }

        var zero = (long)Math.Round(paths.ZeroVarianceShare.Value * k);
        var below = paths.LogTerminal.Below;
        var above = paths.LogTerminal.Above;
        var volatility = (paths.ReferenceVolatility.Value * 100).ToString("0.0", CultureInfo.InvariantCulture);
        return $"{NumberFormat.Prose.Progress(k, parameters.Paths)} "
            + $"{(k == 1 ? "trayectoria simulada" : "trayectorias simuladas")} de la acción en el modelo de Heston "
            + $"(neutral al riesgo, Q) con {model}"
            + (k > Lab15.DrawnPathCount ? $"; se dibujan las primeras {Lab15.DrawnPathCount}" : string.Empty)
            + ". "
            + (k == 1
                ? $"En {NumberFormat.Prose.Integer(zero)} de 1 trayectoria la varianza llegó a 0"
                : $"En {NumberFormat.Prose.Integer(zero)} de {NumberFormat.Prose.Integer(k)} trayectorias la varianza llegó a 0")
            + (drawnZeroCount > 0
                ? $", {NumberFormat.Prose.Integer(drawnZeroCount)} de las dibujadas {(drawnZeroCount == 1 ? "resaltada" : "resaltadas")}"
                : string.Empty)
            + $". Abajo, la varianza de las trayectorias dibujadas frente a θ = {theta} a largo plazo, y la distribución de "
            + "ln S_T sobre todas las trayectorias frente a la curva normal de Black–Scholes con la volatilidad implícita "
            + $"en el dinero del {volatility} %"
            + (below + above > 0
                ? $"; {NumberFormat.Prose.Integer(below)} {(below == 1 ? "trayectoria queda" : "trayectorias quedan")} por "
                    + $"debajo y {NumberFormat.Prose.Integer(above)} por encima de su intervalo"
                : string.Empty)
            + $". En K = {strike} el precio de Monte Carlo es {NumberFormat.Estimate(paths.CheckEstimate)} con error "
            + $"estándar {NumberFormat.Estimate(paths.CheckStandardError)}, frente al precio en forma semicerrada {semiClosed}.";
    }

    /// <inheritdoc />
    public override string PathsAboveLevelSummary(Lab15Parameters parameters, Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var steps = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
        return "Demasiados pasos de trayectoria para calcularlos de antemano: "
            + $"{NumberFormat.Prose.Integer(parameters.Paths)} trayectorias de {NumberFormat.Prose.Integer(steps)} pasos se "
            + "calculan en tu navegador. Mientras tanto se muestran: la línea de largo plazo "
            + $"θ = {Plain(parameters.LongRunVariance)}, la curva normal de Black–Scholes con la volatilidad implícita en el "
            + $"dinero, el precio de ejercicio de control K = {Plain(CheckStrike(parameters))} y su precio en forma "
            + $"semicerrada {NumberFormat.Prose.Real(theory.CheckPrice)}.";
    }

    /// <inheritdoc />
    public override string PathsAnnouncement(Lab15Snapshot snapshot, Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var paths = snapshot.Paths ?? throw new ArgumentException("The snapshot has no Paths values.", nameof(snapshot));
        var share = paths.ZeroVarianceShare.IsDefined
            ? NumberFormat.RealSpoken(paths.ZeroVarianceShare.Value * 100, Powers)
            : NumberFormat.Undefined;
        var error = paths.CheckErrorInStandardErrors.IsDefined
            ? $" Error de {NumberFormat.EstimateSpoken(paths.CheckErrorInStandardErrors, Powers)} errores estándar."
            : string.Empty;
        return $"{NumberFormat.Prose.Progress(paths.Progress, parameters.Paths)} trayectorias. Precio de Monte Carlo en "
            + $"K = {Plain(CheckStrike(parameters))} {NumberFormat.EstimateSpoken(paths.CheckEstimate, Powers)}, error "
            + $"estándar {NumberFormat.EstimateSpoken(paths.CheckStandardError, Powers)}. Precio en forma semicerrada "
            + $"{NumberFormat.RealSpoken(paths.CheckPrice, Powers)}.{error} La varianza llegó a 0 en el {share} % de las "
            + $"trayectorias. {FellerLine(snapshot.Theory.FellerHolds)}.";
    }

    /// <inheritdoc />
    public override string LegendSpotGroup => "Trayectorias de la acción";

    /// <inheritdoc />
    public override string LegendSimulatedPaths => "Trayectorias simuladas (primeras 50)";

    /// <inheritdoc />
    public override string LegendVarianceReachedZero => "La varianza llegó a 0";

    /// <inheritdoc />
    public override string LegendVarianceGroup => VarianceHeading;

    /// <inheritdoc />
    public override string LegendVariancePaths => "Varianza de las trayectorias dibujadas (líneas)";

    /// <inheritdoc />
    public override string LegendTheta => "θ a largo plazo (línea discontinua)";

    /// <inheritdoc />
    public override string LegendTerminalGroup => TerminalHeading;

    /// <inheritdoc />
    public override string LegendTerminalBars => "Trayectorias en cada ln S_T (barras rellenas)";

    /// <inheritdoc />
    public override string LegendBlackScholesDensity =>
        "Black–Scholes con la volatilidad implícita en el dinero (discontinua)";

    /// <inheritdoc />
    public override string LegendCheckStrike => "Precio de ejercicio de control K (línea vertical)";

    // The model in the Paths summaries: "S₀ = {s0}, r = {r} %, v₀ = {v0}, θ = {theta}, κ = {kappa},
    // ξ = {xi} y ρ = {rho}, durante T = {T} años con {steps} pasos por año".
    private static string ModelList(Lab15Parameters parameters) =>
        $"S₀ = {Plain(parameters.Spot)}, r = {Percent(parameters.Rate)} %, v₀ = {Plain(parameters.InitialVariance)}, "
        + $"θ = {Plain(parameters.LongRunVariance)}, κ = {Plain(parameters.MeanReversion)}, ξ = {Plain(parameters.VolOfVol)} "
        + $"y ρ = {Plain(parameters.Correlation)}, durante T = {Plain(parameters.Maturity)} {Years(parameters.Maturity)} con "
        + $"{NumberFormat.Prose.Integer(parameters.StepsPerYear)} {(parameters.StepsPerYear == 1 ? "paso" : "pasos")} por año";

    // "año" for exactly one year, else "años".
    private static string Years(double maturity) => maturity == 1 ? "año" : "años";

    // √v · 100 with one decimal: the approximate volatility of a variance, in percent.
    private static string RootPercent(double variance) =>
        (Math.Sqrt(variance) * 100).ToString("0.0", CultureInfo.InvariantCulture);

    // A rate stored as a fraction, shown in percent as its control shows it.
    private static string Percent(double fraction) =>
        Plain(Lab15Controls.Spec(Lab15.RateId).ToDisplay(fraction));

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
