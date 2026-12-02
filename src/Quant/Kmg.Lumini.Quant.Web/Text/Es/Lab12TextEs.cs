using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB12's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab12TextEs : Lab12Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Valora toda una serie de opciones call con una sola transformada rápida de Fourier, compárala con la fórmula "
        + "de Black–Scholes y con Monte Carlo, y observa cómo la malla, el amortiguamiento y la cuadratura determinan "
        + "su precisión.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "En la década de 1990 muchos modelos habían ido más allá de Black–Scholes: la volatilidad estocástica de "
        + "Steven Heston, de 1993, el proceso varianza gamma de Dilip Madan y sus coautores, los modelos con saltos. "
        + "La mayoría no tenía un precio de opción en forma cerrada, pero para cada uno se conocía exactamente la "
        + "función característica del logaritmo del precio - la transformada de Fourier de su distribución -. Heston "
        + "había valorado opciones con integrales de Fourier numéricas, una para cada precio de ejercicio, lo que "
        + "resulta lento cuando un modelo se calibra con cientos de cotizaciones.",
        "Peter Carr y Dilip Madan, en el Journal of Computational Finance en 1999, valoraron de una sola vez toda una "
        + "serie de precios de ejercicio. El precio de una call, escrito como función del logaritmo del precio de "
        + "ejercicio k, no tiende a cero cuando el precio de ejercicio disminuye, así que lo multiplicaron por un "
        + "factor de amortiguamiento e^{ak}; el precio amortiguado tiene una transformada de Fourier en forma "
        + "cerrada, y una sola transformada rápida de Fourier de longitud N - el algoritmo de Cooley y Tukey de "
        + "1965 - la convierte de nuevo en precios para N precios de ejercicio en unos N log N pasos.",
        "El método convirtió la valoración por Fourier en una herramienta habitual para calibrar estos modelos con "
        + "precios de mercado, y trabajos posteriores lo refinaron, entre ellos el método COS de Fang Fang y "
        + "Cornelis Oosterlee en 2008. Sus elecciones siguen importando: el amortiguamiento a debe mantener finita "
        + "la transformada, y la malla liga el espaciado de los precios de ejercicio al de la integral, de modo que "
        + "afinar uno hace más grueso el otro. El laboratorio aplica el método bajo Black–Scholes, donde se conoce el "
        + "precio exacto, para que su error se vea cambiar al variar N y el amortiguamiento a.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "El gráfico grande valora opciones call europeas en un rango de precios de ejercicio de tres maneras bajo el "
        + "mismo modelo: la fórmula de Black–Scholes (discontinua), la malla de precios de ejercicio de la FFT "
        + "(puntos) y Monte Carlo en siete precios de ejercicio (rombos con barras del 95 %). Debajo, el error de cada "
        + "método frente a la fórmula en escala logarítmica, y la función que la FFT integra para un precio de "
        + "ejercicio, con el punto en que la malla la trunca.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Bajo la medida neutral al riesgo Q, el precio de la call es una esperanza descontada. Carr y Madan lo "
        + "escriben como una integral sobre las frecuencias v de la función característica φ, amortiguada por a > 0 "
        + "para que la integral exista, y evalúan esa integral en una malla uniforme de N frecuencias v_j = jη. La "
        + "FFT calcula la suma para N logaritmos de precios de ejercicio a la vez, separados λ = 2π/(Nη): un paso de "
        + "frecuencia más fino separa más los precios de ejercicio, mientras que un N mayor reduce su espaciado y a "
        + "la vez extiende más la integral.";

    /// <inheritdoc />
    public override string TheoryMomentCondition =>
        "El amortiguamiento requiere a > 0 y E_Q[S_T^{a+1}] < ∞: el precio amortiguado debe seguir siendo integrable. "
        + "Bajo el movimiento browniano geométrico todos los momentos son finitos, así que sirve cualquier a > 0; en "
        + "modelos con colas pesadas la condición acota a.";

    /// <inheritdoc />
    public override string TheoryAccuracy =>
        "Cuatro factores determinan el error. El paso de frecuencia η: si es demasiado grueso, el integrando se "
        + "muestrea en puntos demasiado separados. El truncamiento Nη: si es demasiado pequeño, la integral se corta antes de "
        + "que el integrando haya decaído. El amortiguamiento a: si es demasiado pequeño, el integrando tiene un pico "
        + "alto y estrecho en v = 0 que la malla muestrea mal; si es demasiado grande, el factor e^{−ak} amplifica el "
        + "redondeo. La regla de cuadratura: como el integrando es suave y simétrico respecto a v = 0, la simple regla "
        + "del trapecio ya es muy precisa aquí, y la regla de Simpson no es mejor. Entre los precios de ejercicio de "
        + "la malla el precio se interpola, lo que añade su propio error.";

    /// <inheritdoc />
    public override string TheoryOneMethod =>
        "La FFT es una forma de calcular precios para un modelo dado, no un modelo distinto: al refinar su malla, sus "
        + "precios convergen a la fórmula de Black–Scholes, y los precios de Monte Carlo también convergen, con un "
        + "error que decrece como 1/√(número de trayectorias).";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMomentCondition, TheoryAccuracy, TheoryOneMethod];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Los tiempos se miden en este navegador y en este dispositivo; varían de una ejecución a otra y no prometen "
            + "ninguna ventaja de velocidad.",
        "Se dibujan como máximo 241 precios de ejercicio de la malla; las lecturas de error usan todos los precios de "
            + "ejercicio de la malla dentro de la ventana.",
        "Los errores menores que 10⁻¹² se muestran como < 10⁻¹² y se dibujan en el suelo del gráfico: a ese tamaño "
            + "son redondeo, no error del método.",
        "Monte Carlo es la única parte que depende de la semilla.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "standard" => "Estándar (σ = 20 %, T = 1)",
        "short-dated" => "Vencimiento corto (T = 0.05)",
        "long-dated" => "Vencimiento largo (T = 3)",
        "high-volatility" => "Volatilidad alta (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-coarse-grid" => "Muy pocos precios de ejercicio",
        "try-coarse-frequency" => "Un paso de frecuencia demasiado grueso",
        "try-weak-damping" => "Amortiguamiento insuficiente",
        "try-trapezoid" => "Aquí gana la regla más simple",
        "try-linear" => "Interpolación lineal",
        "try-few-paths" => "Pocas trayectorias de Monte Carlo",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-coarse-grid" =>
            "Con N = 64 los precios de ejercicio de la malla quedan separados unos 50 cerca del dinero: los precios en "
            + "los nodos siguen siendo próximos, pero los precios interpolados entre ellos se desvían alrededor de 1.",
        "try-coarse-frequency" =>
            "Con η = 1 el integrando se muestrea en puntos demasiado separados: el precio de cada nodo se desvía alrededor de "
            + "0.3. Observa los puntos sobre el integrando.",
        "try-weak-damping" =>
            "Con a = 0.1 el integrando amortiguado tiene un pico alto y estrecho en v = 0 que la malla de frecuencias "
            + "no puede seguir, y los errores en los nodos crecen hasta alrededor de 1.",
        "try-trapezoid" =>
            "Cambia a la regla del trapecio: los errores en los nodos bajan de unos 2 × 10⁻⁷ a menos de 10⁻¹². Los "
            + "pesos de Simpson mezclan una suma sobre una de cada dos frecuencias, que muestrea el integrando con el "
            + "doble de separación.",
        "try-linear" =>
            "Los precios en los nodos no cambian, pero las rectas entre ellos se apartan de la curva hasta unos "
            + "7 × 10⁻⁴.",
        "try-few-paths" =>
            "Con 1" + Nbsp + "000 trayectorias las barras de Monte Carlo son unas siete veces más anchas que con "
            + "50" + Nbsp + "000.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "Precio spot S₀",
        Lab12.RateId => "Tipo de interés r (%)",
        Lab12.VolatilityId => "Volatilidad σ (%)",
        Lab12.MaturityId => "Vencimiento T (años)",
        Lab12.GridExponentId => "Tamaño de la malla N",
        Lab12.FrequencyStepId => "Paso de frecuencia η",
        Lab12.DampingId => "Amortiguamiento a",
        Lab12.QuadratureId => "Cuadratura",
        Lab12.InterpolationId => "Interpolación",
        Lab12.PathsId => "Trayectorias de Monte Carlo",
        Lab12.IntegrandStrikeId => "Precio de ejercicio del integrando K* (× S₀)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab12.SpotId => "S₀",
        Lab12.RateId => "r",
        Lab12.VolatilityId => "σ",
        Lab12.MaturityId => "T",
        Lab12.GridExponentId => "N",
        Lab12.FrequencyStepId => "η",
        Lab12.DampingId => "a",
        Lab12.IntegrandStrikeId => "K*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string QuadratureLabel(Lab12Quadrature quadrature) => quadrature switch
    {
        Lab12Quadrature.Simpson => "Simpson",
        Lab12Quadrature.Trapezoid => "Trapecio",
        _ => throw Unknown(nameof(quadrature), quadrature),
    };

    /// <inheritdoc />
    public override string InterpolationLabel(Lab12Interpolation interpolation) => interpolation switch
    {
        Lab12Interpolation.Cubic => "Cúbica",
        Lab12Interpolation.Linear => "Lineal",
        _ => throw Unknown(nameof(interpolation), interpolation),
    };

    /// <inheritdoc />
    public override string IntegrandStrikePrice(double strike) => "= " + Plain(strike);

    /// <inheritdoc />
    public override string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"{NumberFormat.Prose.WorkTotal(paths)} {(paths == 1 ? "trayectoria" : "trayectorias")} de Monte Carlo";
    }

    /// <inheritdoc />
    public override string GridWarning(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return $"N = {NumberFormat.Prose.Integer(gridSize)} {(gridSize == 1 ? "punto" : "puntos")} de la malla";
    }

    /// <inheritdoc />
    public override string GridSizeMessage =>
        $"N debe ser una potencia de dos entre {Plain(Lab12Controls.GridSizeLadder[0])} y "
        + $"{Plain(Lab12Controls.GridSizeLadder[^1])}.";

    /// <inheritdoc />
    public override string MaxNodeError => "Error máx. en los nodos de la malla";

    /// <inheritdoc />
    public override string MaxNodeErrorStrikes(long strikes) =>
        $"{NumberFormat.Integer(strikes)} {Strikes(strikes)} en 0.7–1.4 × S₀";

    /// <inheritdoc />
    public override string MaxNodeErrorTooltip =>
        "Mayor |FFT − fórmula| sobre los precios de ejercicio de la malla en la ventana de precisión.";

    /// <inheritdoc />
    public override string MaxInterpolatedError => "Error máx. tras interpolar";

    /// <inheritdoc />
    public override string MaxInterpolatedErrorTooltip =>
        "Mayor |FFT interpolada − fórmula| sobre 141 precios de ejercicio de la ventana.";

    /// <inheritdoc />
    public override string AtKStarTemplate => "En K* = {0}";

    /// <inheritdoc />
    public override string AtKStar(double strike) =>
        string.Format(CultureInfo.InvariantCulture, AtKStarTemplate, Plain(strike));

    /// <inheritdoc />
    public override string Formula => "Fórmula";

    /// <inheritdoc />
    public override string FftInterpolated => "FFT (interpolada)";

    /// <inheritdoc />
    public override string Difference => "Diferencia";

    /// <inheritdoc />
    public override string MonteCarloAtMoney => "Monte Carlo en K = S₀";

    /// <inheritdoc />
    public override string MonteCarloValue(string price, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(price);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"{price} ± {halfWidth}";
    }

    /// <inheritdoc />
    public override string MonteCarloAtMoneyTooltip =>
        "Media del pago descontado sobre todas las trayectorias, con una semiamplitud del 95 %.";

    /// <inheritdoc />
    public override string FormulaPerStrike => "Fórmula, por precio de ejercicio";

    /// <inheritdoc />
    public override string FftWholeStripTemplate => "FFT, serie completa ({0} precios de ejercicio)";

    /// <inheritdoc />
    public override string FftWholeStrip(long gridSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gridSize);
        return string.Format(CultureInfo.InvariantCulture, FftWholeStripTemplate, NumberFormat.Integer(gridSize));
    }

    /// <inheritdoc />
    public override string FftPerStrike => "FFT, por precio de ejercicio";

    /// <inheritdoc />
    public override string MonteCarloPerStrike => "Monte Carlo, por precio de ejercicio";

    /// <inheritdoc />
    public override string MonteCarloPerStrikeTooltip =>
        "Tiempo de generar las trayectorias y promediar los pagos en siete precios de ejercicio, dividido entre "
        + "siete; medido en este dispositivo.";

    /// <inheritdoc />
    public override string TimingsNote => "Medido en este dispositivo; no se garantiza ninguna ventaja de velocidad.";

    /// <inheritdoc />
    public override string Nanoseconds => "ns";

    /// <inheritdoc />
    public override string Microseconds => "µs";

    /// <inheritdoc />
    public override string Milliseconds => "ms";

    /// <inheritdoc />
    public override string Seconds => "s";

    /// <inheritdoc />
    public override string NanosecondsSpoken => "nanosegundos";

    /// <inheritdoc />
    public override string MicrosecondsSpoken => "microsegundos";

    /// <inheritdoc />
    public override string MillisecondsSpoken => "milisegundos";

    /// <inheritdoc />
    public override string SecondsSpoken => "segundos";

    /// <inheritdoc />
    public override string TimingValue(double nanoseconds)
    {
        var (number, unit, _) = ScaledTiming(nanoseconds);
        return number + " " + unit;
    }

    /// <inheritdoc />
    public override string TimingValueSpoken(double nanoseconds)
    {
        var (number, _, spoken) = ScaledTiming(nanoseconds);
        return number + " " + spoken;
    }

    /// <inheritdoc />
    public override string NeedsOnePath => "Necesita al menos 1 trayectoria.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Necesita al menos 2 trayectorias.";

    /// <inheritdoc />
    public override string NonFiniteGridPriceReason => "Un precio de la malla cerca de este precio de ejercicio no es finito.";

    /// <inheritdoc />
    public override string TimingSettleReason => "Se mide cuando la vista se estabiliza.";

    /// <inheritdoc />
    public override string TimingBrowserReason => "Se mide en tu navegador.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NonFiniteGridPrice => NonFiniteGridPriceReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string GridFactGridSize => "Tamaño de la malla N";

    /// <inheritdoc />
    public override string GridFactFrequencyStep => "Paso de frecuencia η";

    /// <inheritdoc />
    public override string GridFactStrikeSpacing => "Espaciado de precios de ejercicio λ = Δk";

    /// <inheritdoc />
    public override string GridFactStrikeSpacingNote => "en logaritmo del precio de ejercicio";

    /// <inheritdoc />
    public override string GridFactStrikeGap => "Separación de precios de ejercicio en el dinero";

    /// <inheritdoc />
    public override string GridFactStrikeRange => "Rango de precios de ejercicio";

    /// <inheritdoc />
    public override string StrikeRange(string low, string high)
    {
        ArgumentNullException.ThrowIfNull(low);
        ArgumentNullException.ThrowIfNull(high);
        return $"de {low} a {high}";
    }

    /// <inheritdoc />
    public override string GridFactTruncation => "Truncamiento Nη";

    /// <inheritdoc />
    public override string GridFactWindowStrikes => "Precios de ejercicio de la malla en 0.5–2 × S₀";

    /// <inheritdoc />
    public override string GridFactQuadrature => "Cuadratura";

    /// <inheritdoc />
    public override string GridFactInterpolation => "Interpolación";

    /// <inheritdoc />
    public override string StripMaxNodeError => "Error máx. en los nodos";

    /// <inheritdoc />
    public override string StripKStar => "En K*: FFT | fórmula";

    /// <inheritdoc />
    public override string StripMonteCarlo => "MC en S₀ | fórmula";

    /// <inheritdoc />
    public override string SharedModelLine(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return "Precio de una call europea · movimiento browniano geométrico, sin dividendos · "
            + $"S₀ = {Plain(parameters.Spot)} · r = {Percent(Lab12.RateId, parameters.Rate)} % · "
            + $"σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % · "
            + $"T = {Plain(parameters.Maturity)} {(parameters.Maturity == 1 ? "año" : "años")}";
    }

    /// <inheritdoc />
    public override string PriceAxisX => "Precio de ejercicio K";

    /// <inheritdoc />
    public override string PriceAxisY => "Precio de la call";

    /// <inheritdoc />
    public override string NodeSubsetCaptionTemplate => "Se muestran {0} de {1} nodos de la malla";

    /// <inheritdoc />
    public override string NodeSubsetCaption(long drawn, long count) => Fill(NodeSubsetCaptionTemplate, drawn, count);

    /// <inheritdoc />
    public override string OffChartCaptionTemplate => "{0} nodos fuera del gráfico";

    /// <inheritdoc />
    public override string OffChartCaptionOne => "1 nodo fuera del gráfico";

    /// <inheritdoc />
    public override string OffChartCaption(long count) =>
        count == 1 ? OffChartCaptionOne : Fill(OffChartCaptionTemplate, count);

    /// <inheritdoc />
    public override string ErrorHeading => "Error frente al precio analítico";

    /// <inheritdoc />
    public override string ErrorAxisX => PriceAxisX;

    /// <inheritdoc />
    public override string ErrorAxisY => "Error absoluto";

    /// <inheritdoc />
    public override string AccuracyWindowLabel => "ventana de precisión";

    /// <inheritdoc />
    public override string FloorCaptionTemplate => "{0} errores de la malla por debajo de 10⁻¹² dibujados en 10⁻¹²";

    /// <inheritdoc />
    public override string FloorCaptionOne => "1 error de la malla por debajo de 10⁻¹² dibujado en 10⁻¹²";

    /// <inheritdoc />
    public override string? FloorCaption(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count switch
        {
            0 => null,
            1 => FloorCaptionOne,
            _ => Fill(FloorCaptionTemplate, count),
        };
    }

    /// <inheritdoc />
    public override string IntegrandHeadingTemplate => "Integrando en K* = {0}";

    /// <inheritdoc />
    public override string IntegrandHeading(double strike) =>
        string.Format(CultureInfo.InvariantCulture, IntegrandHeadingTemplate, Plain(strike));

    /// <inheritdoc />
    public override string IntegrandAxisX => "Frecuencia v";

    /// <inheritdoc />
    public override string TruncationBeyond(double truncation) =>
        string.Format(CultureInfo.InvariantCulture, TruncationBeyondTemplate, Plain(truncation));

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Precios de la call frente al precio de ejercicio: fórmula, malla de la FFT y Monte Carlo";

    /// <inheritdoc />
    public override string ErrorChartLabel => "Errores absolutos frente a la fórmula en escala logarítmica";

    /// <inheritdoc />
    public override string IntegrandChartLabel =>
        "El integrando de la fórmula de valoración por Fourier en el precio de ejercicio elegido";

    /// <inheritdoc />
    public override string CanvasLabel => "Gráficos de valoración por Fourier";

    /// <inheritdoc />
    public override string Summary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Monte Carlo con {NumberFormat.Prose.Integer(parameters.Paths)} {Paths(parameters.Paths)} en siete precios "
            + "de ejercicio. El mayor error de la FFT en los precios de ejercicio de la malla dentro de la ventana de "
            + $"precisión es {largestError}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab12Parameters parameters, long gridStrikes, long drawnNodes, string largestError)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        return SummaryStart(parameters, gridStrikes, drawnNodes)
            + $"Monte Carlo con {NumberFormat.Prose.Integer(parameters.Paths)} {Paths(parameters.Paths)} en siete precios "
            + "de ejercicio se calcula en tu navegador; mientras tanto se muestran la fórmula y la FFT. El mayor error "
            + "de la FFT en los precios de ejercicio de la malla dentro de la ventana de precisión es "
            + $"{largestError}.";
    }

    /// <inheritdoc />
    public override string Announcement(
        string largestError, double strike, string fft, string formula, string monteCarlo, string halfWidth)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(fft);
        ArgumentNullException.ThrowIfNull(formula);
        ArgumentNullException.ThrowIfNull(monteCarlo);
        ArgumentNullException.ThrowIfNull(halfWidth);
        return $"Error máximo en los nodos de la malla: {largestError}. En K* = {Plain(strike)}: FFT {fft}, fórmula "
            + $"{formula}. Monte Carlo en S₀: {monteCarlo} ± {halfWidth}.";
    }

    /// <inheritdoc />
    public override string LegendPricesGroup => "Precios";

    /// <inheritdoc />
    public override string LegendFormula => "Fórmula de Black–Scholes (discontinua)";

    /// <inheritdoc />
    public override string LegendNodes => "Precios de ejercicio de la malla FFT (puntos)";

    /// <inheritdoc />
    public override string LegendMonteCarlo => "Monte Carlo ± 1.96 SE (rombos)";

    /// <inheritdoc />
    public override string LegendKStar => "K* (línea discontinua)";

    /// <inheritdoc />
    public override string LegendErrorGroup => "Error";

    /// <inheritdoc />
    public override string LegendNodeErrors => "FFT en los precios de ejercicio de la malla (puntos)";

    /// <inheritdoc />
    public override string LegendInterpolatedError => "FFT interpolada (línea)";

    /// <inheritdoc />
    public override string LegendMonteCarloStandardError => "Error estándar de Monte Carlo (rombos)";

    /// <inheritdoc />
    public override string LegendAccuracyWindow => "Ventana de precisión (sombreada)";

    /// <inheritdoc />
    public override string LegendIntegrandGroup => "Integrando";

    /// <inheritdoc />
    public override string LegendIntegrand => "Re[e^{−ivk} ψ(v)] (discontinua)";

    /// <inheritdoc />
    public override string LegendGridFrequencies => "Frecuencias de la malla (puntos)";

    /// <inheritdoc />
    public override string LegendTruncation => "Truncamiento N·η (línea)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // "precio de ejercicio" or "precios de ejercicio" after a count.
    private static string Strikes(long count) => count == 1 ? "precio de ejercicio" : "precios de ejercicio";

    // "trayectoria" or "trayectorias" after a count.
    private static string Paths(long count) => count == 1 ? "trayectoria" : "trayectorias";

    // The units from the largest down: nanoseconds per unit, the unit, the unit as it is read.
    private (double Scale, string Unit, string Spoken)[] TimingUnits() =>
    [
        (1e9, Seconds, SecondsSpoken),
        (1e6, Milliseconds, MillisecondsSpoken),
        (1e3, Microseconds, MicrosecondsSpoken),
        (1, Nanoseconds, NanosecondsSpoken),
    ];

    // The number of a timing in its unit, the unit and its word, as English's.
    private (string Number, string Unit, string Spoken) ScaledTiming(double nanoseconds)
    {
        foreach (var (scale, unit, spoken) in TimingUnits())
        {
            var value = nanoseconds / scale;
            var number = NumberFormat.Real(value, TimingDigits);
            if (value >= 1 || (NumberFormat.TryParse(number, out var rounded) && rounded >= 1))
            {
                return (number, unit, spoken);
            }
        }

        var (_, last, lastSpoken) = TimingUnits()[^1];
        return (NumberFormat.Real(nanoseconds, TimingDigits), last, lastSpoken);
    }

    // The summary up to its Monte Carlo clause.
    private static string SummaryStart(Lab12Parameters parameters, long gridStrikes, long drawnNodes)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(gridStrikes);
        ArgumentOutOfRangeException.ThrowIfNegative(drawnNodes);
        var low = (double)((decimal)Lab12.WindowLow * (decimal)parameters.Spot);
        var high = (double)((decimal)Lab12.WindowHigh * (decimal)parameters.Spot);
        var drawn = gridStrikes > DrawnNodeLimit
            ? $", {NumberFormat.Prose.Integer(drawnNodes)} de ellos dibujados"
            : string.Empty;
        return $"Precios de la call para precios de ejercicio de {Plain(low)} a {Plain(high)} bajo movimiento browniano "
            + $"geométrico (neutral al riesgo, Q) con S₀ = {Plain(parameters.Spot)}, "
            + $"r = {Percent(Lab12.RateId, parameters.Rate)} %, σ = {Percent(Lab12.VolatilityId, parameters.Volatility)} % "
            + $"y T = {Plain(parameters.Maturity)}: la fórmula de Black–Scholes, "
            + $"{NumberFormat.Prose.Integer(gridStrikes)} {Strikes(gridStrikes)} de la malla FFT, de una malla de "
            + $"N = {NumberFormat.Prose.Integer(parameters.GridSize)}{drawn}, y ";
    }

    // A rate or volatility stored as a fraction, shown in percent as its control shows it.
    private static string Percent(string parameterId, double fraction) =>
        Plain(Lab12Controls.Spec(parameterId).ToDisplay(fraction));

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
