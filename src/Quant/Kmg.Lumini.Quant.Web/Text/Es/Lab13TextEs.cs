using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB13's UI strings in Spanish, written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English. The slice chart's
/// y title is "Dens.", as on LAB10's 800 x 200 distribution chart, to fit three lines at 320 px
/// (DEC-443).
/// </summary>
public sealed class Lab13TextEs : Lab13Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Extrae pares de valores aleatorios, observa cómo varían juntos y descubre qué miden la covarianza y la "
        + "correlación - y qué se les escapa.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "En la década de 1880 Francis Galton dirigía en Londres un laboratorio antropométrico donde los visitantes "
        + "pagaban unos peniques para que les midieran la estatura, la envergadura, la fuerza de agarre y otros rasgos. "
        + "Ya había estudiado cómo se relaciona la estatura de los hijos con la de sus padres, y había visto que los "
        + "padres excepcionalmente altos suelen tener hijos altos, aunque no tan excepcionalmente. Lo llamó regresión. "
        + "La pregunta que siguió era más general: ¿hasta qué punto van juntas dos medidas de una misma persona?",
        "En un artículo leído ante la Royal Society en diciembre de 1888, Galton dio una respuesta. Midió cada rasgo en "
        + "unidades de su propia dispersión, de modo que la estatura y la longitud del antebrazo se volvían "
        + "comparables, y halló que la recta que las relaciona tenía entonces una sola pendiente, válida en ambos "
        + "sentidos. A ese único número, entre la ausencia de relación y una relación perfecta, lo llamó índice de "
        + "co-relación. Más tarde Karl Pearson le dio la fórmula que se usa hoy, la correlación producto-momento.",
        "Pearson la usó para estudiar la herencia, y en 1904 Charles Spearman construyó una teoría de la inteligencia "
        + "sobre las correlaciones entre las puntuaciones de distintas pruebas. La correlación se convirtió en uno de "
        + "los números más usados de la ciencia, y en uno de los peor interpretados. Mide hasta qué punto una recta "
        + "describe dos magnitudes a la vez, y nada más. El laboratorio extrae pares con la misma correlación a partir "
        + "de formas muy distintas, y pares sin ninguna correlación que, aun así, están ligados entre sí.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada punto es un par (X, Y). Arriba y a la derecha, los histogramas de X y de Y por separado: las "
        + "distribuciones marginales. Para la familia normal, las elipses discontinuas contienen alrededor del 39 % y "
        + "del 86 % de los pares. La banda sombreada selecciona los pares cuya X está cerca de x₀; el histograma de "
        + "abajo muestra su Y - la distribución condicional de Y dado X cerca de x₀ - y, para la familia normal, su "
        + "densidad teórica. Con el par independiente a la vista, cada punto está en (σₓZ₁, σᵧZ₂); al desactivarlo, "
        + "pasa a su posición correlacionada, que es el factor de Cholesky en acción.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "La covarianza es el producto medio de las dos desviaciones respecto de sus medias: positiva cuando tienden a "
        + "ser grandes a la vez, negativa cuando una es grande mientras la otra es pequeña. Su tamaño depende de las "
        + "unidades; al dividir entre ambas desviaciones típicas se obtiene la correlación ρ, entre −1 y 1, que no "
        + "depende de ellas. La correlación solo mide la dependencia lineal: dos magnitudes pueden estar estrechamente "
        + "ligadas y tener aun así correlación 0, como muestra la familia de la parábola. Para la normal bivariante, "
        + "ρ = 0 significa independencia; en general, no. Los cuatro conjuntos de datos de Anscombe, de 1973, muestran "
        + "lo mismo: correlaciones iguales, imágenes completamente distintas.";

    /// <inheritdoc />
    public override string TheoryMatrices =>
        "La matriz de covarianzas Σ reúne las dos varianzas y la covarianza. Toda matriz de covarianzas es semidefinida "
        + "positiva: ninguna combinación de las variables tiene varianza negativa. En dos dimensiones se admite "
        + "cualquier ρ entre −1 y 1, pero tres correlaciones pueden ser imposibles a la vez: 0.9 entre A y B y entre B "
        + "y C, pero −0.9 entre A y C, no describe ningún conjunto de datos. El factor de Cholesky L es la matriz "
        + "triangular inferior con L·Lᵀ = Σ; multiplicar por L un par de normales estándar independientes da un par "
        + "con covarianza Σ, y así se generan normales correlacionadas.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMatrices];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Todas las familias tienen medias 0 y varianzas σₓ² y σᵧ², así que solo difiere la forma de la dependencia.",
        "La familia t de Student tiene colas pesadas: unos pocos pares muy alejados mueven mucho la covarianza "
        + "muestral, y menos la correlación.",
        "Cambiar un valor del modelo transforma las mismas extracciones aleatorias; más puntos añaden otras nuevas al "
        + "final.",
        "Los puntos fuera de los bordes del gráfico no se dibujan, pero se cuentan debajo; las lecturas usan todos los "
        + "puntos.",
        "La teoría del corte es el valor en x₀, el centro de la banda; la banda tiene un ancho, así que la muestra se "
        + "asienta algo apartada de ese valor.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "independent" => "Independientes (ρ = 0)",
        "strong-positive" => "Positiva fuerte (ρ = 0.8)",
        "negative" => "Negativa (ρ = −0.6)",
        "heavy-tails" => "Colas pesadas (t de Student, ρ = 0.6)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-scale" => "Las unidades cambian la covarianza",
        "try-same-r" => "La misma r, otra imagen",
        "try-zero-not-independent" => "Cero no es independencia",
        "try-small-sample" => "Correlación de la nada",
        "try-condition" => "Conocer X acota Y",
        "try-cholesky" => "Mira actuar a L",
        "try-near-singular" => "Casi una dimensión",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-scale" =>
            "σₓ se duplica: la covarianza también se duplica, mientras que r no se mueve. La correlación es la "
            + "covarianza sin las unidades.",
        "try-same-r" =>
            "La familia de la mezcla tiene la misma ρ = 0.6 teórica que la predeterminada, pero la mayoría de los pares "
            + "son independientes; un pequeño grupo alejado crea toda la correlación.",
        "try-zero-not-independent" =>
            "Y es X² más ruido: conocer X dice mucho sobre Y, y sin embargo r está cerca de 0. La correlación solo ve "
            + "rectas.",
        "try-small-sample" =>
            "Veinte pares independientes: r alcanza a menudo 0.2 o más en valor absoluto, por azar. Aumenta Puntos n y "
            + "mira cómo se asienta cerca de 0.",
        "try-condition" =>
            "Con ρ = 0.8, los pares cerca de x₀ = 2 tienen Y centrada cerca de 1.6 y con una dispersión de 0.6 en "
            + "lugar de 1.",
        "try-cholesky" =>
            "Estos son los pares independientes (σₓZ₁, σᵧZ₂). Desactiva el interruptor: cada punto se mueve a "
            + "L·(Z₁, Z₂) y el círculo se convierte en una elipse.",
        "try-near-singular" =>
            "Con ρ = 0.99 la entrada inferior derecha de L vale alrededor de 0.14: los pares están casi sobre una "
            + "recta, y Σ está cerca de ser singular.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab13.FamilyId => "Familia",
        Lab13.CorrelationId => "Correlación ρ",
        Lab13.ScaleXId => "Escala σₓ",
        Lab13.ScaleYId => "Escala σᵧ",
        Lab13.PointsId => "Puntos n",
        Lab13.SliceCentreId => "Centro del corte x₀ (en unidades de σₓ)",
        Lab13.IndependentId => "Mostrar el par independiente (Z₁, Z₂)",
        Lab13.EllipseId => "Elipses de covarianza",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab13.CorrelationId => "ρ",
        Lab13.ScaleXId => "σₓ",
        Lab13.ScaleYId => "σᵧ",
        Lab13.PointsId => "n",
        Lab13.SliceCentreId => "x₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string FamilyLabel(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "Normal",
        Lab13Family.StudentT => "t de Student (3 grados de libertad)",
        Lab13Family.Mixture => "Mezcla con un grupo de valores atípicos",
        Lab13Family.Parabola => "Parábola (Y sigue a X², más ruido)",
        _ => throw Unknown(nameof(family), family),
    };

    /// <inheritdoc />
    public override string CorrelationParabolaNote => "La correlación es 0 para esta familia.";

    /// <inheritdoc />
    public override string NormalFamilyOnlyNote => "Se muestra solo para la familia normal.";

    /// <inheritdoc />
    public override string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} puntos";
    }

    /// <inheritdoc />
    public override string NeedsTwoPoints => "Necesita al menos 2 puntos.";

    /// <inheritdoc />
    public override string NeedsOnePointInSlice => "Necesita al menos 1 punto en el corte.";

    /// <inheritdoc />
    public override string NeedsTwoPointsInSlice => "Necesita al menos 2 puntos en el corte.";

    /// <inheritdoc />
    public override string SingularCovariance => "La covarianza muestral es singular.";

    /// <inheritdoc />
    public override string NoSpreadInPoints => "Los puntos no tienen dispersión.";

    /// <inheritdoc />
    public override string SliceTheoryUnavailable => "Teoría no disponible para esta familia";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason, bool inSlice = false) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } when inSlice => NeedsOnePointInSlice,
        NeedsAtLeastObservations { Count: 2 } when inSlice => NeedsTwoPointsInSlice,
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoPoints,
        LabEngine.SingularCovariance => SingularCovariance,
        NoSpread => NoSpreadInPoints,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Points => "Puntos";

    /// <inheritdoc />
    public override string PointsTooltip =>
        "Pares extraídos hasta ahora y el tamaño de la muestra n. Cada lectura los usa todos.";

    /// <inheritdoc />
    public override string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} puntos";

    /// <inheritdoc />
    public override string SampleColumn => "Muestra";

    /// <inheritdoc />
    public override string TheoryColumn => "Teoría";

    /// <inheritdoc />
    public override string Covariance => "Covarianza";

    /// <inheritdoc />
    public override string Correlation => "Correlación r";

    /// <inheritdoc />
    public override string VarianceX => "Varianza de X";

    /// <inheritdoc />
    public override string VarianceY => "Varianza de Y";

    /// <inheritdoc />
    public override string SliceCount => "Puntos en el corte";

    /// <inheritdoc />
    public override string SliceMean => "Media de Y en el corte";

    /// <inheritdoc />
    public override string SliceStandardDeviation => "Desv. típica de Y en el corte";

    /// <inheritdoc />
    public override string CovarianceMatrix => "Matriz de covarianzas Σ";

    /// <inheritdoc />
    public override string CholeskyFactor => "Factor de Cholesky L";

    /// <inheritdoc />
    public override string CovarianceTooltip =>
        "Covarianza muestral de X e Y, el producto medio de sus desviaciones respecto de las medias, con divisor "
        + "k − 1. Siempre de los pares correlacionados, también cuando se muestra el par independiente.";

    /// <inheritdoc />
    public override string TrueCovarianceTooltip => "La covarianza verdadera ρσₓσᵧ; 0 para la familia de la parábola.";

    /// <inheritdoc />
    public override string CorrelationTooltip =>
        "Correlación muestral: la covarianza dividida entre ambas desviaciones típicas muestrales. Entre −1 y 1, y la "
        + "misma en cualesquiera unidades.";

    /// <inheritdoc />
    public override string TrueCorrelationTooltip => "La correlación verdadera ρ; 0 para la familia de la parábola.";

    /// <inheritdoc />
    public override string VarianceXTooltip => "Varianza muestral de X, con divisor k − 1.";

    /// <inheritdoc />
    public override string VarianceYTooltip => "Varianza muestral de Y, con divisor k − 1.";

    /// <inheritdoc />
    public override string SliceCountTooltip =>
        "Puntos cuya X está en la banda sombreada, a menos de 0.25σₓ de su centro x₀σₓ.";

    /// <inheritdoc />
    public override string SliceCountNoTheory => "Un recuento no tiene valor teórico.";

    /// <inheritdoc />
    public override string SliceMeanTooltip => "Media de Y sobre los puntos del corte.";

    /// <inheritdoc />
    public override string TrueSliceMeanTooltip =>
        "La media condicional de la familia normal en el centro de la banda, ρσᵧx₀; 0 para el par independiente.";

    /// <inheritdoc />
    public override string SliceSdTooltip =>
        "Desviación típica de Y sobre los puntos del corte, con divisor (puntos en el corte) − 1.";

    /// <inheritdoc />
    public override string TrueSliceSdTooltip =>
        "La desviación típica condicional de la familia normal, σᵧ√(1 − ρ²); σᵧ para el par independiente.";

    /// <inheritdoc />
    public override string SigmaTooltip =>
        "Varianzas muestrales en la diagonal, covarianza muestral fuera de ella. Siempre de los pares correlacionados.";

    /// <inheritdoc />
    public override string TrueSigmaTooltip => "σₓ² y σᵧ² en la diagonal, ρσₓσᵧ fuera de ella.";

    /// <inheritdoc />
    public override string CholeskyTooltip => "La matriz triangular inferior L con L·Lᵀ igual a la Σ muestral.";

    /// <inheritdoc />
    public override string TrueCholeskyTooltip => "σₓ y 0 en la primera fila, ρσᵧ y σᵧ√(1 − ρ²) en la segunda.";

    /// <inheritdoc />
    public override string MatrixEntryName(bool theory, string matrix, int row, int column, string value) =>
        $"{(theory ? TheoryColumn : SampleColumn)}, {matrix}, fila {row}, columna {column}: {value}";

    /// <inheritdoc />
    public override string ScatterAxisX => "X";

    /// <inheritdoc />
    public override string ScatterAxisY => "Y";

    /// <inheritdoc />
    public override string ScatterOutsideTemplate => "{0} de {1} puntos fuera de los bordes del gráfico";

    /// <inheritdoc />
    public override string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <inheritdoc />
    public override string IndependentCaption => "Se muestra el par independiente (Z₁, Z₂)";

    /// <inheritdoc />
    public override string SliceHeadingTemplate => "Y para X cerca de {0}";

    /// <inheritdoc />
    public override string SliceHeading(double centre)
    {
        if (!double.IsFinite(centre))
        {
            return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, string.Empty);
        }

        var rounded = double.Parse(centre.ToString("G3", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, NumberFormat.Prose.Plain(rounded == 0 ? 0 : rounded));
    }

    /// <inheritdoc />
    public override string SliceAxisX => "Y";

    /// <inheritdoc />
    public override string SliceAxisY => "Dens.";

    /// <inheritdoc />
    public override string LegendSample => "Muestra";

    /// <inheritdoc />
    public override string LegendTheory => "Teoría (familia normal)";

    /// <inheritdoc />
    public override string SliceEmpty => "Aún no hay puntos cerca de x₀.";

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab13Snapshot snapshot, long points)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var sliceTheory = theory is { HasSliceTheory: true, SliceMean: { } mean }
            ? $", teoría {NumberFormat.RealSpoken(mean, Powers)}"
            : string.Empty;
        var slice = snapshot.SliceCount == 1 ? "1 punto" : $"{NumberFormat.Prose.Integer(snapshot.SliceCount)} puntos";

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} de {NumberFormat.Prose.Integer(points)} puntos. "
            + $"Covarianza {NumberFormat.EstimateSpoken(snapshot.Covariance, Powers)}, verdadera {NumberFormat.RealSpoken(theory.Covariance, Powers)}. "
            + $"Correlación r {NumberFormat.EstimateSpoken(snapshot.Correlation, Powers)}, ρ verdadera {NumberFormat.RealSpoken(theory.Correlation, Powers)}. "
            + $"{slice} en el corte, media de Y {NumberFormat.EstimateSpoken(snapshot.SliceMean, Powers)}{sliceTheory}.";
    }

    /// <inheritdoc />
    public override string StripPoints => "Puntos";

    /// <inheritdoc />
    public override string StripSlice => "En el corte";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Pares (X, Y) como diagrama de dispersión, con los histogramas de X y de Y en sus bordes, las elipses de "
        + "covarianza y la banda del corte";

    /// <inheritdoc />
    public override string SliceChartLabel =>
        "Histograma de Y para los puntos con X cerca de x₀, con la densidad teórica de la familia normal";

    /// <inheritdoc />
    public override string CanvasLabel => "Pares con sus histogramas marginales, e Y en el corte";

    /// <inheritdoc />
    public override string FamilyInProse(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "la familia normal",
        Lab13Family.StudentT => "la familia t de Student",
        Lab13Family.Mixture => "la familia de la mezcla",
        Lab13Family.Parabola => "la familia de la parábola",
        _ => throw Unknown(nameof(family), family),
    };

    /// <inheritdoc />
    public override string ChartSummary(long k, Lab13Parameters parameters, Estimate correlation, long sliceCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(correlation);
        var family = FamilyInProse(parameters.Family);
        var rho = NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation);
        var closing = EllipsesSentence(parameters) + IndependentSentence(parameters);

        if (k < 1)
        {
            return $"Aún no hay puntos: se dibuja el diagrama de dispersión vacío de {family}, con ρ verdadera = {rho}."
                + closing;
        }

        var pairs = k == 1 ? "1 par" : $"{NumberFormat.Prose.Integer(k)} pares";
        var r = correlation.IsDefined ? NumberFormat.Prose.Real(correlation.Value) : NumberFormat.Undefined;
        var centre = NumberFormat.Prose.Real(parameters.SliceCentre * parameters.ScaleX, 3);
        var below = sliceCount switch
        {
            0 => $"Debajo, aún no hay puntos con X cerca de {centre}.",
            1 => $"Debajo, el histograma de Y para 1 punto con X cerca de {centre}.",
            _ => $"Debajo, el histograma de Y para los {NumberFormat.Prose.Integer(sliceCount)} puntos con X cerca de {centre}.",
        };

        return $"{pairs} (X, Y) de {family}, con ρ verdadera = {rho}, σₓ = {NumberFormat.Prose.Plain(parameters.ScaleX)} "
            + $"y σᵧ = {NumberFormat.Prose.Plain(parameters.ScaleY)}, con correlación muestral r = {r} y los histogramas "
            + $"de X y de Y arriba y a la derecha. {below}{closing}";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Demasiados puntos para calcularlos de antemano: se calculan {NumberFormat.Prose.Integer(parameters.Points)} "
            + $"puntos en tu navegador. Mientras tanto se muestran los ejes de {FamilyInProse(parameters.Family)}, "
            + $"con ρ verdadera = {NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation)}."
            + EllipsesSentence(parameters) + IndependentSentence(parameters);
    }

    /// <inheritdoc />
    public override string EllipsesSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters is { Family: Lab13Family.Normal, ShowsEllipses: true }
            ? " Las elipses de covarianza discontinuas contienen alrededor del 39 % y del 86 % de los pares."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string IndependentSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.IndependentView
            ? " Se muestra el par independiente (Z₁, Z₂); la covarianza, r y las matrices siguen leyendo los pares "
                + "correlacionados."
            : string.Empty;
    }

    /// <inheritdoc />
    public override string LegendScatterGroup => "Dispersión";

    /// <inheritdoc />
    public override string LegendPoints => "Pares (puntos)";

    /// <inheritdoc />
    public override string LegendSlicePoints => "Pares en el corte";

    /// <inheritdoc />
    public override string LegendBand => "Banda del corte (sombreada)";

    /// <inheritdoc />
    public override string LegendMarginals => "Histogramas de X y de Y";

    /// <inheritdoc />
    public override string LegendEllipses => "Elipses de covarianza, alrededor del 39 % y del 86 % (discontinuas)";

    /// <inheritdoc />
    public override string LegendSliceGroup => "Corte";

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
