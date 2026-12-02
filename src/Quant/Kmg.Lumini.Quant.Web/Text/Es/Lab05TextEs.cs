using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB05's UI strings in Spanish: written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab05TextEs : Lab05Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Contrasta una hipótesis sobre una media muestra tras muestra, cuenta con qué frecuencia se rechaza aun así "
        + "una hipótesis verdadera y descubre qué significan el nivel de significación, la potencia y las familias de "
        + "contrastes.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Los contrastes de significación, tal como los expuso Ronald Fisher en su libro de 1925 para investigadores, "
        + "planteaban una sola pregunta: ¿serían sorprendentes los datos si una hipótesis fuera cierta? Una "
        + "probabilidad lo bastante pequeña contaba en contra de la hipótesis. Pero un contraste construido solo así "
        + "no dice nada de lo que ocurre cuando la hipótesis es falsa, y distintos contrastes de la misma hipótesis "
        + "podían discrepar, sin más regla para elegir entre ellos que el criterio del estadístico sobre lo que era "
        + "razonable.",
        "Jerzy Neyman y Egon Pearson, hijo de Karl Pearson, buscaron una respuesta desde finales de la década de "
        + "1920, por carta y en visitas entre Varsovia y Londres. En su artículo de 1933 un contraste puede "
        + "equivocarse de dos maneras: rechazar una hipótesis verdadera, cuya tasa fija de antemano el nivel de "
        + "significación, y mantener una falsa. La potencia de un contraste es su probabilidad de rechazar cuando es "
        + "cierta una alternativa dada. Su lema muestra qué contraste tiene la mayor potencia para un nivel de "
        + "significación dado, comparando la verosimilitud de los datos bajo cada hipótesis.",
        "Su marco se convirtió en la base de la planificación de experimentos, desde elegir una muestra lo bastante "
        + "grande para la potencia deseada hasta los ensayos clínicos que fijan ambas tasas de error antes de empezar. "
        + "Fisher lo rechazó, y la disputa entre las dos visiones duró décadas; hoy los libros de texto suelen "
        + "mezclarlas. El laboratorio realiza muchos contrastes de la misma hipótesis, de modo que se ve cómo la "
        + "proporción de rechazos falsos coincide con el nivel de significación cuando no hay efecto, y cómo la "
        + "potencia aumenta con más datos.",
    ];

    /// <inheritdoc />
    public override string WhatYouSee =>
        "Cada réplica extrae n observaciones nuevas de una población normal N(μ, σ²) y contrasta la hipótesis "
        + "H₀: μ = μ₀, con σ conocida. El gráfico grande reúne como barras los estadísticos de contraste Z de todos los "
        + "contrastes hasta ahora, frente a la curva discontinua N(0, 1) que sigue Z cuando H₀ es cierta y la curva "
        + "punteada N(Δ, 1) que sigue con la μ verdadera. Las colas sombreadas más allá de los valores críticos "
        + "±z₁₋α/₂ son las regiones de rechazo: un contraste cuyo Z cae allí rechaza H₀. La curva de potencia de "
        + "debajo da la probabilidad de rechazo para cada media verdadera, con la μ actual marcada por su tasa "
        + "empírica de rechazo. El gráfico de familias agrupa contrastes consecutivos en familias de m y rellena cada "
        + "familia que tiene al menos un rechazo. Junto a los gráficos, cada lectura aparece al lado de su teoría.";

    /// <inheritdoc />
    public override string TheoryLead =>
        "Extrae n observaciones independientes de una distribución normal con media μ y desviación típica conocida σ, "
        + "y contrasta la hipótesis H₀: μ = μ₀. El estadístico Z = √n·(x̄ − μ₀)/σ sigue la normal estándar N(0, 1) "
        + "cuando H₀ es cierta, y N(Δ, 1) con Δ = √n·(μ − μ₀)/σ cuando no lo es. El contraste bilateral de nivel α "
        + "rechaza H₀ cuando |Z| > z₁₋α/₂, el valor crítico; para α = 0.05 es aproximadamente 1.96.";

    /// <inheritdoc />
    public override string TheoryPower =>
        "La potencia es la probabilidad de rechazar H₀ cuando es falsa. Con α fijo depende solo de "
        + "Δ = √n·(μ − μ₀)/σ: un efecto mayor, más observaciones o una σ menor alejan N(Δ, 1) de H₀ y la aumentan. "
        + "Los valores de referencia de Cohen llaman pequeño a un efecto d = (μ − μ₀)/σ de 0.2, mediano a uno de 0.5 y grande "
        + "a uno de 0.8; con n = 25 y α = 0.05 su potencia es aproximadamente 0.17, 0.71 y 0.98. En μ = μ₀ la curva "
        + "de potencia toca α: ahí todo rechazo es falso.";

    /// <inheritdoc />
    public override string TheoryFamilies =>
        "Un contraste y muchos contrastes. α es el nivel de un solo contraste: cuando H₀ es cierta, un único contraste "
        + "la rechaza con probabilidad α. Realiza m contrastes independientes de hipótesis verdaderas y la "
        + "probabilidad de que al menos uno de ellos rechace es 1 − (1 − α)ᵐ - aproximadamente 0.64 para 20 "
        + "contrastes con α = 0.05. En una familia de contrastes un rechazo falso es la regla y no la excepción, y por "
        + "eso existen las correcciones: la de Bonferroni, por ejemplo, contrasta cada hipótesis al nivel α/m.";

    /// <inheritdoc />
    public override string TheoryPValue =>
        "El valor p de un contraste, 2·Φ(−|Z|), es la probabilidad, si H₀ fuera cierta, de obtener un estadístico al "
        + "menos tan alejado de 0 como el observado. El contraste rechaza exactamente cuando p < α. Un valor p no es "
        + "la probabilidad de que H₀ sea cierta. Cuando H₀ es cierta, p puede caer con igual probabilidad en cualquier "
        + "punto entre 0 y 1, así que un valor p por debajo de 0.05 aparece por puro azar en aproximadamente uno de "
        + "cada veinte contrastes.";

    /// <inheritdoc />
    public override string TheoryNewSample =>
        "Cada réplica es un contraste nuevo sobre una muestra nueva: sus n observaciones son solo suyas y nunca se "
        + "comparten con otra réplica, así que las tasas cuentan experimentos separados. Contrastar una y otra vez una "
        + "misma muestra que crece hasta que se rechace - lo que se llama «espiar» los datos - es un procedimiento "
        + "distinto, y su tasa de rechazos falsos es mayor que α.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryPower, TheoryFamilies, TheoryPValue, TheoryNewSample];

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Las tasas son proporciones a largo plazo. Con r contrastes, la tasa de rechazo oscila alrededor de su teoría "
        + "en aproximadamente √(p(1 − p)/r): con r = 1 000 y α = 0.05 eso es aproximadamente 0.007, así que una "
        + "ejecución que termina en 0.043 o en 0.058 es normal. Con 50 familias de 20, la proporción de familias "
        + "oscila en aproximadamente 0.07.",
        "No rechazar H₀ no demuestra que sea cierta. El contraste controla con qué frecuencia se rechaza una H₀ "
        + "verdadera; cuando su potencia es baja, también mantiene una H₀ falsa la mayoría de las veces.",
        "Cambiar n amplía la propia muestra de cada réplica en lugar de extraer una nueva, así que la imagen cambia "
        + "con suavidad. Para un n dado, los R contrastes son independientes entre sí, pero los contrastes que ves con "
        + "n = 25 y con n = 50 comparten extracciones y no son repeticiones independientes unos de otros.",
        "El gráfico cubre un rango fijo de Z. Los contrastes que quedan fuera se cuentan en ◂ por debajo y por "
        + "encima ▸ y en todas las lecturas, no se descartan; con un efecto grande toda la muestra puede quedar fuera "
        + "del eje, y entonces casi todos los contrastes rechazan. Una barra que cruza un valor crítico se dibuja en "
        + "ambos colores, partida en la línea; los recuentos salen de la decisión propia de cada contraste.",
        "Solo cuentan las familias completas. Con r contrastes y tamaño de familia m hay ⌊r/m⌋ familias completas; "
        + "los contrastes posteriores a la última forman una familia incompleta, que se dibuja con línea discontinua "
        + "y queda fuera de la proporción de familias.",
        "Aquí μ se conoce solo para que el laboratorio pueda distinguir un rechazo falso de uno correcto. En la "
        + "práctica ves el resultado de un único contraste y no sabes de qué tipo es.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "no-effect" => "Sin efecto",
        "small-effect" => "Efecto pequeño (d = 0.2)",
        "medium-effect" => "Efecto mediano (d = 0.5)",
        "large-effect" => "Efecto grande (d = 0.8)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-false-rejections" => "Sin efecto, algunos rechazos",
        "try-family-of-20" => "Una familia de 20 contrastes",
        "try-small-effect" => "Un efecto pequeño se pasa por alto fácilmente",
        "try-grow-n" => "Más datos, más potencia",
        "try-alpha-tradeoff" => "Un α más estricto cuesta potencia",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-false-rejections" =>
            "Aquí μ = μ₀, así que H₀ es cierta y todo rechazo es falso. Aproximadamente el 5 % de los 1 000 contrastes "
            + "cae más allá de los valores críticos ±1.96, y la tasa de rechazos falsos se estabiliza cerca de "
            + "α = 0.05. Eso es lo que promete α: con qué frecuencia se rechaza una H₀ verdadera - no la probabilidad de "
            + "que un rechazo concreto sea erróneo.",
        "try-family-of-20" =>
            "Sigue sin haber efecto, ahora con 2 000 contrastes en 100 familias de 20. Cada contraste rechaza con "
            + "probabilidad 0.05, pero una familia tiene al menos un rechazo falso con probabilidad 1 − 0.95²⁰, "
            + "aproximadamente 0.64. Observa cómo la proporción de familias se estabiliza cerca de 0.64 mientras la "
            + "tasa por contraste se queda cerca de 0.05. Después arrastra «Tamaño de la familia m»: con m = 1 ambas "
            + "coinciden, y con m = 100 la teoría es aproximadamente 0.99.",
        "try-small-effect" =>
            "Ahora μ = 0.2, un efecto pequeño (d = 0.2), con 25 observaciones por contraste. La curva punteada está "
            + "solo una unidad a la derecha de H₀, y la potencia es aproximadamente 0.17: la mayoría de los contrastes "
            + "no detectan un efecto que existe de verdad. Un resultado no significativo no es evidencia de que no "
            + "haya efecto.",
        "try-grow-n" =>
            "El mismo efecto pequeño con 500 contrastes. Arrastra «Observaciones por réplica n» despacio de 25 a 200. "
            + "Δ = √n·(μ − μ₀)/σ crece, la curva punteada se aleja de H₀, la curva de potencia se estrecha y la "
            + "potencia sube de aproximadamente 0.17 a aproximadamente 0.81. Bajo H₀ la tasa de rechazos falsos se "
            + "quedaría en α para cualquier n.",
        "try-alpha-tradeoff" =>
            "Un efecto mediano (μ = 0.5, d = 0.5) con n = 25 tiene una potencia de aproximadamente 0.71 con α = 0.05. "
            + "Arrastra «Nivel de significación α» hasta 0.01: los valores críticos se desplazan de ±1.96 a ±2.58 y la "
            + "potencia cae a aproximadamente 0.47. Después pon «Media verdadera μ» en 0, igual a μ₀: ahora todo "
            + "rechazo es falso, y la tasa sigue a α.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "Media hipotética μ₀",
        Lab05.MuId => "Media verdadera μ",
        Lab05.SigmaId => "Desv. típica conocida σ",
        Lab05.ObservationsId => "Observaciones por réplica n",
        Lab05.AlphaId => "Nivel de significación α",
        Lab05.ReplicatesId => "Réplicas R",
        Lab05.FamilySizeId => "Tamaño de la familia m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab05.Mu0Id => "μ₀",
        Lab05.MuId => "μ",
        Lab05.SigmaId => "σ",
        Lab05.ObservationsId => "n",
        Lab05.AlphaId => "α",
        Lab05.ReplicatesId => "R",
        Lab05.FamilySizeId => "m",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string AlphaHelper(double criticalValue) =>
        $"Se rechaza H₀ si |Z| > {NumberFormat.Prose.Real(criticalValue)}";

    /// <inheritdoc />
    public override string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R debe ser como máximo {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: con R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"n puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R debe ser como máximo {NumberFormat.Prose.Integer(Lab05.WorkLimit)}: con n = {NumberFormat.Prose.Integer(observations)}, "
        + $"R puede ser como máximo {NumberFormat.Prose.Integer(max)}.";

    /// <inheritdoc />
    public override string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab05.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab05.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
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
    public override string NeedsOneReplicateForAFamily => "Necesita al menos 1 réplica para una familia.";

    /// <inheritdoc />
    public override string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicate,
        NeedsAtLeastObservations needs => $"Necesita al menos {NumberFormat.Prose.Integer(needs.Count)} réplicas.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string FamilyUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicateForAFamily,
        NeedsAtLeastObservations needs => $"Necesita al menos {NumberFormat.Prose.Integer(needs.Count)} réplicas para una familia.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Replicates => "Réplicas";

    /// <inheritdoc />
    public override string ReplicatesTooltip =>
        "Contrastes calculados hasta ahora, de R. Cada réplica extrae n observaciones nuevas y realiza un contraste.";

    /// <inheritdoc />
    public override string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + (total == 1 ? " réplica" : " réplicas");

    /// <inheritdoc />
    public override string FalseRejectionRate => "Tasa de rechazos falsos";

    /// <inheritdoc />
    public override string FalseRejectionRateTooltip =>
        "Proporción de los contrastes completados que rechazan H₀ aunque es cierta.";

    /// <inheritdoc />
    public override string EmpiricalPower => "Potencia empírica";

    /// <inheritdoc />
    public override string EmpiricalPowerTooltip =>
        "Proporción de los contrastes completados que rechazan H₀. Aquí H₀ es falsa, así que todo rechazo es correcto.";

    /// <inheritdoc />
    public override string RejectionRateName(bool isNullTrue) => isNullTrue ? FalseRejectionRate : EmpiricalPower;

    /// <inheritdoc />
    public override string RejectionRateTooltip(bool isNullTrue) =>
        isNullTrue ? FalseRejectionRateTooltip : EmpiricalPowerTooltip;

    /// <inheritdoc />
    public override string RejectionCounts(long rejections, long completed) =>
        NumberFormat.Progress(rejections, completed) + " rechazos";

    /// <inheritdoc />
    public override string AlphaTooltip =>
        "El nivel de significación: la probabilidad de que un contraste rechace una H₀ verdadera.";

    /// <inheritdoc />
    public override string Power => "Potencia";

    /// <inheritdoc />
    public override string PowerTooltip =>
        "La probabilidad de que un contraste rechace H₀ con la μ verdadera: Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ).";

    /// <inheritdoc />
    public override string RejectionTheoryName(bool isNullTrue) => isNullTrue ? Alpha : Power;

    /// <inheritdoc />
    public override string RejectionTheoryTooltip(bool isNullTrue) => isNullTrue ? AlphaTooltip : PowerTooltip;

    /// <inheritdoc />
    public override string FamiliesWithFalseRejection => "Familias con un rechazo falso";

    /// <inheritdoc />
    public override string FamiliesWithFalseRejectionTooltip =>
        "Proporción de las familias completas de m contrastes consecutivos en las que al menos un contraste rechaza "
        + "la H₀ verdadera. Una familia final con menos de m contrastes no se cuenta.";

    /// <inheritdoc />
    public override string FamiliesWithRejection => "Familias con al menos un rechazo";

    /// <inheritdoc />
    public override string FamiliesWithRejectionTooltip =>
        "Proporción de las familias completas de m contrastes consecutivos con al menos un rechazo. Una familia "
        + "final con menos de m contrastes no se cuenta.";

    /// <inheritdoc />
    public override string FamilyRateName(bool isNullTrue) => isNullTrue ? FamiliesWithFalseRejection : FamiliesWithRejection;

    /// <inheritdoc />
    public override string FamilyRateTooltip(bool isNullTrue) =>
        isNullTrue ? FamiliesWithFalseRejectionTooltip : FamiliesWithRejectionTooltip;

    /// <inheritdoc />
    public override string FamilyCounts(long familyRejections, long completeBlocks) =>
        NumberFormat.Progress(familyRejections, completeBlocks) + " familias";

    /// <inheritdoc />
    public override string ExpectedFamilyRateNullTooltip =>
        "La probabilidad de que al menos uno de m contrastes independientes rechace, cada uno con probabilidad α.";

    /// <inheritdoc />
    public override string ExpectedFamilyRatePower => "1 − (1 − potencia)ᵐ";

    /// <inheritdoc />
    public override string ExpectedFamilyRatePowerTooltip =>
        "La probabilidad de que al menos uno de m contrastes independientes rechace, cada uno con probabilidad igual "
        + "a la potencia.";

    /// <inheritdoc />
    public override string FamilyTheoryName(bool isNullTrue) => isNullTrue ? ExpectedFamilyRateNull : ExpectedFamilyRatePower;

    /// <inheritdoc />
    public override string FamilyTheoryTooltip(bool isNullTrue) =>
        isNullTrue ? ExpectedFamilyRateNullTooltip : ExpectedFamilyRatePowerTooltip;

    /// <inheritdoc />
    public override string LatestPValue => "Último valor p";

    /// <inheritdoc />
    public override string LatestPValueTooltip =>
        "El valor p del último contraste, 2·Φ(−|Z|). El contraste rechaza H₀ cuando |Z| > z₁₋α/₂, es decir, cuando "
        + "p < α. Los valores por debajo de 10⁻⁹⁹ se muestran como < 1e−99.";

    /// <inheritdoc />
    public override string Rejected => "Rechazada";

    /// <inheritdoc />
    public override string NotRejected => "No rechazada";

    /// <inheritdoc />
    public override string Decision(bool rejected) => rejected ? Rejected : NotRejected;

    /// <inheritdoc />
    public override string PValue(double p) => p < PValueFloor ? BelowPValueFloor : NumberFormat.Real(p);

    /// <inheritdoc />
    public override string PValueSpoken(double p) =>
        p < PValueFloor ? "menos de 1 por 10 elevado a menos 99" : Spoken(p);

    /// <inheritdoc />
    public override string ReadoutAnnouncement(Lab05Snapshot snapshot, long replicates, bool? latestRejected)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var isNullTrue = theory.IsNullTrue;

        var rateCounts = snapshot.RejectionRate.IsDefined
            ? $", {RejectionCounts(snapshot.Rejections, snapshot.Completed)}"
            : string.Empty;
        var familyCounts = snapshot.FamilyRate.IsDefined
            ? $", {FamilyCounts(snapshot.FamilyRejections, snapshot.CompleteBlocks)}"
            : string.Empty;
        var p = snapshot.LatestPValue.IsDefined ? PValueSpoken(snapshot.LatestPValue.Value) : NumberFormat.Undefined;
        var decision = snapshot.LatestPValue.IsDefined && latestRejected is { } rejected
            ? ", " + Decision(rejected).ToLowerInvariant()
            : string.Empty;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{RejectionRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.RejectionRate, Powers)}{rateCounts}, "
            + $"{RejectionTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedRejectionRate, Powers)}. "
            + $"{FamilyRateName(isNullTrue)} {NumberFormat.EstimateSpoken(snapshot.FamilyRate, Powers)}{familyCounts}, "
            + $"{FamilyTheoryName(isNullTrue)} {NumberFormat.RealSpoken(theory.ExpectedFamilyRate, Powers)}. "
            + $"{LatestPValue} {p}{decision}.";
    }

    /// <inheritdoc />
    public override string StripFalseRejections => "Rechazos falsos | α";

    /// <inheritdoc />
    public override string StripPower => "Potencia | teoría";

    /// <inheritdoc />
    public override string StripRate(bool isNullTrue) => isNullTrue ? StripFalseRejections : StripPower;

    /// <inheritdoc />
    public override string StripFamilies => "Familias | teoría";

    /// <inheritdoc />
    public override string StageChartLabel =>
        "Histograma de los estadísticos de contraste Z con las distribuciones nula y verdadera y las regiones de rechazo";

    /// <inheritdoc />
    public override string PowerChartLabel =>
        "Curva de potencia: la probabilidad de rechazo para cada media verdadera μ, con la tasa empírica en la μ actual";

    /// <inheritdoc />
    public override string FamiliesChartLabel =>
        "Familias de m contrastes consecutivos, rellenas cuando al menos un contraste rechaza";

    /// <inheritdoc />
    public override string CanvasLabel => "Estadísticos de contraste, la curva de potencia y familias de contrastes";

    /// <inheritdoc />
    public override string ChartSummary(
        long r, Lab05Parameters parameters, Lab05Theory theory, long rejections, long blocks, long familyRejections,
        int trueLabelBeyond = 0)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(r, parameters.Replicates);
        var mu0 = NumberFormat.Prose.Real(parameters.Mu0);
        var alpha = NumberFormat.Prose.Real(parameters.Alpha);
        var n = NumberFormat.Prose.Integer(parameters.Observations);
        var sigma = NumberFormat.Prose.Real(parameters.Sigma);
        var mu = NumberFormat.Prose.Real(parameters.Mu);
        var delta = NumberFormat.Prose.Real(theory.Delta);
        var c = NumberFormat.Prose.Real(theory.CriticalValue);
        var m = NumberFormat.Prose.Integer(parameters.FamilySize);
        var beyond = trueLabelBeyond != 0 ? $" (la distribución verdadera queda fuera del eje en Δ = {delta})" : string.Empty;

        if (r < 1)
        {
            return $"Aún no hay contrastes: {progress} contrastes de H₀: μ = {mu0} al nivel α = {alpha}, cada uno con {n} "
                + $"extracciones y σ = {sigma} conocida, mientras que la media verdadera es {mu}. Las curvas N(0, 1) y "
                + $"N(Δ, 1) con Δ = {delta}{beyond}, y las regiones de rechazo más allá de ±{c}; debajo, la curva de "
                + $"potencia y familias de {m} contrastes.";
        }

        var trueCurve = theory.IsNullTrue
            ? "que Z sigue aquí, ya que H₀ es cierta"
            : $"y la curva punteada N(Δ, 1) con Δ = {delta}{beyond}";
        var families = blocks < 1
            ? $"y todavía ninguna familia completa de {m} contrastes"
            : $"y {NumberFormat.Prose.Integer(blocks)} familias completas de {m} contrastes, "
                + $"{NumberFormat.Prose.Integer(familyRejections)} de ellas con al menos un rechazo";
        return $"{progress} contrastes de H₀: μ = {mu0} al nivel α = {alpha}, cada uno con {n} extracciones nuevas y "
            + $"σ = {sigma} conocida, mientras que la media verdadera es {mu}. Sus estadísticos Z como barras, frente a "
            + $"la curva discontinua N(0, 1) {trueCurve}, y las regiones de rechazo más allá de ±{c} sombreadas; "
            + $"{NumberFormat.Prose.Integer(rejections)} de {NumberFormat.Prose.Integer(r)} rechazan H₀. Debajo, la curva "
            + $"de potencia con la tasa empírica en μ, {families}.";
    }

    /// <inheritdoc />
    public override string AboveLevelSummary(long r, Lab05Parameters parameters, Lab05Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        return $"Demasiadas extracciones para calcularlas por adelantado: {NumberFormat.Prose.Progress(r, parameters.Replicates)} "
            + $"contrastes, cada uno con {NumberFormat.Prose.Integer(parameters.Observations)} extracciones al nivel "
            + $"α = {NumberFormat.Prose.Real(parameters.Alpha)}, se calculan en tu navegador. Mientras tanto se muestran "
            + "las curvas N(0, 1) y N(Δ, 1) con las regiones de rechazo más allá de "
            + $"±{NumberFormat.Prose.Real(theory.CriticalValue)}, y la curva de potencia.";
    }

    /// <inheritdoc />
    public override string LegendTestStatisticGroup => "Estadístico de contraste";

    /// <inheritdoc />
    public override string LegendBars => "Contrastes según su Z (barras rellenas)";

    /// <inheritdoc />
    public override string LegendRejectedPart => "Parte de una barra más allá de un valor crítico (rosa)";

    /// <inheritdoc />
    public override string LegendNullCurve => "Z bajo H₀, N(0, 1) (discontinua)";

    /// <inheritdoc />
    public override string LegendTrueCurve => "Z con la μ verdadera, N(Δ, 1) (punteada)";

    /// <inheritdoc />
    public override string LegendRegion => "Región de rechazo, área α bajo H₀ (sombreada)";

    /// <inheritdoc />
    public override string LegendCriticalValues => "Valores críticos ±z₁₋α/₂ (líneas finas)";

    /// <inheritdoc />
    public override string LegendLatest => "Último contraste (triángulo)";

    /// <inheritdoc />
    public override string LegendPowerGroup => "Curva de potencia";

    /// <inheritdoc />
    public override string LegendPowerCurve => "Potencia para cada μ verdadera (discontinua)";

    /// <inheritdoc />
    public override string LegendPowerRing => "Potencia en la μ actual (anillo)";

    /// <inheritdoc />
    public override string LegendEmpiricalDot => "Tasa empírica de rechazo en la μ actual (punto relleno)";

    /// <inheritdoc />
    public override string LegendAlphaLine => "α (línea fina)";

    /// <inheritdoc />
    public override string LegendChevron => "μ fuera del gráfico (flecha)";

    /// <inheritdoc />
    public override string LegendFamiliesGroup => "Familias";

    /// <inheritdoc />
    public override string LegendFamilyRejected => "Familia con al menos un rechazo (rellena)";

    /// <inheritdoc />
    public override string LegendFamilyNotRejected => "Familia sin rechazos (contorno)";

    /// <inheritdoc />
    public override string LegendFamilyIncomplete => "Familia incompleta, no se cuenta (contorno discontinuo)";

    /// <inheritdoc />
    public override string LegendShareBar => "Proporción de familias (barra)";

    /// <inheritdoc />
    public override string LegendShareTheory => "Teoría 1 − (1 − p)ᵐ (marca discontinua)";

    /// <inheritdoc />
    public override string LegendShareRate => "Tasa de un contraste, α o potencia (marca fina)";

    /// <inheritdoc />
    public override string StageAxisX => "Estadístico de contraste Z";

    /// <inheritdoc />
    public override string StageAxisY => "Densidad";

    /// <inheritdoc />
    public override string PowerAxisX => "Media verdadera μ";

    /// <inheritdoc />
    public override string PowerAxisY => "P(rechazo)";

    /// <inheritdoc />
    public override string ShareBarLabel => "Proporción de familias";

    /// <inheritdoc />
    public override string PowerHeading => "Curva de potencia";

    /// <inheritdoc />
    public override string FamiliesHeading => "Familias de contrastes";

    /// <inheritdoc />
    public override string NullTrueLabel => "H₀ (cierta)";

    /// <inheritdoc />
    public override string TrueMuLabel => "μ verdadera";

    /// <inheritdoc />
    public override string TrueBeyondTemplate => "verdadera: Δ = {0}";

    /// <inheritdoc />
    public override string TrueBeyondLabel(double delta) =>
        TrueBeyondTemplate.Replace("{0}", NumberFormat.Prose.Real(delta), StringComparison.Ordinal);

    /// <inheritdoc />
    public override string RejectLabel => "Rechazar H₀";

    /// <inheritdoc />
    public override string PowerLabel => "potencia";

    /// <inheritdoc />
    public override string RateTickLabel(bool isNullTrue) => isNullTrue ? AlphaLabel : PowerLabel;

    /// <inheritdoc />
    public override string BeyondTemplate => "{0} contrastes fuera del eje";

    /// <inheritdoc />
    public override string BeyondOne => "1 contraste fuera del eje";

    /// <inheritdoc />
    public override string Beyond(long beyond) => beyond == 1 ? BeyondOne : Fill(BeyondTemplate, beyond);

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} por encima ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string LastFamiliesTemplate => "Últimas {0} de {1} familias";

    /// <inheritdoc />
    public override string LastFamilies(long shown, long completeBlocks) => Fill(LastFamiliesTemplate, shown, completeBlocks);

    /// <inheritdoc />
    public override string AllFamiliesTemplate => "{0} familias";

    /// <inheritdoc />
    public override string AllFamilies(long completeBlocks) => Fill(AllFamiliesTemplate, completeBlocks);

    /// <inheritdoc />
    public override string NoFamilyPossibleTemplate =>
        "Ninguna familia completa: con R = {0} réplicas no se alcanza el tamaño de familia m = {1}.";

    /// <inheritdoc />
    public override string NoFamilyPossible(long replicates, long familySize) =>
        Fill(NoFamilyPossibleTemplate, replicates, familySize);

    /// <inheritdoc />
    public override string NoFamilyYetTemplate =>
        "Aún no hay ninguna familia completa: la primera se completa en la réplica {0}.";

    /// <inheritdoc />
    public override string NoFamilyYet(long familySize) => Fill(NoFamilyYetTemplate, familySize);

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeras {0} de {1} réplicas";

    // A p-value at or above the floor as assistive technology reads it: the real in fixed
    // notation, or for E notation "2.972 por 10 elevado a menos 6" (DEC-57: never an "e").
    private static string Spoken(double p)
    {
        var text = NumberFormat.Real(p);
        var e = text.IndexOf('e', StringComparison.Ordinal);
        if (e < 0)
        {
            return text;
        }

        var exponent = text[(e + 1)..];
        return text[..e] + " por 10 elevado a "
            + (exponent.StartsWith(NumberFormat.Minus) ? "menos " + exponent[1..] : exponent);
    }

    // A canvas template filled as the module fills it, each number by plainProse() (DEC-183).
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
