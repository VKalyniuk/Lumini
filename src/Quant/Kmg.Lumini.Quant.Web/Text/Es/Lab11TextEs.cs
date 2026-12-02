using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB11's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab11TextEs : Lab11Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Convierte toda una superficie de precios de opciones en una volatilidad que depende del tiempo y del precio, "
        + "como mostró Dupire en 1994, y observa cómo un poco de ruido en las cotizaciones rompe la segunda derivada "
        + "que necesita.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Hasta octubre de 1987 las volatilidades implícitas en los precios de las opciones sobre índices eran "
        + "aproximadamente iguales en todos los precios de ejercicio, como supone Black–Scholes. Después del crac dejaron "
        + "de serlo: las opciones que protegen frente a una caída, con precios de ejercicio bajos, se encarecieron, y la "
        + "volatilidad implícita tomó la forma de una sonrisa inclinada hacia los precios de ejercicio bajos. Un operador "
        + "aún podía cotizar cada opción con una volatilidad propia, pero eso es un modelo distinto para cada precio de "
        + "ejercicio, y no dice nada coherente sobre las opciones cuyo valor depende de toda la trayectoria del precio.",
        "Douglas Breeden y Robert Litzenberger habían demostrado en 1978 que los precios de las call a lo largo de los "
        + "precios de ejercicio revelan la distribución que el mercado asigna al precio en cada vencimiento. En un "
        + "artículo sobre la valoración con sonrisa, publicado en Risk en enero de 1994, Bruno Dupire fue más lejos: si "
        + "se conocen las call para todo precio de ejercicio y todo vencimiento, exactamente una difusión cuya "
        + "volatilidad depende solo del tiempo y del precio las reproduce todas, y una fórmula en las derivadas de los "
        + "precios respecto al vencimiento y al precio de ejercicio la recupera. Ese mismo año Emanuel Derman e Iraj "
        + "Kani, y por separado Mark Rubinstein, construyeron versiones de la idea en forma de árbol.",
        "La volatilidad local se convirtió en una forma estándar de valorar opciones exóticas sobre acciones de manera "
        + "coherente con las cotizadas. También se conocen sus límites: la sonrisa que predice para fechas posteriores "
        + "se desplaza en sentido contrario al que debería cuando se mueve el precio, lo que llevó a los modelos de "
        + "volatilidad estocástica y a los mixtos de volatilidad local-estocástica, y la fórmula divide por una segunda "
        + "derivada, de modo que el ruido de las cotizaciones se amplifica. El laboratorio toma precios de una "
        + "superficie conocida, añade ruido si se le pide y marca las celdas en las que no se puede confiar en la "
        + "volatilidad recuperada.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada superficie se dibuja como un mapa de calor: el precio de ejercicio K en horizontal, el vencimiento T en "
        + "vertical y el color para el valor. Parte de la volatilidad local verdadera (la volatilidad cuando el precio "
        + "está en K en el instante T), calcula los precios de las call que implica, muestréalos como cotizaciones, añade "
        + "ruido si quieres y recupera la volatilidad local con la fórmula de Dupire. Las celdas en las que no se puede "
        + "confiar en la fórmula aparecen rayadas, nunca rellenadas. Debajo, un vencimiento T* como corte: la "
        + "volatilidad local verdadera, la recuperada y la volatilidad implícita de las cotizaciones.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "La fórmula de Dupire lee la volatilidad local en la superficie de precios. Su numerador, ∂C/∂T, mide lo rápido "
        + "que una call gana valor con el vencimiento; su denominador contiene ∂²C/∂K², la curvatura del precio en el "
        + "precio de ejercicio, que sin tipo de interés es exactamente la densidad neutral al riesgo del precio en el "
        + "instante T, en K. Donde esa densidad es casi cero (en las alas, y lejos del dinero en los vencimientos "
        + "cortos), la fórmula divide por casi nada.";

    /// <inheritdoc />
    public override string TheoryImpliedFlatter =>
        "La volatilidad implícita es aproximadamente un promedio de la volatilidad local a lo largo de las trayectorias "
        + "que importan para una opción, así que su sonrisa es más plana que la local: cerca del dinero y en los "
        + "vencimientos cortos, con más o menos la mitad de pendiente. Por eso las dos se dibujan como líneas distintas "
        + "y nunca se confunden.";

    /// <inheritdoc />
    public override string TheoryFragility =>
        "La segunda derivada en el precio de ejercicio amplifica el ruido: un error de ε en cada precio puede convertirse "
        + "en un error de hasta 4ε/ΔK² en ∂²C/∂K², con cotizaciones separadas por ΔK = 4.5. Suavizar las cotizaciones lo "
        + "calma, a costa de un sesgo: también aplana la curvatura verdadera.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryImpliedFlatter, TheoryFragility];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "S₀ = 100, sin tipo de interés y sin dividendos.",
        "Las cotizaciones están en uno de cada cuatro precios de ejercicio y en uno de cada dos vencimientos de la "
            + "malla de precios; las derivadas son diferencias centrales en esa malla más gruesa, así que la "
            + "superficie recuperada no es más fina que las cotizaciones, y es menos precisa en los vencimientos cortos y "
            + "lejos del dinero.",
        "La volatilidad implícita se obtiene invirtiendo cada precio. En los vencimientos más cortos y lejos del dinero "
            + "un precio apenas tiene valor temporal, así que un error numérico mínimo en él mueve mucho la volatilidad "
            + "implícita: ahí la superficie implícita puede llegar al color superior, y el corte puede quebrarse, donde el "
            + "modelo no tiene ni lo uno ni lo otro.",
        "Las celdas rayadas no se rellenan; la revaloración sustituye cada una por el valor válido más cercano e indica "
            + "cuántas.",
        "Sin ruido, las superficies no dependen de la semilla.",
        "Todos los precios son sintéticos: salen del modelo descrito arriba, nunca de un mercado.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "flat" => "Volatilidad plana",
        "equity-skew" => "Asimetría de renta variable",
        "smile" => "Sonrisa",
        "rising-term" => "Estructura temporal creciente",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-flat-control" => "El caso de control",
        "try-implied-flatter" => "La sonrisa implícita es más plana",
        "try-noise" => "El ruido florece en las alas",
        "try-smoothing" => "Suavizar cura, con sesgo",
        "try-term" => "Volatilidad que crece con el tiempo",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-flat-control" =>
            "Con s, c y τ en 0 la volatilidad local es plana, del 20 %. La fórmula de Dupire la devuelve: lejos de los "
            + "bordes y de los vencimientos más cortos la superficie recuperada tiene casi un solo color, y lo que queda es "
            + "el error de la malla gruesa de cotizaciones.",
        "try-implied-flatter" =>
            "En T* = 0.5 compara el corte: cerca del dinero la línea implícita se inclina menos que la local verdadera, "
            + "más o menos la mitad.",
        "try-noise" =>
            "Añade un ruido de precio de 0.01: las celdas rayadas florecen en las alas y en los vencimientos cortos, porque "
            + "la segunda derivada amplifica el ruido.",
        "try-smoothing" =>
            "El mismo ruido, suavizado sobre 4 unidades de precio de ejercicio: muchas celdas rayadas vuelven, y el mapa de "
            + "error muestra el sesgo que introduce el suavizado. El error máximo puede incluso crecer: las celdas de las "
            + "alas que vuelven cuentan de nuevo, y algunas están muy desviadas.",
        "try-term" =>
            "τ = 0.4 multiplica la volatilidad local por 1 + 0.4·T, es decir, por 1.8 en T = 2: observa cómo la superficie "
            + "local verdadera sube por la escala de colores hacia el extremo superior.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string SurfaceGroupLabel => "Superficie";

    /// <inheritdoc />
    public override string SurfaceLabel(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "Local",
        Lab11Surface.Price => "Precios",
        Lab11Surface.Implied => "Implícita",
        Lab11Surface.Recovered => "Recuperada",
        Lab11Surface.Error => "Error",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "Volatilidad base σ₀",
        Lab11.SkewId => "Asimetría s",
        Lab11.CurvatureId => "Curvatura c",
        Lab11.TermSlopeId => "Pendiente temporal τ (por año)",
        Lab11.NoiseId => "Ruido de cotización ε (unidades de precio)",
        Lab11.SmoothingId => "Ancho de suavizado h (unidades de precio de ejercicio)",
        Lab11.SliceMaturityId => "Vencimiento del corte T* (años)",
        Lab11.SurfaceId => SurfaceGroupLabel,
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab11.BaseVolatilityId => "σ₀",
        Lab11.SkewId => "s",
        Lab11.CurvatureId => "c",
        Lab11.TermSlopeId => "τ",
        Lab11.NoiseId => "ε",
        Lab11.SmoothingId => "h",
        Lab11.SliceMaturityId => "T*",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string InvalidCells => "Celdas no válidas";

    /// <inheritdoc />
    public override string InvalidCellsValue(long invalid) =>
        $"{NumberFormat.Integer(invalid)} de {NumberFormat.Integer(CellCount)}";

    /// <inheritdoc />
    public override string InvalidCellsOnEdge(long edge) => $"incluidas {NumberFormat.Integer(edge)} en el borde de la malla";

    /// <inheritdoc />
    public override string InvalidCellsTooltip =>
        "Celdas en las que no se puede confiar en la volatilidad local recuperada; aparecen rayadas, nunca rellenadas.";

    /// <inheritdoc />
    public override string LargestError => "Error absoluto máximo";

    /// <inheritdoc />
    public override string LargestErrorValue(string error) => $"{error} %";

    /// <inheritdoc />
    public override string LargestErrorTooltip =>
        "La mayor diferencia entre la volatilidad local recuperada y la verdadera en las celdas válidas con K de 60 a 160 "
        + "y T de 0.1 a 2. Las celdas rayadas no cuentan, así que el número puede crecer cuando algunas celdas vuelven a "
        + "ser válidas.";

    /// <inheritdoc />
    public override string AtTheMoneyGroupTemplate => "En T* = {0}, K = 101.5";

    /// <inheritdoc />
    public override string AtTheMoneyGroup(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, AtTheMoneyGroupTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string TrueLocal => "Local verdadera";

    /// <inheritdoc />
    public override string Implied => "Implícita";

    /// <inheritdoc />
    public override string Recovered => "Recuperada";

    /// <inheritdoc />
    public override string AtTheMoneyTooltip =>
        "Las tres volatilidades del corte en el precio de ejercicio cotizado más cercano a S₀ = 100.";

    /// <inheritdoc />
    public override string RepricingDifference => "Diferencia de revaloración";

    /// <inheritdoc />
    public override string CellsSubstituted(long substituted) =>
        $"{NumberFormat.Integer(substituted)} {(substituted == 1 ? "celda sustituida" : "celdas sustituidas")}";

    /// <inheritdoc />
    public override string RepricingDifferenceTooltip =>
        "La mayor diferencia entre los precios recalculados con la superficie recuperada y los originales, para K de 60 a "
        + "160 y T de 0.1 a 2; las celdas no válidas usan el valor válido más cercano.";

    /// <inheritdoc />
    public override string NoValidCellReason => "Ninguna celda válida.";

    /// <inheritdoc />
    public override string NoImpliedVolatilityReason => "No hay volatilidad implícita para este precio.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoValidCell => NoValidCellReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string InvalidTemplate => "No válida: {0}";

    /// <inheritdoc />
    public override string Invalid(Lab11CellStatus status) =>
        string.Format(CultureInfo.InvariantCulture, InvalidTemplate, InvalidReason(status));

    /// <inheritdoc />
    public override string InvalidReason(Lab11CellStatus status) => status switch
    {
        Lab11CellStatus.Edge => "en el borde de la malla",
        Lab11CellStatus.LowConvexity => "convexidad insuficiente",
        Lab11CellStatus.NegativeCalendar => "el precio baja con el vencimiento",
        Lab11CellStatus.NotFinite => "no es un número",
        Lab11CellStatus.Negative => "varianza negativa",
        _ => throw Unknown(nameof(status), status),
    };

    /// <inheritdoc />
    public override string StripInvalid => "No válidas";

    /// <inheritdoc />
    public override string StripLargestError => "Error máximo";

    /// <inheritdoc />
    public override string StripChecks => "Comprobaciones";

    /// <inheritdoc />
    public override string SurfaceHeading(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local => "Volatilidad local verdadera",
        Lab11Surface.Price => "Precios de las call",
        Lab11Surface.Implied => "Volatilidad implícita",
        Lab11Surface.Recovered => "Volatilidad local recuperada",
        Lab11Surface.Error => "Error de la volatilidad local recuperada",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string HeatmapAxisX => "Precio de ejercicio K";

    /// <inheritdoc />
    public override string HeatmapAxisY => "Vencimiento T (años)";

    /// <inheritdoc />
    public override string VolatilityScaleTitle => "Volatilidad (%)";

    /// <inheritdoc />
    public override string PriceScaleTitle => "Precio de la call";

    /// <inheritdoc />
    public override string ErrorScaleTitle => "Error absoluto (%)";

    /// <inheritdoc />
    public override string ScaleTitle(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered => VolatilityScaleTitle,
        Lab11Surface.Price => PriceScaleTitle,
        Lab11Surface.Error => ErrorScaleTitle,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string AtMost(string value) => string.Format(CultureInfo.InvariantCulture, AtMostTemplate, value);

    /// <inheritdoc />
    public override string AtLeast(string value) => string.Format(CultureInfo.InvariantCulture, AtLeastTemplate, value);

    /// <inheritdoc />
    public override string InvalidCaptionTemplate => "{0} de 2" + Nbsp + "550 celdas no válidas (rayadas)";

    /// <inheritdoc />
    public override string UndefinedCaptionTemplate => "{0} de 2" + Nbsp + "550 celdas sin definir (rayadas)";

    /// <inheritdoc />
    public override string? Caption(Lab11Surface surface, long count) => surface switch
    {
        Lab11Surface.Recovered or Lab11Surface.Error => Fill(InvalidCaptionTemplate, count),
        Lab11Surface.Implied => Fill(UndefinedCaptionTemplate, count),
        Lab11Surface.Local or Lab11Surface.Price => null,
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string Marker(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, MarkerTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string TooltipPositionTemplate => "T = {0} años · K = {1}";

    /// <inheritdoc />
    public override string TooltipValueTemplate(Lab11Surface surface) => surface switch
    {
        Lab11Surface.Price => "Cotización C {0}",
        Lab11Surface.Local or Lab11Surface.Implied or Lab11Surface.Recovered or Lab11Surface.Error =>
            SurfaceHeading(surface) + " {0} %",
        _ => throw Unknown(nameof(surface), surface),
    };

    /// <inheritdoc />
    public override string TooltipUndefinedImplied => "Sin definir: no hay volatilidad implícita para este precio";

    /// <inheritdoc />
    public override string SliceHeadingTemplate => "Corte en T* = {0} años";

    /// <inheritdoc />
    public override string SliceHeading(double sliceMaturity) =>
        string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, Maturity(sliceMaturity));

    /// <inheritdoc />
    public override string SliceAxisX => "Precio de ejercicio K";

    /// <inheritdoc />
    public override string SliceAxisY => "Volatilidad (%)";

    /// <inheritdoc />
    public override string SliceTrueLocalLabel => "local verdadera";

    /// <inheritdoc />
    public override string SliceRecoveredLabel => "recuperada";

    /// <inheritdoc />
    public override string SliceImpliedLabel => "implícita";

    /// <inheritdoc />
    public override string ChecksHeading => "Comprobaciones de no arbitraje en las cotizaciones";

    /// <inheritdoc />
    public override string WithinBounds => "Dentro de los límites";

    /// <inheritdoc />
    public override string FallsWithStrike => "Baja con el precio de ejercicio";

    /// <inheritdoc />
    public override string ConvexInStrike => "Convexa en el precio de ejercicio";

    /// <inheritdoc />
    public override string RisesWithMaturity => "Sube con el vencimiento";

    /// <inheritdoc />
    public override string Pass => "se cumple";

    /// <inheritdoc />
    public override string Violations(long count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return count == 0 ? Pass : $"{NumberFormat.Integer(count)} {(count == 1 ? "violación" : "violaciones")}";
    }

    /// <inheritdoc />
    public override string SmoothingCaption =>
        "El suavizado promedia cada cotización con sus vecinas a lo largo de los precios de ejercicio, lo que deforma las "
        + "cotizaciones cerca de los extremos del rango, así que algunos fallos de esta tabla se deben al propio "
        + "suavizado.";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Mapa de calor de la superficie elegida según el precio de ejercicio y el vencimiento";

    /// <inheritdoc />
    public override string SliceChartLabel => "Volatilidad local verdadera, recuperada e implícita en un vencimiento";

    /// <inheritdoc />
    public override string CanvasLabel => "Superficies de volatilidad y un corte";

    /// <inheritdoc />
    public override string Summary(Lab11Parameters parameters, long invalidCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var noise = parameters.Noise != 0 || parameters.Smoothing != 0
            ? $", ruido de cotización {Plain(parameters.Noise)} y suavizado {Plain(parameters.Smoothing)}"
            : string.Empty;
        var sigma0 = Lab11Controls.Spec(Lab11.BaseVolatilityId).ToDisplay(parameters.BaseVolatility);
        return $"Mapa de calor de la superficie «{SurfaceHeading(parameters.Surface).ToLowerInvariant()}» para precios de "
            + $"ejercicio de 25 a 250 y vencimientos de hasta 2 años, con volatilidad base {Plain(sigma0)} %, asimetría "
            + $"{Plain(parameters.Skew)}, curvatura {Plain(parameters.Curvature)} y pendiente temporal "
            + $"{Plain(parameters.TermSlope)}{noise}. "
            + $"{NumberFormat.Prose.Integer(invalidCount)} de {NumberFormat.Prose.Integer(CellCount)} celdas no son válidas. "
            + $"Debajo, el corte en T* = {Maturity(parameters.SliceMaturity)} años.";
    }

    /// <inheritdoc />
    public override string Announcement(
        long invalidCount, string largestError, double sliceMaturity, string trueLocal, string implied, string recovered,
        long violations)
    {
        ArgumentNullException.ThrowIfNull(largestError);
        ArgumentNullException.ThrowIfNull(trueLocal);
        ArgumentNullException.ThrowIfNull(implied);
        ArgumentNullException.ThrowIfNull(recovered);
        ArgumentOutOfRangeException.ThrowIfNegative(violations);
        var checks = violations == 0
            ? "Las comprobaciones de no arbitraje se cumplen."
            : $"{NumberFormat.Prose.Integer(violations)} {(violations == 1 ? "violación" : "violaciones")} de no arbitraje.";
        return $"{NumberFormat.Prose.Integer(invalidCount)} de {NumberFormat.Prose.Integer(CellCount)} celdas no válidas. "
            + $"Error máximo {largestError}. En T* = {Maturity(sliceMaturity)}, local verdadera {trueLocal}, implícita {implied}, "
            + $"recuperada {recovered}. {checks}";
    }

    /// <inheritdoc />
    public override string LegendHeatmapGroup => "Mapa de calor";

    /// <inheritdoc />
    public override string LegendColourScale => "Escala de colores";

    /// <inheritdoc />
    public override string LegendInvalid => "No válidas (rayadas)";

    /// <inheritdoc />
    public override string LegendMarker => "T* (línea)";

    /// <inheritdoc />
    public override string LegendSliceGroup => "Corte";

    /// <inheritdoc />
    public override string LegendTrueLocal => "Volatilidad local verdadera (discontinua)";

    /// <inheritdoc />
    public override string LegendRecovered => "Volatilidad local recuperada (puntos)";

    /// <inheritdoc />
    public override string LegendImplied => "Volatilidad implícita (línea)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // A maturity to 2 decimals, as the slice heading, the marker and the summary show it.
    private static string Maturity(double t) => t.ToString("0.00", CultureInfo.InvariantCulture);

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
