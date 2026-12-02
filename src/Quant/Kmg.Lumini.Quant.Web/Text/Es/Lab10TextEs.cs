using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// LAB10's UI strings in Spanish (spec Q-060, R11): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The essay is translated and the
/// citation kept as published (DEC-445); symbols and numbers stay as in English.
/// </summary>
public sealed class Lab10TextEs : Lab10Text
{
    /// <inheritdoc />
    public override string PowerOfTenSpoken => "{0} por 10 elevado a {1}";

    /// <inheritdoc />
    public override string NegativePowerOfTenSpoken => "{0} por 10 elevado a menos {1}";

    /// <inheritdoc />
    public override string Description =>
        "Valora una opción europea con la fórmula de Black–Scholes, comprueba el precio por Monte Carlo bajo la medida "
        + "neutral al riesgo y observa con qué fidelidad una cobertura delta replica la opción cuando solo puede operar "
        + "en fechas discretas.";

    /// <inheritdoc />
    public override IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Las opciones son antiguas, pero antes de 1973 nadie sabía decir cuánto debía costar una sin conjeturar a qué "
        + "ritmo se esperaba que creciera la acción y cuánto les desagradaba el riesgo a los inversores. Las fórmulas "
        + "anteriores, entre ellas la de Paul Samuelson para los warrants, necesitaban ambas cosas. Fischer Black y Myron "
        + "Scholes trabajaron en el problema desde finales de la década de 1960, y al principio las revistas rechazaron "
        + "su artículo; el Journal of Political Economy lo publicó en 1973, el año en que el Chicago Board Options "
        + "Exchange abrió como la primera bolsa de opciones sobre acciones cotizadas.",
        "Su idea clave fue que la opción se puede replicar. Mantener cierto número de acciones, ajustado de forma "
        + "continua a medida que se mueve el precio, y pedir prestado o prestar el resto forma una cartera que paga "
        + "exactamente lo mismo que la opción. Si la réplica y la opción costaran cantidades distintas, comprar una y "
        + "vender la otra daría un beneficio sin riesgo, así que el precio de la opción es el coste de la réplica. Ese "
        + "precio depende de la volatilidad de la acción, pero no de su rentabilidad esperada. Robert Merton dio otra "
        + "derivación ese mismo año y la generalizó.",
        "Los operadores adoptaron la fórmula con rapidez, y en pocos años muchos llevaban calculadoras programadas con "
        + "ella. El crac de 1987 mostró su límite: una sola volatilidad ya no ajustaba las opciones de todos los precios "
        + "de ejercicio, el problema que aborda el laboratorio Dupire y la volatilidad local. Merton y Scholes recibieron "
        + "el Premio de Ciencias Económicas en memoria de Alfred Nobel en 1997; Black había muerto en 1995. El "
        + "laboratorio valora una call con la fórmula y por Monte Carlo, y ejecuta la propia réplica, de modo que se ve "
        + "cómo el error de la cobertura se reduce al rebalancearla con más frecuencia.",
    ];

    /// <inheritdoc />
    public override string PaperEquations =>
        "El modelo del artículo y su ecuación: bajo la medida del mundo real P la acción tiene deriva μ y volatilidad σ, "
        + "y el valor V(t, S) de cualquier opción sobre ella resuelve la ecuación de Black–Scholes, con el pago como su "
        + "valor al vencimiento. μ no aparece en la ecuación: la cobertura que conduce a ella cancela el movimiento de la "
        + "acción, deriva incluida.";

    /// <inheritdoc />
    public override string PriceTab => "Precio";

    /// <inheritdoc />
    public override string MonteCarloTab => "Monte Carlo";

    /// <inheritdoc />
    public override string HedgingTab => "Cobertura";

    /// <inheritdoc />
    public override string TabLabel(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => PriceTab,
        Lab10Tab.MonteCarlo => MonteCarloTab,
        Lab10Tab.Hedging => HedgingTab,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override string ExpiredCaption => "Al vencimiento el valor es el pago.";

    /// <inheritdoc />
    public override string NoDiffusionCaption =>
        "Sin volatilidad el precio al vencimiento es seguro: el valor es su pago, descontado a r.";

    /// <inheritdoc />
    public override string TerminalNoDiffusionCaption => "Sin volatilidad todas las trayectorias terminan en S₀e^{bT}.";

    /// <inheritdoc />
    public override string UnderPCaption => "Pago esperado descontado bajo P: no es el precio libre de arbitraje.";

    /// <inheritdoc />
    public override string WhatYouSeePrice =>
        "La curva es el valor de Black–Scholes de la opción para cada precio spot entre un cuarto del precio de "
        + "ejercicio y el doble del precio de ejercicio, con los demás parámetros tal como están. La línea discontinua es "
        + "el pago al vencimiento; cuando T baja a 0 la curva se hunde sobre ella. El marcador es el valor en el precio "
        + "spot actual S₀. La marca del eje spot señala Ke⁻ʳᵀ, el precio de ejercicio descontado a hoy.";

    /// <inheritdoc />
    public override string WhatYouSeeMonteCarlo =>
        "Cada trayectoria extrae del modelo un precio al vencimiento S_T y paga la opción sobre él. El gráfico superior "
        + "muestra el pago descontado medio a medida que se acumulan trayectorias, en escala logarítmica, dentro de la "
        + "banda en la que cae el 95 % de esos promedios, frente al precio de Black–Scholes. El histograma muestra dónde "
        + "terminaron las trayectorias, frente a la densidad lognormal.";

    /// <inheritdoc />
    public override string WhatYouSeeHedging =>
        "Las filas superiores siguen la trayectoria 1, un precio simulado bajo la medida del mundo real P: el precio; el "
        + "valor de la cobertura, la prima recibida por la opción invertida en Δ acciones y efectivo y rebalanceada con "
        + "la frecuencia elegida, frente al valor de modelo de la opción; y la delta Δ mantenida. Debajo, el error de "
        + "cobertura sobre las M trayectorias: el valor de la cobertura menos el de la opción. El gráfico pequeño compara "
        + "la dispersión de ese error para las cuatro frecuencias con una regla aproximada.";

    /// <inheritdoc />
    public override string WhatYouSee(Lab10Tab tab) => tab switch
    {
        Lab10Tab.Price => WhatYouSeePrice,
        Lab10Tab.MonteCarlo => WhatYouSeeMonteCarlo,
        Lab10Tab.Hedging => WhatYouSeeHedging,
        _ => throw Unknown(nameof(tab), tab),
    };

    /// <inheritdoc />
    public override string TheoryLead =>
        "Bajo la medida neutral al riesgo Q todo activo crece en promedio a la tasa libre de riesgo r, así que el precio de una "
        + "opción es su pago esperado bajo Q, descontado a r. La rentabilidad esperada μ de la medida del mundo real P no "
        + "interviene nunca: la cobertura elimina el riesgo que μ remuneraría.";

    /// <inheritdoc />
    public override string TheoryMu =>
        "Cambia μ en la pestaña «Precio»: no se mueve nada. Bajo P con μ ≠ r, el promedio de Monte Carlo converge a otro "
        + "número, el pago esperado descontado bajo P. No es un precio: una opción vendida a ese valor podría cubrirse "
        + "obteniendo un beneficio sin riesgo.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Theory => [TheoryMu];

    /// <inheritdoc />
    public override string TheoryHedging =>
        "Black y Scholes valoraron la opción construyéndola con acciones y efectivo, rebalanceados de forma continua. "
        + "Las coberturas reales operan en fechas discretas, así que queda un error residual; su dispersión cae "
        + "aproximadamente como uno entre la raíz cuadrada del número de rebalanceos, y solo la negociación continua lo "
        + "elimina. Con costes de transacción cada operación paga, así que el error medio se hunde por debajo de cero, y "
        + "más cuanto más a menudo opera la cobertura. Valorar y cubrir con una volatilidad σₕ distinta de la verdadera σ "
        + "aleja el error medio de cero: por encima cuando σₕ es demasiado alta, por debajo cuando es demasiado baja.";

    /// <inheritdoc />
    public override IReadOnlyList<string> HedgingTheory => [TheoryHedging];

    /// <inheritdoc />
    public override string HedgeReferenceNote => "Con la vega en la σ verdadera y n el número de rebalanceos.";

    /// <inheritdoc />
    public override IReadOnlyList<string> Caveats { get; } =
    [
        "Opciones europeas sobre una sola acción sin dividendos; r y σ constantes.",
        "La banda de Monte Carlo es donde cae el 95 % de los promedios de n trayectorias; la traza sale de ella "
        + "aproximadamente una vez de cada veinte.",
        "Griegas: vega por punto porcentual de σ, theta por año (y por día natural).",
    ];

    /// <inheritdoc />
    public override IReadOnlyList<string> HedgingCaveats { get; } =
    [
        "El valor de modelo usa σₕ: quien cubre valora la opción con su propio modelo.",
        "El error antes del vencimiento es el valor de la cobertura menos el valor de modelo; al vencimiento se mide "
        + "frente al pago.",
        "La referencia es la aproximación de Kamal y Derman para una opción cerca del dinero, cubierta con la volatilidad "
        + "verdadera y sin costes; en otros casos es más tosca.",
        "Los costes se pagan en cada operación, incluida la primera compra de Δ₀ acciones; las acciones mantenidas al "
        + "vencimiento no se venden, así que entonces no se paga ningún coste.",
        "Solo se dibuja la trayectoria 1; el histograma y las lecturas cuentan las M trayectorias.",
    ];

    /// <inheritdoc />
    public override string PresetLabel(string id) => id switch
    {
        "at-the-money" => "En el dinero (S₀ = K = 100)",
        "in-the-money" => "Dentro del dinero (S₀ = 120)",
        "out-of-the-money" => "Fuera del dinero (S₀ = 80)",
        "high-volatility" => "Volatilidad alta (σ = 60 %)",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisTitle(string id) => id switch
    {
        "try-mu-moves-nothing" => "La rentabilidad esperada no importa",
        "try-near-expiry" => "Cerca del vencimiento",
        "try-parity" => "Calls y puts van ligadas",
        "try-monte-carlo-converges" => "Los promedios encuentran el precio",
        "try-wrong-measure" => "La medida equivocada",
        "try-deep-out-of-the-money" => "Pagos raros, estimación ruidosa",
        "try-hedge-weekly" => "Una cobertura semanal",
        "try-hedge-daily" => "Operar más, fallar menos",
        "try-wrong-hedge-volatility" => "Cubrir con la volatilidad equivocada",
        "try-costs" => "Los costes empujan en sentido contrario",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string TryThisText(string id) => id switch
    {
        "try-mu-moves-nothing" =>
            "μ está en 25 %. Llévala a cualquier valor entre −20 % y 30 %: el precio, las griegas y la curva no se "
            + "mueven. El precio de la opción no depende de la rentabilidad esperada de la acción.",
        "try-near-expiry" =>
            "T = 0.05, unos 18 días. La curva se pega al pago salvo cerca del precio de ejercicio, donde Gamma Γ es varias "
            + "veces mayor que con T = 1. Vuelve a subir T hasta 1 y observa cómo la curva se separa del pago.",
        "try-parity" =>
            "El mismo contrato como put. La lectura de paridad compara C − P con S₀ − Ke⁻ʳᵀ: la diferencia se queda en el "
            + "nivel del redondeo muevas lo que muevas.",
        "try-monte-carlo-converges" =>
            "20" + Nbsp + "000 trayectorias bajo Q. El promedio acumulado divaga al principio y luego se asienta dentro de "
            + "la banda alrededor del precio de Black–Scholes; el error estándar cae como 1/√n.",
        "try-wrong-measure" =>
            "Las mismas trayectorias bajo P con μ = 20 %. El promedio sigue convergiendo, pero al pago esperado descontado "
            + "bajo P, muy por encima del precio de Black–Scholes. Ese número no es un precio: una opción vendida a ese "
            + "valor podría cubrirse obteniendo un beneficio sin riesgo.",
        "try-deep-out-of-the-money" =>
            "Una call con precio de ejercicio 160 y S₀ = 100. Solo alrededor de una trayectoria de cada cien termina "
            + "dentro del dinero, así que la estimación se apoya en unos pocos cientos de trayectorias y su error estándar "
            + "es grande comparado con el precio.",
        "try-hedge-weekly" =>
            "100 vendedores de la misma opción la cubren cada uno semanalmente a lo largo de su propia trayectoria de "
            + "precios bajo P. Los errores se centran cerca de 0, con una dispersión próxima a la regla aproximada y "
            + "pequeña comparada con la prima.",
        "try-hedge-daily" =>
            "Las mismas trayectorias cubiertas a diario: unas cinco veces más operaciones, y la dispersión del error cae a "
            + "menos de la mitad. Solo la negociación continua la eliminaría.",
        "try-wrong-hedge-volatility" =>
            "Quien cubre valora y cubre con σₕ = 30 % mientras la acción se mueve con σ = 20 %. El error medio se aleja de "
            + "0, aquí hacia arriba, porque la opción resultó más barata de lo que suponía quien cubre. Pon σₕ por debajo "
            + "de σ para ver lo contrario.",
        "try-costs" =>
            "Cobertura diaria con un coste de 0.5 % en cada operación. El error medio se hunde muy por debajo de 0, porque "
            + "cada operación paga, y la dispersión también aumenta. Prueba semanal o mensual: menos operaciones cuestan "
            + "menos, pero cada una falla más.",
        _ => throw Unknown(nameof(id), id),
    };

    /// <inheritdoc />
    public override string MonteCarloUnderQHeading => "Monte Carlo bajo Q";

    /// <inheritdoc />
    public override string MonteCarloUnderPHeading => "Monte Carlo bajo P";

    /// <inheritdoc />
    public override string HedgingHeading => "Cobertura delta bajo P";

    /// <inheritdoc />
    public override string SameAsSigma => "Igual que σ";

    /// <inheritdoc />
    public override string RebalancingLabel(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "Diario",
        Lab10Rebalancing.Weekly => "Semanal",
        Lab10Rebalancing.Monthly => "Mensual",
        Lab10Rebalancing.Quarterly => "Trimestral",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    /// <inheritdoc />
    public override string MuMovesNothingOnPrice => "No mueve nada en esta pestaña.";

    /// <inheritdoc />
    public override string MuMovesNothingUnderQ => "No mueve nada bajo Q.";

    /// <inheritdoc />
    public override string OptionLabel(OptionType type) => type switch
    {
        OptionType.Call => "Call",
        OptionType.Put => "Put",
        _ => throw Unknown(nameof(type), type),
    };

    /// <inheritdoc />
    public override string MeasureLabel(Lab10Measure measure) => measure switch
    {
        Lab10Measure.Q => "Q (neutral al riesgo)",
        Lab10Measure.P => "P (mundo real)",
        _ => throw Unknown(nameof(measure), measure),
    };

    /// <inheritdoc />
    public override string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab10.TabId => "Pestaña",
        Lab10.TypeId => "Opción",
        Lab10.SpotId => "Precio spot S₀",
        Lab10.StrikeId => "Precio de ejercicio K",
        Lab10.MaturityId => "Vencimiento T (años)",
        Lab10.RateId => "Tipo de interés r (%)",
        Lab10.VolatilityId => "Volatilidad σ (%)",
        Lab10.DriftId => "Rentabilidad esperada μ (%)",
        Lab10.PathsId => "Trayectorias N",
        Lab10.MeasureId => "Medida",
        Lab10.HedgePathsId => "Trayectorias M",
        Lab10.RebalancingId => "Rebalanceo",
        Lab10.HedgeVolatilityChoiceId => "Volatilidad de cobertura",
        Lab10.HedgeVolatilityId => "Volatilidad de cobertura σₕ (%)",
        Lab10.CostId => "Coste de transacción κ (%)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab10.SpotId => "S₀",
        Lab10.StrikeId => "K",
        Lab10.MaturityId => "T",
        Lab10.RateId => "r",
        Lab10.VolatilityId => "σ",
        Lab10.DriftId => "μ",
        Lab10.PathsId => "N",
        Lab10.HedgePathsId => "M",
        Lab10.HedgeVolatilityId => "σₕ",
        Lab10.CostId => "κ",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <inheritdoc />
    public override string WorkWarning(long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"N = {NumberFormat.Prose.WorkTotal(paths)} trayectorias";
    }

    /// <inheritdoc />
    public override string HedgeWorkWarning(long paths, long steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        return $"M × n = {NumberFormat.Prose.WorkTotal(paths * steps)} pasos de trayectoria";
    }

    /// <inheritdoc />
    public override string PathsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " trayectoria" : " trayectorias");

    /// <inheritdoc />
    public override string NeedsTimeAndVolatility => "Requiere T > 0 y σ > 0.";

    /// <inheritdoc />
    public override string NeedsOnePath => "Requiere al menos 1 trayectoria.";

    /// <inheritdoc />
    public override string NeedsTwoPaths => "Requiere al menos 2 trayectorias.";

    /// <inheritdoc />
    public override string HedgingDisabled => "La cobertura requiere un vencimiento T > 0 y una volatilidad σ > 0.";

    /// <inheritdoc />
    public override string HedgingDisabledReason => NeedsTimeAndVolatility;

    /// <inheritdoc />
    public override string PayoffsNoSpread =>
        "Los pagos descontados no tienen dispersión: todas las trayectorias pagan lo mismo.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NoTimeOrVolatility => NeedsTimeAndVolatility,
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePath,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        NoSpread => PayoffsNoSpread,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string Price => "Precio";

    /// <inheritdoc />
    public override string PriceTooltip => "Valor de Black–Scholes en S₀.";

    /// <inheritdoc />
    public override string Delta => "Delta Δ";

    /// <inheritdoc />
    public override string Gamma => "Gamma Γ";

    /// <inheritdoc />
    public override string Vega => "Vega (por 1 % de σ)";

    /// <inheritdoc />
    public override string Theta => "Theta Θ (por año)";

    /// <inheritdoc />
    public override string ThetaPerCalendarDay(string thetaPerDay) => $"{thetaPerDay} por día natural";

    /// <inheritdoc />
    public override string Parity => "Paridad put–call";

    /// <inheritdoc />
    public override string ParityDifference(string difference) => $"diferencia {difference}";

    /// <inheritdoc />
    public override string Paths => "Trayectorias";

    /// <inheritdoc />
    public override string Estimate => "Estimación";

    /// <inheritdoc />
    public override string PlusMinusStandardError => "± SE";

    /// <inheritdoc />
    public override string ExpectedUnderP => "Esperado bajo P";

    /// <inheritdoc />
    public override string StandardError => "Error estándar";

    /// <inheritdoc />
    public override string TheoryStandardError => "SE teórico";

    /// <inheritdoc />
    public override string Error => "Error";

    /// <inheritdoc />
    public override string ErrorDefinition => "|estimación − precio|";

    /// <inheritdoc />
    public override string StandardErrors(string z) => $"{z} errores estándar";

    /// <inheritdoc />
    public override string Time => "Tiempo";

    /// <inheritdoc />
    public override string PreviewTagWide => "Vista previa: primeros {0} de {1} pasos";

    /// <inheritdoc />
    public override string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " paso" : " pasos");

    /// <inheritdoc />
    public override string TimeProgress(double t, double maturity) => $"{Years(t)} / {Years(maturity)} años";

    /// <inheritdoc />
    public override string StepOfSteps(long k, long steps) =>
        $"paso {NumberFormat.Integer(k)} de {NumberFormat.Integer(steps)}";

    /// <inheritdoc />
    public override string Rebalances => "Rebalanceos";

    /// <inheritdoc />
    public override string Premium => "Prima V₀";

    /// <inheritdoc />
    public override string PremiumTooltip => "El precio del modelo con σₕ, recibido por la opción.";

    /// <inheritdoc />
    public override string MeanHedgeError => "Error medio de cobertura";

    /// <inheritdoc />
    public override string MeanHedgeErrorNote => "Cerca de 0 cuando σₕ = σ y no hay costes.";

    /// <inheritdoc />
    public override string HedgeErrorSpread => "Dispersión del error de cobertura";

    /// <inheritdoc />
    public override string HedgeErrorSpreadTarget => "≈ referencia al vencimiento";

    /// <inheritdoc />
    public override string PriceHeading => "Valor de la opción";

    /// <inheritdoc />
    public override string PriceAxisX => "Precio spot S";

    /// <inheritdoc />
    public override string PriceAxisY => "Valor de la opción";

    /// <inheritdoc />
    public override string ConvergenceHeading => "Estimación de Monte Carlo";

    /// <inheritdoc />
    public override string ConvergenceAxisX => "Trayectorias n";

    /// <inheritdoc />
    public override string ConvergenceAxisY => PriceAxisY;

    /// <inheritdoc />
    public override string PriceLineLabel => "Precio de Black–Scholes";

    /// <inheritdoc />
    public override string DistributionHeading => "Distribución de S_T";

    /// <inheritdoc />
    public override string DistributionAxisX => "Precio al vencimiento S_T";

    /// <inheritdoc />
    public override string DistributionAxisY => "Dens.";

    /// <inheritdoc />
    public override string BelowTemplate => "◂ {0} por debajo";

    /// <inheritdoc />
    public override string Below(long below) => Fill(BelowTemplate, below);

    /// <inheritdoc />
    public override string AboveTemplate => "{0} por encima ▸";

    /// <inheritdoc />
    public override string Above(long above) => Fill(AboveTemplate, above);

    /// <inheritdoc />
    public override string HedgePriceHeading => "Precio S";

    /// <inheritdoc />
    public override string HedgeTimeAxisX => "Tiempo t (años)";

    /// <inheritdoc />
    public override string HedgePriceAxisY => "Precio S";

    /// <inheritdoc />
    public override string HedgeValueHeading => "Valor de la cobertura y del modelo";

    /// <inheritdoc />
    public override string HedgeValueAxisY => "Valor";

    /// <inheritdoc />
    public override string HedgeDeltaHeading => "Delta Δ";

    /// <inheritdoc />
    public override string HedgeDeltaAxisY => "Delta Δ";

    /// <inheritdoc />
    public override string HedgeErrorHeading => "Error de cobertura";

    /// <inheritdoc />
    public override string HedgeErrorAxisX => "Error de cobertura e";

    /// <inheritdoc />
    public override string HedgeErrorAxisY => "Densidad";

    /// <inheritdoc />
    public override string SpreadHeading => "Dispersión frente a rebalanceos";

    /// <inheritdoc />
    public override string SpreadAxisX => "Rebalanceos";

    /// <inheritdoc />
    public override string SpreadAxisY => "Dispersión de e";

    /// <inheritdoc />
    public override string SpreadReferenceLabel => "≈ Kamal–Derman";

    /// <inheritdoc />
    public override string HedgeErrorCaptionAtMaturity => "Al vencimiento: el valor de la cobertura menos el pago.";

    /// <inheritdoc />
    public override string HedgeErrorCaptionBeforeTemplate =>
        "En t = {0} años: el valor de la cobertura menos el valor de modelo de la opción.";

    /// <inheritdoc />
    public override string HedgeErrorCaption(bool atMaturity, double t) =>
        atMaturity
            ? HedgeErrorCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, HedgeErrorCaptionBeforeTemplate, Years(t));

    /// <inheritdoc />
    public override string SpreadCaptionStart =>
        "En t = 0 todas las trayectorias tienen el mismo error, así que aún no hay dispersión.";

    /// <inheritdoc />
    public override string SpreadCaptionAtMaturity =>
        "Al vencimiento: la dispersión del error de cobertura frente al número de rebalanceos.";

    /// <inheritdoc />
    public override string SpreadCaptionSoFarTemplate =>
        "En t = {0} años: la dispersión hasta ahora, frente a los rebalanceos hasta ahora.";

    /// <inheritdoc />
    public override string SpreadCaptionReference =>
        "Discontinua: la regla aproximada de Kamal y Derman para la dispersión al vencimiento, cerca del dinero.";

    /// <inheritdoc />
    public override string SpreadCaption(int k, int steps, int paths, double t)
    {
        var first = paths < 2 ? NeedsTwoPaths
            : k <= 0 ? SpreadCaptionStart
            : k >= steps ? SpreadCaptionAtMaturity
            : string.Format(CultureInfo.InvariantCulture, SpreadCaptionSoFarTemplate, Years(t));
        return first + " " + SpreadCaptionReference;
    }

    /// <inheritdoc />
    public override string PriceChartLabel =>
        "Bajo Q (neutral al riesgo): valor de Black–Scholes de la opción frente al precio spot, con su pago al "
        + "vencimiento y el precio de ejercicio K";

    /// <inheritdoc />
    public override string PriceCanvasLabel => PriceChartLabel;

    /// <inheritdoc />
    public override string PriceReadoutCaption =>
        "Bajo Q (neutral al riesgo): precio de Black–Scholes, griegas y paridad put–call";

    /// <inheritdoc />
    public override string ConvergenceChartLabel(Lab10Measure measure) =>
        Lead(measure) + "estimación de Monte Carlo del valor de la opción tras cada número de trayectorias, en escala "
        + "logarítmica, con la banda ± 1.96 errores estándar y el precio de Black–Scholes"
        + (measure == Lab10Measure.P ? ", y el pago esperado descontado bajo P" : string.Empty);

    /// <inheritdoc />
    public override string DistributionChartLabel(Lab10Measure measure) =>
        Lead(measure) + "distribución del precio al vencimiento S_T sobre las trayectorias hasta ahora, frente a la "
        + "densidad lognormal, con el precio de ejercicio K";

    /// <inheritdoc />
    public override string MonteCarloCanvasLabel(Lab10Measure measure) =>
        Lead(measure) + "estimación de Monte Carlo y distribución de S_T";

    /// <inheritdoc />
    public override string MonteCarloReadoutCaption(Lab10Measure measure) =>
        Lead(measure) + "trayectorias de Monte Carlo, estimación, error estándar y error";

    /// <inheritdoc />
    public override string PriceSummary(Lab10Parameters parameters, Lab10Pricing pricing)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(pricing);
        var strike = parameters.Strike;
        var discountedStrike = strike * Math.Exp(-parameters.Rate * parameters.Maturity);
        var caption = parameters.Maturity == 0 ? ExpiredCaption
            : parameters.Volatility == 0 ? NoDiffusionCaption
            : null;
        return UnderQLead
            + $"el valor de una {TypeWord(parameters.Type)} con precio de ejercicio K = {Plain(strike)}, vencimiento T = "
            + $"{Plain(parameters.Maturity)} años, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} % y σ = "
            + $"{Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} %, para precios spot de {Plain(0.25 * strike)} a "
            + $"{Plain(2 * strike)}, frente a su pago al vencimiento. En S₀ = {Plain(parameters.Spot)} el precio es "
            + $"{NumberFormat.Prose.Real(pricing.Price)}; Ke⁻ʳᵀ = {NumberFormat.Prose.Real(discountedStrike)}."
            + (caption is null ? string.Empty : " " + caption);
    }

    /// <inheritdoc />
    public override string MonteCarloSummary(Lab10Parameters parameters, Lab10MonteCarloSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var measure = parameters.Measure;
        var theory = snapshot.Theory;
        var diffusion = HasDiffusion(parameters);
        var underP = measure == Lab10Measure.P;
        var k = snapshot.Prefix;
        var expected = underP
            ? $", y el pago esperado descontado bajo P {NumberFormat.Prose.Real(theory.Expected)}"
            : string.Empty;
        string text;
        if (k < 1)
        {
            text = $"aún no hay trayectorias de {NumberFormat.Prose.Integer(parameters.Paths)}, para una "
                + $"{TypeWord(parameters.Type)} con precio de ejercicio K = {Plain(parameters.Strike)}. Dibujado: la banda y "
                + $"el precio de Black–Scholes {NumberFormat.Prose.Real(theory.Price)}{expected}.";
        }
        else
        {
            text = $"{NumberFormat.Prose.Progress(k, parameters.Paths)} trayectorias de una {TypeWord(parameters.Type)} con "
                + $"precio de ejercicio K = {Plain(parameters.Strike)}: la estimación es {NumberFormat.Estimate(snapshot.Estimate)} "
                + $"con error estándar {NumberFormat.Estimate(snapshot.StandardError)}, frente al precio de Black–Scholes "
                + $"{NumberFormat.Prose.Real(theory.Price)}{expected}. {NumberFormat.Prose.Integer(snapshot.InTheMoney)} de "
                + $"{NumberFormat.Prose.Integer(k)} trayectorias terminan dentro del dinero. La convergencia de la estimación "
                + "en escala logarítmica dentro de la banda ± 1.96 errores estándar y, debajo, la distribución de S_T"
                + (diffusion ? " frente a la densidad lognormal." : ".");
        }

        return Lead(measure) + text + Endings(diffusion, underP);
    }

    /// <inheritdoc />
    public override string MonteCarloAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var diffusion = HasDiffusion(parameters);
        var underP = parameters.Measure == Lab10Measure.P;
        return Lead(parameters.Measure)
            + $"demasiadas trayectorias para calcularlas de antemano: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + "trayectorias se calculan en tu navegador. Mientras tanto se muestran la banda, el precio de Black–Scholes"
            + (underP ? ", el pago esperado descontado bajo P" : string.Empty)
            + (diffusion ? " y la densidad lognormal." : ".")
            + Endings(diffusion, underP);
    }

    /// <inheritdoc />
    public override string PriceAnnouncement(Lab10Pricing pricing, bool lead)
    {
        ArgumentNullException.ThrowIfNull(pricing);
        var vega = pricing.Vega.IsDefined ? LabEngine.Estimate.Of(pricing.Vega.Value / Lab10Controls.PercentScale) : pricing.Vega;
        return (lead ? UnderQLead : string.Empty)
            + $"Precio {NumberFormat.RealSpoken(pricing.Price, Powers)}. Delta {NumberFormat.EstimateSpoken(pricing.Delta, Powers)}, Gamma "
            + $"{NumberFormat.EstimateSpoken(pricing.Gamma, Powers)}, Vega {NumberFormat.EstimateSpoken(vega, Powers)} por 1 % de σ, Theta "
            + $"{NumberFormat.EstimateSpoken(pricing.Theta, Powers)} por año. Paridad put–call: C − P "
            + $"{NumberFormat.RealSpoken(pricing.ParityLeft, Powers)}, S₀ − Ke⁻ʳᵀ {NumberFormat.RealSpoken(pricing.ParityRight, Powers)}, "
            + $"diferencia {NumberFormat.RealSpoken(pricing.ParityDifference, Powers)}.";
    }

    /// <inheritdoc />
    public override string MonteCarloAnnouncement(Lab10MonteCarloSnapshot snapshot, Lab10Measure measure, int paths, bool lead)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var theorySe = k >= 1 ? NumberFormat.RealSpoken(theory.StandardErrorAt(k), Powers) : NumberFormat.Undefined;
        var expected = measure == Lab10Measure.P
            ? $", esperado bajo P {NumberFormat.RealSpoken(theory.Expected, Powers)}"
            : string.Empty;
        var z = snapshot.ErrorInStandardErrors.IsDefined
            ? $", {NumberFormat.EstimateSpoken(snapshot.ErrorInStandardErrors, Powers)} errores estándar"
            : string.Empty;
        return (lead ? Lead(measure) : string.Empty)
            + $"{NumberFormat.Prose.Progress(k, paths)} trayectorias. Estimación {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, "
            + $"precio {NumberFormat.RealSpoken(theory.Price, Powers)}{expected}. Error estándar "
            + $"{NumberFormat.EstimateSpoken(snapshot.StandardError, Powers)}, teórico {theorySe}. Error "
            + $"{NumberFormat.EstimateSpoken(snapshot.Error, Powers)}{z}.";
    }

    /// <inheritdoc />
    public override string HedgePriceChartLabel =>
        "Bajo P (mundo real): precio de la trayectoria 1 a lo largo del tiempo, con el precio de ejercicio K y las fechas "
        + "de rebalanceo";

    /// <inheritdoc />
    public override string HedgeValueChartLabel =>
        "Bajo P (mundo real): valor de la cobertura de la trayectoria 1 a lo largo del tiempo, frente al valor de modelo "
        + "de la opción bajo Q con σₕ";

    /// <inheritdoc />
    public override string HedgeDeltaChartLabel =>
        "Bajo P (mundo real): acciones Δ mantenidas por la cobertura de la trayectoria 1 a lo largo del tiempo, "
        + "cambiadas en cada fecha de rebalanceo";

    /// <inheritdoc />
    public override string HedgeErrorChartLabel =>
        "Bajo P (mundo real): distribución del error de cobertura sobre todas las trayectorias en el instante actual, con "
        + "una línea en 0";

    /// <inheritdoc />
    public override string SpreadChartLabel =>
        "Bajo P (mundo real): dispersión del error de cobertura frente al número de rebalanceos para las cuatro "
        + "frecuencias, en escalas logarítmicas, con la regla aproximada de Kamal y Derman";

    /// <inheritdoc />
    public override string HedgingCanvasLabel =>
        "Bajo P (mundo real): cobertura delta de la trayectoria 1 y distribución y dispersión del error de cobertura";

    /// <inheritdoc />
    public override string HedgingReadoutCaption =>
        "Bajo P (mundo real): cobertura delta: tiempo, rebalanceos, prima bajo Q, media y dispersión del error de "
        + "cobertura";

    /// <inheritdoc />
    public override string HedgingSummary(
        Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, double price, double portfolio, double modelValue)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var one = parameters.HedgePaths == 1;
        var k = snapshot.Prefix;
        var setting = UnderPLead + HedgingSetting(parameters, theory);
        if (k < 1)
        {
            var delta = theory.InitialDelta;
            var cash = portfolio - (delta * parameters.Spot);
            return setting
                + $" Aún no ha pasado el tiempo: {(one ? "la trayectoria está" : "todas las trayectorias están")} en "
                + $"S₀ = {Plain(parameters.Spot)}, cada cobertura mantiene Δ₀ = {NumberFormat.Prose.Real(delta)} acciones y el "
                + $"efectivo B₀ = {NumberFormat.Prose.Real(cash)}, y todo error de cobertura es "
                + $"{NumberFormat.Estimate(snapshot.MeanError)}"
                + (parameters.Cost > 0 ? ", el coste de la primera compra" : string.Empty)
                + ". Dibujado: la dispersión aproximada de Kamal y Derman frente al número de rebalanceos.";
        }

        var atMaturity = k >= theory.Steps;
        var when = atMaturity ? "Al vencimiento" : $"En t = {Years(snapshot.Time)} años";
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        var text = setting
            + $" {when}, tras {rebalances} rebalanceos, la trayectoria 1 ha pasado de S₀ = {Plain(parameters.Spot)} a "
            + $"{NumberFormat.Prose.Real(price)} y su cobertura vale {NumberFormat.Prose.Real(portfolio)} frente al "
            + $"{(atMaturity ? "pago" : "valor de modelo")} {NumberFormat.Prose.Real(modelValue)}.";
        if (one)
        {
            return text + $" Su error de cobertura es {NumberFormat.Estimate(snapshot.MeanError)}; la dispersión requiere al "
                + "menos 2 trayectorias. Debajo, la distribución del error de cobertura y la dispersión aproximada de Kamal y "
                + "Derman frente al número de rebalanceos.";
        }

        return text
            + $" Sobre todas las trayectorias el error de cobertura tiene media {NumberFormat.Estimate(snapshot.MeanError)} con "
            + $"error estándar {NumberFormat.Estimate(snapshot.ErrorStandardError)} y dispersión "
            + $"{NumberFormat.Estimate(snapshot.ErrorStandardDeviation)}, frente a la dispersión aproximada de Kamal y Derman "
            + $"al vencimiento {NumberFormat.Estimate(theory.ReferenceStandardDeviation(parameters.Rebalancing))}. Debajo, la "
            + "distribución del error de cobertura y su dispersión frente al número de rebalanceos para las cuatro "
            + "frecuencias.";
    }

    /// <inheritdoc />
    public override string HedgingAboveLevelSummary(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (Lab10HedgeTheory.For(parameters).IsDisabled)
        {
            return HedgingDisabled;
        }

        var one = parameters.HedgePaths == 1;
        var paths = one ? "1 trayectoria" : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} trayectorias";
        var steps = NumberFormat.Prose.Integer(Lab10.HedgeSteps(parameters.Maturity));
        return UnderPLead
            + $"demasiados pasos para calcularlos de antemano: {(one ? "se calcula" : "se calculan")} {paths} de {steps} "
            + "pasos en tu navegador. Mientras tanto se muestran el precio de ejercicio, la dispersión aproximada de Kamal y "
            + "Derman frente al número de rebalanceos y la distribución, aún vacía, del error de cobertura.";
    }

    /// <inheritdoc />
    public override string HedgingAnnouncement(Lab10Parameters parameters, Lab10HedgeSnapshot snapshot, bool lead)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.IsDisabled)
        {
            return HedgingDisabled;
        }

        var theory = snapshot.Theory;
        var rebalances = NumberFormat.Prose.Progress(snapshot.RebalancesSoFar, theory.RebalancesOf(parameters.Rebalancing));
        return (lead ? UnderPLead : string.Empty)
            + $"{TimeProgress(snapshot.Time, parameters.Maturity)}, {rebalances} rebalanceos. Prima bajo Q "
            + $"{NumberFormat.RealSpoken(theory.InitialValue, Powers)}. Error medio de cobertura "
            + $"{NumberFormat.EstimateSpoken(snapshot.MeanError, Powers)}, error estándar "
            + $"{NumberFormat.EstimateSpoken(snapshot.ErrorStandardError, Powers)}. Dispersión "
            + $"{NumberFormat.EstimateSpoken(snapshot.ErrorStandardDeviation, Powers)}, referencia al vencimiento "
            + $"{NumberFormat.EstimateSpoken(theory.ReferenceStandardDeviation(parameters.Rebalancing), Powers)}.";
    }

    /// <inheritdoc />
    public override string LegendPriceGroup => PriceHeading;

    /// <inheritdoc />
    public override string LegendValueCurve => "Valor de Black–Scholes (línea)";

    /// <inheritdoc />
    public override string LegendPayoff => "Pago al vencimiento (discontinua)";

    /// <inheritdoc />
    public override string LegendStrike => "Precio de ejercicio K (línea vertical)";

    /// <inheritdoc />
    public override string LegendPriceMarker => "Precio en S₀ (marcador)";

    /// <inheritdoc />
    public override string LegendDiscountedStrike => "Ke⁻ʳᵀ, el precio de ejercicio descontado a hoy (marca)";

    /// <inheritdoc />
    public override string LegendConvergenceGroup => ConvergenceHeading;

    /// <inheritdoc />
    public override string LegendRunningEstimate => "Estimación acumulada (línea)";

    /// <inheritdoc />
    public override string LegendBand => "Banda ± 1.96 errores estándar (sombreada)";

    /// <inheritdoc />
    public override string LegendPriceLine => "Precio de Black–Scholes (discontinua)";

    /// <inheritdoc />
    public override string LegendPriceLineUnderP => "Precio de Black–Scholes, bajo Q (discontinua)";

    /// <inheritdoc />
    public override string LegendExpectedUnderP => "Esperado bajo P (discontinua)";

    /// <inheritdoc />
    public override string LegendDistributionGroup => DistributionHeading;

    /// <inheritdoc />
    public override string LegendTerminalBars => "Trayectorias en cada S_T (barras rellenas)";

    /// <inheritdoc />
    public override string LegendDensity => "Densidad lognormal (discontinua)";

    /// <inheritdoc />
    public override string LegendInTheMoney => "Dentro del dinero (sombreado)";

    /// <inheritdoc />
    public override string LegendHedgePriceGroup => HedgePriceHeading;

    /// <inheritdoc />
    public override string LegendPathOne => "Trayectoria 1 (resaltada)";

    /// <inheritdoc />
    public override string LegendHedgeStrike => "Precio de ejercicio K (línea horizontal)";

    /// <inheritdoc />
    public override string LegendRebalancingDates => "Fechas de rebalanceo (marcas)";

    /// <inheritdoc />
    public override string LegendHedgeValueGroup => HedgeValueHeading;

    /// <inheritdoc />
    public override string LegendHedgeValue => "Valor de la cobertura Π (línea)";

    /// <inheritdoc />
    public override string LegendModelValue => "Valor de modelo con σₕ, bajo Q (discontinua)";

    /// <inheritdoc />
    public override string LegendHedgeErrorGap => "Error de cobertura e al vencimiento (hueco rotulado)";

    /// <inheritdoc />
    public override string LegendHedgeDeltaGroup => HedgeDeltaHeading;

    /// <inheritdoc />
    public override string LegendSharesHeld => "Acciones mantenidas Δ (línea escalonada)";

    /// <inheritdoc />
    public override string LegendHedgeErrorGroup => HedgeErrorHeading;

    /// <inheritdoc />
    public override string LegendHedgeErrorBars => "Trayectorias en cada error de cobertura (barras rellenas)";

    /// <inheritdoc />
    public override string LegendZeroError => "Error cero (línea vertical)";

    /// <inheritdoc />
    public override string LegendSpreadGroup => SpreadHeading;

    /// <inheritdoc />
    public override string LegendSelectedFrequency => "Frecuencia seleccionada (marcador resaltado)";

    /// <inheritdoc />
    public override string LegendOtherFrequencies => "Otras frecuencias (marcadores)";

    /// <inheritdoc />
    public override string LegendKamalDerman => "≈ Kamal–Derman, regla aproximada (discontinua)";

    // A group separator inside a constant of running text (DEC-183): no-break space.
    private const string Nbsp = " ";

    // The measure's lead of a name, summary or caption (DEC-315), this class's own copy.
    private const string UnderPLead = "Bajo P (mundo real): ";

    private const string UnderQLead = "Bajo Q (neutral al riesgo): ";

    // A time in years, three decimals: "0.500", as the English class.
    private static string Years(double years) => years.ToString("0.000", CultureInfo.InvariantCulture);

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static string Lead(Lab10Measure measure) => measure == Lab10Measure.P ? UnderPLead : UnderQLead;

    // The summaries' closing sentences: no volatility, then under P.
    private string Endings(bool diffusion, bool underP) =>
        (diffusion ? string.Empty : " " + TerminalNoDiffusionCaption) + (underP ? " " + UnderPCaption : string.Empty);

    // The engine's diffusion predicate, sigma sqrt(T) > 0 as computed: false at σ√T = 0.
    private static bool HasDiffusion(Lab10Parameters parameters) =>
        parameters.Volatility * Math.Sqrt(parameters.Maturity) > 0.0;

    // The Hedging summary's first sentence, without its lead.
    private static string HedgingSetting(Lab10Parameters parameters, Lab10HedgeTheory theory)
    {
        var paths = parameters.HedgePaths == 1 ? "1 trayectoria" : $"{NumberFormat.Prose.Integer(parameters.HedgePaths)} trayectorias";
        var cost = parameters.Cost > 0
            ? $" y un coste de κ = {Plain(Percent(Lab10.CostId, parameters.Cost))} % por operación"
            : string.Empty;
        return $"{paths} durante T = {Years(parameters.Maturity)} años: una {TypeWord(parameters.Type)} con precio de "
            + $"ejercicio K = {Plain(parameters.Strike)}, vendida por la prima V₀ = {NumberFormat.Prose.Real(theory.InitialValue)} "
            + $"bajo Q, valorada y cubierta con σₕ = {Plain(Percent(Lab10.HedgeVolatilityId, parameters.HedgeVolatility))} % "
            + $"mientras la acción se mueve con σ = {Plain(Percent(Lab10.VolatilityId, parameters.Volatility))} % y μ = "
            + $"{Plain(Percent(Lab10.DriftId, parameters.Drift))} %, r = {Plain(Percent(Lab10.RateId, parameters.Rate))} %, "
            + $"con rebalanceo {FrequencyWord(parameters.Rebalancing)}{cost}.";
    }

    // "diario", "semanal", "mensual" or "trimestral" in running text.
    private static string FrequencyWord(Lab10Rebalancing rebalancing) => rebalancing switch
    {
        Lab10Rebalancing.Daily => "diario",
        Lab10Rebalancing.Weekly => "semanal",
        Lab10Rebalancing.Monthly => "mensual",
        Lab10Rebalancing.Quarterly => "trimestral",
        _ => throw Unknown(nameof(rebalancing), rebalancing),
    };

    // "call" or "put" in running text.
    private static string TypeWord(OptionType type) => type switch
    {
        OptionType.Call => "call",
        OptionType.Put => "put",
        _ => throw Unknown(nameof(type), type),
    };

    // An input in running text.
    private static string Plain(double value) => NumberFormat.Prose.Plain(value);

    // A stored fraction in the percent its control shows.
    private static double Percent(string parameterId, double stored) => Lab10Controls.Spec(parameterId).ToDisplay(stored);

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
