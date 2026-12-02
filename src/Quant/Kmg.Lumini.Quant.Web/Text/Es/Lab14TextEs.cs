using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB14's UI strings in Spanish, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols, SSE, SE and numbers stay as in English. Leverage
/// is "palanca" in a label and "efecto palanca" in running text, never "apalancamiento".
/// </summary>
public sealed class Lab14TextEs : Lab14Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Arrastra una recta a través de una nube de puntos, observa sus errores al cuadrado y descubre cómo se "
        + "comportan los mínimos cuadrados, sus errores estándar, los valores atípicos y el ruido desigual. Se ejecuta "
        + "en tu navegador.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Hacia 1800 los astrónomos tenían más observaciones de un cometa o de un planeta que incógnitas en su órbita, "
        + "y las observaciones discrepaban ligeramente entre sí. Cada regla para combinarlas - promediar ecuaciones "
        + "escogidas, minimizar el mayor error - era un oficio en sí misma.",
        "Adrien-Marie Legendre, matemático de París que trabajaba en las órbitas de los cometas y en la longitud del "
        + "metro, cerró su libro de 1805 con un apéndice de nueve páginas que proponía una sola regla general: elegir "
        + "las incógnitas que hacen lo más pequeña posible la suma de los cuadrados de los errores. La regla conduce a "
        + "un pequeño sistema de ecuaciones lineales, las ecuaciones normales, que cualquiera puede resolver, y da la "
        + "media ordinaria cuando hay una sola incógnita.",
        "Cuatro años después Carl Friedrich Gauss publicó el mismo método, afirmó que lo usaba desde 1795 y lo "
        + "justificó con la ley normal de los errores, lo que abrió una célebre disputa de prioridad. Más adelante en "
        + "el siglo, el trabajo de Galton sobre la herencia dio a la recta ajustada el nombre que aún conserva: "
        + "regresión.",
    ];

    /// <inheritdoc />
    public override string PaperLanguage => "en francés";

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada punto es un par (x, y). La recta discontinua es la verdadera, la continua el ajuste por mínimos "
        + "cuadrados, y la recta con dos tiradores es la tuya: arrastra un tirador, o el punto del mapa, y observa tu "
        + "SSE. El mapa muestra la SSE de cada recta; su punto más bajo son los mínimos cuadrados.";

    /// <inheritdoc />
    public override string TheoryLeastSquaresTitle => "Mínimos cuadrados.";

    /// <inheritdoc />
    public override string TheoryLeastSquares =>
        "Para una recta c₀ + c₁x los errores son eᵢ = yᵢ − c₀ − c₁xᵢ; los mínimos cuadrados eligen la recta con la "
        + "menor SSE = Σeᵢ². Igualar a cero ambas derivadas da las ecuaciones normales, así que b̂₁ = Σ(x − x̄)(y − ȳ) / "
        + "Σ(x − x̄)² y b̂₀ = ȳ − b̂₁x̄; la SSE de cualquier otra recta es la SSE de mínimos cuadrados más un cuenco "
        + "positivo, que es el mapa.";

    /// <inheritdoc />
    public override string TheoryHowSureTitle => "Con qué certeza.";

    /// <inheritdoc />
    public override string TheoryHowSure =>
        "Con sₑ² = SSE/(n − 2), se(b̂₁) = sₑ/√Σ(x − x̄)²; (b̂₁ − b₁)/se(b̂₁) sigue una t de Student con n − 2 grados "
        + "de libertad cuando el ruido es normal con varianza constante; con b₁ = 0 esto da el contraste, y da el "
        + "intervalo del 95 %.";

    /// <inheritdoc />
    public override string TheoryCorrelationTitle => "Correlación.";

    /// <inheritdoc />
    public override string TheoryCorrelation =>
        "b̂₁ = r·sᵧ/sₓ. La regresión de x sobre y da otra recta, de pendiente r·sₓ/sᵧ; el producto de las dos "
        + "pendientes es r², así que las dos rectas coinciden solo cuando r = 1 o r = −1.";

    /// <inheritdoc />
    public override string TheoryWhatBreaksItTitle => "Qué lo rompe.";

    /// <inheritdoc />
    public override string TheoryWhatBreaksIt =>
        "Un punto lejos de x̄ tiene un efecto palanca alto, 1/n + (x − x̄)²/Σ(x − x̄)², y puede mover la pendiente por "
        + "sí solo. Un ruido que crece con la distancia de x a 0 deja b̂₁ insesgado, pero hace erróneos los errores "
        + "estándar clásicos.";

    /// <inheritdoc />
    public override string TheoryInFinanceTitle => "En finanzas.";

    /// <inheritdoc />
    public override string TheoryInFinanceTemplate =>
        "El laboratorio {0} ajusta la misma recta a las rentabilidades en exceso; allí b̂₁ es la estimación de la beta "
        + "y b̂₀ la del alfa.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Con los 50 puntos predeterminados, la estimación de la pendiente suele errar b₁ en alrededor de 0.08; con "
        + "cuatro veces más puntos el error se reduce a la mitad.",
        "Cambiar un valor del modelo transforma las mismas extracciones aleatorias; más puntos añaden otras nuevas al "
        + "final. Tu recta y el punto extra no usan ningún número aleatorio.",
        "Los puntos fuera de los bordes del gráfico no se dibujan, pero se cuentan debajo; las lecturas usan todos los "
        + "puntos. Tu recta y sus errores se cortan en los bordes; un tirador fuera de ellos espera en el borde con "
        + "una flecha que apunta hacia fuera.",
        "Los intervalos, t y p suponen un ruido normal de dispersión constante; con h por encima de 0 siguen siendo "
        + "poco fiables por muchos puntos que añadas.",
        "Los colores del mapa siguen el logaritmo de la SSE, así que el fondo del cuenco conserva su detalle; con "
        + "muchos puntos la SSE más baja puede caer dentro de una sola celda.",
        "Los puntos se simulan con el modelo de arriba; no son datos medidos.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "clean" => "Limpio",
        "noisy" => "Ruidoso",
        "fan" => "Abanico",
        "flat" => "Plano",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-fit" => "Pon tu recta sobre la verdadera",
        "try-leverage" => "Añade un punto lejano",
        "try-no-leverage" => "Añade un valor atípico central",
        "try-fan" => "Abre el ruido en abanico",
        "try-few" => "Ajusta cinco puntos",
        "try-two-lines" => "Haz también la regresión de x sobre y",
        "try-no-slope" => "Ajusta una verdad plana",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-fit" => "Queda cerca de la recta de mínimos cuadrados, pero su SSE es mayor.",
        "try-leverage" => "Un punto lejano en x arrastra la pendiente.",
        "try-no-leverage" => "Un punto en el centro eleva la recta, pero apenas la gira.",
        "try-fan" => "Los residuos se abren en abanico; el error estándar clásico de la pendiente es demasiado pequeño.",
        "try-few" => "Los intervalos de confianza son anchos.",
        "try-two-lines" => "Dos rectas distintas; el producto de sus pendientes es r².",
        "try-no-slope" => "El contraste de la pendiente no suele encontrar nada.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string DataGroup => "Datos";

    /// <inheritdoc />
    public override string TrialLineGroup => "Tu recta";

    /// <inheritdoc />
    public override string ExtraPointGroup => "Punto extra";

    /// <inheritdoc />
    public override string ShowGroup => "Mostrar";

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "Ordenada en el origen verdadera b₀",
        Lab14.SlopeId => "Pendiente verdadera b₁",
        Lab14.NoiseId => "Ruido s",
        Lab14.HeteroskedasticityId => "Heterocedasticidad h",
        Lab14.PointsId => "Puntos n",
        Lab14.TrialInterceptId => "Ordenada en el origen c₀",
        Lab14.TrialSlopeId => "Pendiente c₁",
        Lab14.ExtraId => "Punto extra",
        Lab14.ExtraXId => "x del punto",
        Lab14.ExtraYId => "y del punto",
        Lab14.SquaresId => "Cuadrados de los residuos",
        Lab14.ReverseId => "Regresión inversa (x sobre y)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "b₀",
        Lab14.SlopeId => "b₁",
        Lab14.NoiseId => "s",
        Lab14.HeteroskedasticityId => "h",
        Lab14.PointsId => "n",
        Lab14.TrialInterceptId => "c₀",
        Lab14.TrialSlopeId => "c₁",
        Lab14.ExtraXId => "x del punto",
        Lab14.ExtraYId => "y del punto",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string FitOls => "Ajustar MCO";

    /// <inheritdoc />
    public override string FitOlsTooltip => "Lleva tu recta a la recta de mínimos cuadrados.";

    /// <inheritdoc />
    public override string FitOlsClampNote =>
        "La recta de mínimos cuadrados queda fuera del rango de los deslizadores; tu recta se detiene en su borde.";

    /// <inheritdoc />
    public override string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} puntos";
    }

    /// <inheritdoc />
    public override string NeedsOnePoint => "Necesita al menos 1 punto.";

    /// <inheritdoc />
    public override string NeedsTwoPoints => "Necesita al menos 2 puntos.";

    /// <inheritdoc />
    public override string NeedsThreePoints => "Necesita al menos 3 puntos.";

    /// <inheritdoc />
    public override string XNoSpread => "Sin dispersión en x.";

    /// <inheritdoc />
    public override string YNoSpread => "Sin dispersión en y.";

    /// <inheritdoc />
    public override string ResidualsNoSpread => "Los residuos no tienen dispersión.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, Lab14NoSpread noSpread = Lab14NoSpread.X) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPoints,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreePoints,
        NoSpread => noSpread switch
        {
            Lab14NoSpread.X => XNoSpread,
            Lab14NoSpread.Y => YNoSpread,
            Lab14NoSpread.Residuals => ResidualsNoSpread,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Puntos";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Puntos extraídos hasta ahora y el tamaño de la muestra n. Con el punto extra activado, todas las lecturas lo "
        + "usan también.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} puntos";

    /// <inheritdoc />
    public override string SampleColumn => "Muestra";

    /// <inheritdoc />
    public override string TheoryColumn => "Teoría";

    /// <inheritdoc />
    public override string Interval(string lower, string upper) => $"{lower} a {upper}";

    /// <inheritdoc />
    public override string TrialSse => "SSE, tu recta";

    /// <inheritdoc />
    public override string TrialSseTooltip =>
        "Suma de los errores verticales al cuadrado de tu recta c₀ + c₁x sobre los puntos mostrados.";

    /// <inheritdoc />
    public override string LeastSquaresSse => "SSE, mínimos cuadrados";

    /// <inheritdoc />
    public override string LeastSquaresSseTooltip =>
        "La menor SSE que puede alcanzar una recta; la recta de mínimos cuadrados la alcanza.";

    /// <inheritdoc />
    public override string InterceptEstimateTooltip => "Ordenada en el origen por mínimos cuadrados, ȳ − b̂₁x̄.";

    /// <inheritdoc />
    public override string TrueInterceptTooltip => "La ordenada en el origen verdadera.";

    /// <inheritdoc />
    public override string InterceptStandardError => "SE de b̂₀";

    /// <inheritdoc />
    public override string InterceptStandardErrorTooltip =>
        "Error estándar de b̂₀, sₑ·√(1/n + x̄²/∑(x − x̄)²); supone ruido constante.";

    /// <inheritdoc />
    public override string InterceptInterval => "Intervalo del 95 % para b₀";

    /// <inheritdoc />
    public override string InterceptIntervalTooltip =>
        "b̂₀ ± t·SE, con t de la t de Student con n − 2 grados de libertad. Con ruido constante cubre b₀ en unas 95 "
        + "ejecuciones de cada 100.";

    /// <inheritdoc />
    public override string SlopeEstimateTooltip => "Pendiente por mínimos cuadrados, ∑(x − x̄)(y − ȳ)/∑(x − x̄)².";

    /// <inheritdoc />
    public override string TrueSlopeTooltip => "La pendiente verdadera.";

    /// <inheritdoc />
    public override string SlopeStandardError => "SE de b̂₁";

    /// <inheritdoc />
    public override string SlopeStandardErrorTooltip =>
        "Error estándar de b̂₁, sₑ/√∑(x − x̄)²; supone ruido constante.";

    /// <inheritdoc />
    public override string SlopeInterval => "Intervalo del 95 % para b₁";

    /// <inheritdoc />
    public override string SlopeIntervalTooltip =>
        "b̂₁ ± t·SE, con t de la t de Student con n − 2 grados de libertad. Con ruido constante cubre b₁ en unas 95 "
        + "ejecuciones de cada 100.";

    /// <inheritdoc />
    public override string SlopeT => "t para b̂₁ = 0";

    /// <inheritdoc />
    public override string SlopeTTooltip =>
        "b̂₁ dividido por su error estándar: a cuántos errores estándar de 0 está la pendiente.";

    /// <inheritdoc />
    public override string SlopePValue => "Valor p";

    /// <inheritdoc />
    public override string SlopePValueTooltip =>
        "Valor p bilateral de esa t, según la t de Student con n − 2 grados de libertad; por debajo de 0.05 la "
        + "pendiente es significativa al 5 %.";

    /// <inheritdoc />
    public override string RSquaredTooltip =>
        "Proporción de la varianza de y que explica la recta de mínimos cuadrados, 1 − SSE/∑(y − ȳ)².";

    /// <inheritdoc />
    public override string TheoryRSquaredTooltip =>
        "3b₁²/(3b₁² + σ²), con σ² = s²(1 + 3h + 3h²) la varianza del ruido promediada sobre x; x es uniforme en "
        + "[−3, 3], varianza 3.";

    /// <inheritdoc />
    public override string CorrelationTooltip => "Correlación muestral de x e y; r² = R².";

    /// <inheritdoc />
    public override string TrueCorrelationTooltip => "La correlación verdadera de x e y, el signo de b₁ por √R².";

    /// <inheritdoc />
    public override string ResidualStandardError => "SE residual sₑ";

    /// <inheritdoc />
    public override string ResidualStandardErrorTooltip => "√(SSE/(n − 2)), el tamaño típico de un residuo.";

    /// <inheritdoc />
    public override string TheoryResidualStandardError => "SE residual";

    /// <inheritdoc />
    public override string TheoryResidualStandardErrorTooltip =>
        "s·√(1 + 3h + 3h²), la desviación típica del ruido promediada sobre x; s cuando h = 0.";

    /// <inheritdoc />
    public override string ReverseSlope => "Pendiente de x sobre y";

    /// <inheritdoc />
    public override string ReverseSlopeTooltip => "Pendiente dx/dy de la recta que predice x a partir de y, r·sₓ/sᵧ.";

    /// <inheritdoc />
    public override string SlopeProduct => "Producto de pendientes";

    /// <inheritdoc />
    public override string SlopeProductTooltip => "b̂₁ por la pendiente de x sobre y; siempre es igual a r².";

    /// <inheritdoc />
    public override string SlopeWithoutExtra => "b̂₁ sin el punto";

    /// <inheritdoc />
    public override string SlopeWithoutExtraTooltip =>
        "La pendiente por mínimos cuadrados de los puntos extraídos solos, sin el punto extra.";

    /// <inheritdoc />
    public override string ExtraLeverage => "Palanca del punto";

    /// <inheritdoc />
    public override string ExtraLeverageTooltip =>
        "1/n + (xₒ − x̄)²/∑(x − x̄)², con n y las sumas contando el punto: cerca de 1/n en el centro de los datos, "
        + "hasta 1 lejos en x.";

    /// <inheritdoc />
    public override string ConstantNoiseNote =>
        "El ruido crece con la distancia de x a 0, pero estos errores estándar lo suponen constante: aquí no son "
        + "fiables, y el de la pendiente es demasiado pequeño.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var theory = snapshot.Theory;
        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} de {NumberFormat.Prose.Integer(snapshot.Points)} puntos. "
            + $"Pendiente estimada {NumberFormat.EstimateSpoken(fit.Slope, Powers)}, verdadera {NumberFormat.RealSpoken(theory.Slope, Powers)}. "
            + $"Ordenada en el origen estimada {NumberFormat.EstimateSpoken(fit.Intercept, Powers)}, verdadera {NumberFormat.RealSpoken(theory.Intercept, Powers)}. "
            + $"Tu SSE {NumberFormat.EstimateSpoken(snapshot.TrialSse, Powers)}, mínimos cuadrados {NumberFormat.EstimateSpoken(fit.Sse, Powers)}. "
            + $"R² {NumberFormat.EstimateSpoken(fit.RSquared, Powers)}, teoría {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    /// <inheritdoc />
    public override string StripPoints => "Puntos";

    /// <inheritdoc />
    public override string StripSse => "Tu SSE";

    /// <inheritdoc />
    public override string ScatterAxisX => "x";

    /// <inheritdoc />
    public override string ScatterAxisY => "y";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "{0} de {1} puntos fuera de los bordes del gráfico";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string MapHeading => "Suma de errores al cuadrado sobre (c₀, c₁)";

    /// <inheritdoc />
    public override string MapAxisX => "Ordenada en el origen c₀";

    /// <inheritdoc />
    public override string MapAxisY => "Pendiente c₁";

    /// <inheritdoc />
    public override string MapContours => "Curvas de nivel a 1.25, 1.5, 2, 3, 5 y 9 veces la SSE más baja.";

    /// <inheritdoc />
    public override string MapNoSpread =>
        "Sin dispersión en x: la SSE más baja se alcanza a lo largo de una recta, así que no hay curvas de nivel.";

    /// <inheritdoc />
    public override string ResidualsHeading => "Residuos";

    /// <inheritdoc />
    public override string ResidualsAxisX => "x";

    /// <inheritdoc />
    public override string ResidualsAxisY => "Residuo";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Puntos (x, y) como diagrama de dispersión, con la recta verdadera, la recta de mínimos cuadrados y tu recta";

    /// <inheritdoc />
    public override string MapChartLabel =>
        "Suma de errores al cuadrado de cada recta, según la ordenada en el origen c₀ y la pendiente c₁, con tu recta "
        + "y el mínimo de los mínimos cuadrados";

    /// <inheritdoc />
    public override string ResidualsChartLabel => "Residuos de mínimos cuadrados frente a x";

    /// <inheritdoc />
    public override string CanvasLabel => "Puntos con tres rectas, el mapa de la SSE y los residuos";

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var trueLine = $"la recta verdadera de ordenada en el origen {NumberFormat.Prose.Plain(parameters.Intercept)} y "
            + $"pendiente {NumberFormat.Prose.Plain(parameters.Slope)} (discontinua)";
        var trialLine = $"tu recta de ordenada en el origen {NumberFormat.Prose.Plain(parameters.TrialIntercept)} y "
            + $"pendiente {NumberFormat.Prose.Plain(parameters.TrialSlope)}";

        string lead;
        if (k < 1)
        {
            lead = $"Aún no hay puntos: se dibujan {trueLine} y {trialLine}.";
        }
        else
        {
            var points = k == 1 ? "1 punto" : $"{NumberFormat.Prose.Integer(k)} puntos";
            const string below =
                " Debajo, el mapa de la SSE sobre (c₀, c₁) con el punto de tu recta y el mínimo de los mínimos "
                + "cuadrados, y los residuos de mínimos cuadrados frente a x.";
            if (fit.Slope.IsDefined)
            {
                lead = $"{points} (x, y) con {trueLine}, la recta de mínimos cuadrados de pendiente {ProseReal(fit.Slope)} "
                    + $"y {trialLine}, cuya SSE es {ProseReal(snapshot.TrialSse)} frente a la de mínimos cuadrados, "
                    + $"{ProseReal(fit.Sse)}.{below}";
            }
            else
            {
                var sse = snapshot.TrialSse.IsDefined ? $", cuya SSE es {ProseReal(snapshot.TrialSse)}" : string.Empty;
                lead = $"{points} (x, y) con {trueLine} y {trialLine}{sse}. No hay recta de mínimos cuadrados. "
                    + $"{ForUndefined(fit.Slope.Reason!)}{below}";
            }
        }

        var map = fit.Count < 2
            ? MapNoDataSentence
            : fit.Intercept.IsDefined
                ? " " + MapContours
                : fit.Sxx == 0 ? " " + MapNoSpread : string.Empty;

        return lead + map
            + (parameters.HasExtra ? ExtraSentence(parameters, snapshot) : string.Empty)
            + (parameters.ShowSquares ? SquaresSentence : string.Empty)
            + (parameters.ShowReverse ? ReverseSentence(snapshot) : string.Empty)
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Demasiados puntos para calcularlos de antemano: se calculan {NumberFormat.Prose.Integer(parameters.Points)} "
            + "puntos en tu navegador. Mientras tanto se muestran la recta verdadera de ordenada en el origen "
            + $"{NumberFormat.Prose.Plain(parameters.Intercept)} y pendiente {NumberFormat.Prose.Plain(parameters.Slope)} "
            + $"y tu recta de ordenada en el origen {NumberFormat.Prose.Plain(parameters.TrialIntercept)} y pendiente "
            + $"{NumberFormat.Prose.Plain(parameters.TrialSlope)}."
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <inheritdoc />
    public override string MapNoDataSentence => " El mapa de la SSE y los residuos necesitan al menos 2 puntos.";

    /// <inheritdoc />
    public override string ExtraSentence(Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var leverage = snapshot.ExtraLeverage is { } value ? ProseReal(value) : NumberFormat.Undefined;
        var without = snapshot.FitWithoutExtra is { } fit ? ProseReal(fit.Slope) : NumberFormat.Undefined;
        return $" El punto extra está en ({NumberFormat.Prose.Plain(parameters.ExtraX)}, "
            + $"{NumberFormat.Prose.Plain(parameters.ExtraY)}) con palanca {leverage}; sin él, la pendiente de mínimos "
            + $"cuadrados es {without}.";
    }

    /// <inheritdoc />
    public override string SquaresSentence =>
        " Cada error de tu recta se dibuja como un cuadrado; su área total es tu SSE.";

    /// <inheritdoc />
    public override string ReverseSentence(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $" La recta punteada es la regresión de x sobre y; el producto de las dos pendientes es r² = {ProseReal(snapshot.Fit.RSquared)}.";
    }

    /// <inheritdoc />
    public override string HeteroskedasticSentence(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $" El ruido crece con la distancia de x a 0 (h = {NumberFormat.Prose.Plain(parameters.Heteroskedasticity)}).";
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Dispersión";

    /// <inheritdoc />
    public override string LegendPoints => "Observaciones (puntos)";

    /// <inheritdoc />
    public override string LegendNewestPoint => "Punto más reciente";

    /// <inheritdoc />
    public override string LegendTrueLine => "Recta verdadera (discontinua)";

    /// <inheritdoc />
    public override string LegendLeastSquares => "Mínimos cuadrados";

    /// <inheritdoc />
    public override string LegendTrialLine => "Tu recta (con tiradores)";

    /// <inheritdoc />
    public override string LegendTrialErrors => "Errores de tu recta";

    /// <inheritdoc />
    public override string LegendSquares => "Errores al cuadrado";

    /// <inheritdoc />
    public override string LegendExtraPoint => "Punto extra (con anillo)";

    /// <inheritdoc />
    public override string LegendWithoutExtra => "Mínimos cuadrados sin el punto extra (discontinua)";

    /// <inheritdoc />
    public override string LegendReverse => "Regresión de x sobre y (punteada)";

    /// <inheritdoc />
    public override string LegendMapGroup => "Mapa de la SSE";

    /// <inheritdoc />
    public override string LegendMapLeastSquares => "Mínimos cuadrados (anillo)";

    /// <inheritdoc />
    public override string LegendMapTrial => "Tu recta (punto)";

    /// <inheritdoc />
    public override string LegendResidualsGroup => "Residuos";

    /// <inheritdoc />
    public override string LegendResiduals => "Residuos de la recta de mínimos cuadrados";

    /// <inheritdoc />
    public override string LegendExtraResidual => "Residuo del punto extra";

    // An estimate in prose at 4 significant digits, "—" when undefined.
    private static string ProseReal(Estimate estimate) =>
        estimate.IsDefined ? NumberFormat.Prose.Real(estimate.Value) : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
