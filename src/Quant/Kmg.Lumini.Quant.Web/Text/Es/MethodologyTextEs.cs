using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The Methodology page's copy in Spanish (spec Q-060, R8): written by the recipe with the glossary
/// (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). The references are kept as
/// published (DEC-445); notation, stream names, symbols and numbers stay as in English.
/// </summary>
public sealed class MethodologyTextEs : MethodologyText
{
    /// <inheritdoc />
    public override string Title => "Metodología - Quant";

    /// <inheritdoc />
    public override string Description =>
        "Cómo genera Quant los números aleatorios, cómo hace reproducible cada resultado desde un enlace, cómo "
        + "calcula estadísticas e histogramas y qué precisión tienen los números.";

    /// <inheritdoc />
    public override string Heading => "Metodología";

    /// <inheritdoc />
    public override string EngineVersionSentence =>
        $"El método es fijo para cada versión del motor de simulación; esta página describe la versión {EngineVersion.Current} del motor.";

    /// <inheritdoc />
    public override string Lead =>
        "Cada laboratorio de Quant calcula sus propios números aleatorios y estadísticas, paso a paso, en tu "
        + "navegador. Esta página explica cómo, para que puedas juzgar los números que ves. " + EngineVersionSentence;

    /// <inheritdoc />
    public override string RandomnessHeading => "De dónde viene el azar";

    /// <inheritdoc />
    public override string Randomness =>
        "Quant no usa la función aleatoria integrada de tu navegador. Cada laboratorio usa un generador "
        + "pseudoaleatorio llamado xoshiro256** (Blackman y Vigna, 2018): un algoritmo rápido cuya salida supera las "
        + "baterías estándar de pruebas estadísticas de aleatoriedad, BigCrush incluida. Un generador pseudoaleatorio "
        + "es determinista: si parte del mismo punto, produce los mismos números. Eso es lo que hace reproducible cada "
        + "imagen. No es apto para criptografía, y Quant nunca lo usa para nada secreto.";

    /// <inheritdoc />
    public override string StreamsHeading => "Un flujo por observación";

    /// <inheritdoc />
    public override string Streams =>
        "En lugar de una única secuencia larga de números, cada observación tiene su propio flujo. Su punto de "
        + "partida se calcula a partir de cuatro datos: la semilla, el laboratorio, el nombre del flujo y el número "
        + "de la observación. Se mezclan con la función SplitMix64 (Steele, Lea y Flood, 2014). Los flujos se numeran "
        + $"desde 0, así que en «Distribuciones» la primera observación sale siempre del flujo (\"{Lab01.Id}\", "
        + $"\"{Lab01.StreamName}\", 0), y la observación número {NumberFormat.Prose.Integer(1237)}, de (\"{Lab01.Id}\", "
        + $"\"{Lab01.StreamName}\", {NumberFormat.Prose.Integer(1236)}).";

    /// <inheritdoc />
    public override string StreamsLab02 =>
        "En «Ley de los grandes números», en cambio, cada secuencia de extracciones es un flujo: la secuencia j, "
        + $"numerada desde 0, extrae del flujo (\"{Lab02.Id}\", \"{Lab02.StreamName}\", j), y su observación i, también "
        + "numerada desde 0, es el (i + 1)-ésimo número uniforme de ese flujo. La primera observación de la primera "
        + $"secuencia es el primer número uniforme de (\"{Lab02.Id}\", \"{Lab02.StreamName}\", 0).";

    /// <inheritdoc />
    public override string StreamsLab03 =>
        "En «Teorema central del límite» cada réplica es un flujo, con un generador propio: la réplica r, numerada "
        + $"desde 0, extrae sus observaciones del flujo (\"{Lab03.Id}\", \"{Lab03.StreamName}\", r), y su observación "
        + "j, también numerada desde 0, es el (j + 1)-ésimo número uniforme de ese flujo. Aumentar el tamaño de la "
        + "muestra n continúa el flujo de cada réplica, y añadir réplicas añade flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab04 =>
        "En «Estimación e intervalos de confianza» cada réplica es un flujo, con un generador propio: la réplica r, "
        + $"numerada desde 0, extrae sus observaciones del flujo (\"{Lab04.Id}\", \"{Lab04.StreamName}\", r), y su "
        + "observación j, también numerada desde 0, es el (j + 1)-ésimo número uniforme de ese flujo. Aumentar el "
        + "tamaño de la muestra n continúa el flujo de cada réplica, y añadir réplicas añade flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab05 =>
        "En «Contrastes de hipótesis» cada réplica es un flujo, con un generador propio: la réplica r, numerada desde "
        + $"0, extrae sus observaciones del flujo (\"{Lab05.Id}\", \"{Lab05.StreamName}\", r), y su observación j, "
        + "también numerada desde 0, es el (j + 1)-ésimo número uniforme de ese flujo. Aumentar el tamaño de la "
        + "muestra n continúa el flujo de cada réplica, y añadir réplicas añade flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab06 =>
        "En «Paseos aleatorios» cada paseo es un flujo, con un generador propio: el paseo j, numerado desde 0, extrae "
        + $"sus pasos del flujo (\"{Lab06.Id}\", \"{Lab06.StreamName}\", j), de modo que el paseo 0 es la trayectoria 1 "
        + "del gráfico, y su paso i, numerado desde 1, usa el i-ésimo número uniforme de ese flujo. Más pasos "
        + "continúan el flujo de cada paseo, y más paseos añaden flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab07 =>
        "En «Monte Carlo» la ejecución principal es la réplica 1: su punto i, numerado desde 0, toma los dos primeros "
        + $"números uniformes del flujo (\"{Lab07.Id}\", \"{Lab07.PointStreamName}\", i) como U₁ y U₂. Cada réplica "
        + $"adicional r, a partir de 2, tiene un generador propio sobre el flujo (\"{Lab07.Id}\", "
        + $"\"{Lab07.ReplicateStreamName}\", r − 1), y su punto i son los números uniformes (2i + 1)-ésimo y "
        + "(2i + 2)-ésimo de ese generador. Aumentar N añade puntos al final de cada réplica; añadir réplicas añade "
        + "flujos nuevos.";

    /// <inheritdoc />
    public override string StreamsLab08 =>
        "En «Bachelier y el movimiento browniano» cada trayectoria es un flujo: la trayectoria j, numerada desde 0, "
        + $"extrae sus perturbaciones del flujo (\"{Lab08.Id}\", \"{Lab08.StreamName}\", j), de modo que la trayectoria "
        + "0 es la trayectoria 1 del gráfico, y su paso i, numerado desde 1, usa el i-ésimo número normal de ese flujo. "
        + "Más pasos continúan el flujo de cada trayectoria, y más trayectorias añaden flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab09 =>
        $"En «Sharpe y el CAPM» el mercado extrae sus perturbaciones del flujo (\"{Lab09.Id}\", \"{Lab09.MarketStreamName}\", 0) "
        + $"y el activo a, del flujo (\"{Lab09.Id}\", \"{Lab09.AssetStreamName}\", a): el activo 0 es el activo estudiado y "
        + "los activos 1 a 5 son los de la línea del mercado de valores, con betas 0.5, 0.8, 1, 1.5 y 2. El mes t, "
        + "numerado desde 1, usa el t-ésimo número normal de cada flujo, así que más meses continúan cada flujo.";

    /// <inheritdoc />
    public override string StreamsLab10 =>
        "En «Black–Scholes y replicación» cada trayectoria de Monte Carlo es un flujo: la trayectoria i, numerada "
        + "desde 0, toma su normal estándar Z como el primer número normal del flujo "
        + $"(\"{Lab10.Id}\", \"{Lab10.MonteCarloStreamName}\", i), de modo que la trayectoria 0 es la trayectoria 1 del "
        + "gráfico. Ningún valor del modelo interviene en la extracción: cambiar un valor del modelo, la opción o la "
        + "medida transforma las mismas extracciones, y más trayectorias añaden flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab10Hedge =>
        "En la pestaña de cobertura de «Black–Scholes y replicación» cada trayectoria cubierta es un flujo: la "
        + $"trayectoria j, numerada desde 0, extrae sus perturbaciones del flujo (\"{Lab10.Id}\", \"{Lab10.HedgeStreamName}\", j), "
        + "de modo que la trayectoria 0 es la trayectoria 1 de los gráficos, y su paso i, numerado desde 1, usa el "
        + "i-ésimo número normal de ese flujo. Ningún valor del modelo interviene en la extracción: cambiar un valor "
        + "del modelo, la opción, la volatilidad de cobertura o el coste transforma las mismas extracciones, y las "
        + "cuatro frecuencias de rebalanceo cubren las mismas trayectorias. Un vencimiento más largo continúa el flujo "
        + "de cada trayectoria, y más trayectorias añaden flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab11 =>
        "En «Dupire y la volatilidad local» el único azar es el ruido de las cotizaciones: la cotización m, q extrae "
        + $"un número normal del flujo (\"{Lab11.Id}\", \"{Lab11.StreamName}\", m · 51 + q). Sin ruido, nada depende de "
        + "la semilla.";

    /// <inheritdoc />
    public override string StreamsLab12 =>
        "En «Carr–Madan y la valoración con FFT» solo Monte Carlo es aleatorio: la trayectoria i, numerada desde 0, "
        + $"extrae un número normal del flujo (\"{Lab12.Id}\", \"{Lab12.StreamName}\", i). La FFT y la fórmula no usan "
        + "la semilla. Más trayectorias añaden flujos nuevos al final.";

    /// <inheritdoc />
    public override string StreamsLab15 =>
        "En «Heston y la volatilidad estocástica» solo las trayectorias simuladas son aleatorias: la trayectoria i, "
        + $"numerada desde 0, extrae del flujo (\"{Lab15.Id}\", \"{Lab15.PathsStreamName}\", i) dos números normales "
        + "estándar por paso de tiempo, en este orden: uno para el precio y otro que la correlación ρ mezcla con el "
        + "primero para la varianza. Ningún valor del modelo interviene en la extracción: cambiar uno transforma las "
        + "mismas extracciones, y más trayectorias añaden flujos nuevos al final. La varianza sigue un esquema de Euler "
        + "con truncamiento completo: solo su parte positiva entra en el paso siguiente, de modo que la varianza "
        + "simulada puede bajar de 0 pero nunca arrastra un valor negativo, y el gráfico dibuja esa parte positiva. Una "
        + "trayectoria cuenta como que alcanzó 0 cuando su varianza es menor o igual que 0 en alguno de los pasos de "
        + "tiempo. El proceso exacto no alcanza 0 mientras se cumple la condición de Feller 2κθ ≥ ξ², pero un paso "
        + "finito puede saltar por debajo de 0, así que una pequeña proporción de trayectorias alcanza 0 incluso "
        + "entonces; esa proporción tiende a 0 a medida que aumentan los pasos por año, y con menos pasos más "
        + "trayectorias saltan. Más pasos por año también reducen el sesgo del esquema; más trayectorias reducen el "
        + "error estadístico. Los precios en forma semicerrada y la sonrisa no usan la semilla.";

    /// <inheritdoc />
    public override string StreamsLab13 =>
        "En «Distribuciones conjuntas, covarianza y correlación», el punto i, numerado desde 0, extrae del flujo "
        + $"(\"{Lab13.Id}\", \"{Lab13.PointStreamName}\", i) cinco números normales estándar Z₁, Z₂, G₁, G₂, G₃ y un "
        + "número uniforme M, en ese orden, sea cual sea la familia, de modo que cambiar la familia o ρ mueve los "
        + "mismos puntos.";

    /// <inheritdoc />
    public override string StreamsLab14 =>
        "En «Regresión lineal y mínimos cuadrados» el punto i, numerado desde 0, toma el (i + 1)-ésimo número uniforme "
        + $"del flujo (\"{Lab14.Id}\", \"{Lab14.XStreamName}\", 0) y el (i + 1)-ésimo número normal de (\"{Lab14.Id}\", "
        + $"\"{Lab14.NoiseStreamName}\", 0), de modo que añadir puntos nunca cambia los anteriores. El punto extra lo "
        + "coloca el usuario y no toma ningún número aleatorio.";

    /// <inheritdoc />
    public override IReadOnlyList<string> StreamConsequences { get; } =
    [
        "Aumentar el tamaño de la muestra añade observaciones nuevas al final; las que ya tienes se quedan "
            + "exactamente como estaban.",
        "Cambiar un parámetro, por ejemplo la media, no extrae números nuevos. Transforma las mismas extracciones, "
            + "así que el histograma se desplaza en lugar de sustituirse.",
        "Avanzar y retroceder, o reproducir a cualquier velocidad, lleva siempre al mismo estado para la misma "
            + "posición.",
    ];

    /// <inheritdoc />
    public override string TransformsHeading => "De bits aleatorios a números";

    /// <inheritdoc />
    public override string UniformIntro =>
        "Cada observación parte de un número uniforme U estrictamente entre 0 y 1. Se toma de los 52 bits superiores "
        + "k de una salida de 64 bits:";

    /// <inheritdoc />
    public override string InverseIntro =>
        "Así, U nunca es exactamente 0 ni 1, y todas las transformaciones de abajo se mantienen finitas. La "
        + "observación es entonces X = F⁻¹(U), la inversa de la función de distribución acumulada:";

    /// <inheritdoc />
    public override string NormalLabel => "Normal";

    /// <inheritdoc />
    public override string NormalNote =>
        "con Φ⁻¹ calculada mediante el algoritmo AS 241 de Wichura (1988), con una precisión de unas 16 cifras "
        + "significativas.";

    /// <inheritdoc />
    public override string UniformLabel => "Uniforme";

    /// <inheritdoc />
    public override string ExponentialLabel => "Exponencial";

    /// <inheritdoc />
    public override string CauchyLabel => "Cauchy";

    /// <inheritdoc />
    public override string CauchyTransform => "X = x₀ + γ·tan(π(U − ½))";

    /// <inheritdoc />
    public override string CauchyNote =>
        "con localización x₀ y escala γ. Como U nunca es exactamente 0 ni 1, π(U − ½) queda estrictamente entre −π/2 "
        + "y π/2, y la tangente se mantiene finita.";

    /// <inheritdoc />
    public override string DiscreteLabel => "Binomial y Poisson";

    /// <inheritdoc />
    public override string DiscreteIntro => "X es el menor número entero x con F(x) ≥ U,";

    /// <inheritdoc />
    public override string DiscreteNote =>
        "Quant construye una tabla de las probabilidades, calculadas mediante logaritmos de factoriales para que los "
        + "valores grandes no desborden, las acumula desde x = 0 y busca en la tabla.";

    /// <inheritdoc />
    public override string Monotone =>
        "Como una U mayor da siempre una X mayor (o igual), una extracción de la cola superior se queda en la cola "
        + "superior cuando cambias los parámetros o incluso de distribución.";

    /// <inheritdoc />
    public override string SeedsHeading => "Semillas y enlaces";

    /// <inheritdoc />
    public override string Seeds =>
        $"La semilla es un número de 32 bits que se muestra como 8 caracteres hexadecimales, por ejemplo {Seed.Default}. "
        + "Todos los laboratorios se abren con esa semilla, así que todo el mundo ve la misma primera imagen. «Nueva "
        + "semilla» elige una nueva de la fuente aleatoria segura de tu navegador. También puedes escribir una "
        + "semilla: de 1 a 8 caracteres hexadecimales, con o sin 0x. Siempre que el laboratorio se detiene - pausas, "
        + "termina una ejecución o sueltas un control - la barra de direcciones contiene todo el estado: la versión "
        + "del motor (v), la semilla (s), cada parámetro que hayas cambiado y el progreso (t). Copia el enlace, o pulsa "
        + "Compartir, y cualquiera que lo abra verá la misma muestra. El propio enlace lo lleva todo; Quant no guarda "
        + "tus sesiones de laboratorio. Si un enlace contiene un valor fuera de rango o que no se entiende, el "
        + "laboratorio usa en su lugar el valor predeterminado y te dice cuál ha sustituido. El progreso más allá del "
        + "final de la muestra es la excepción: el laboratorio simplemente se abre al final.";

    /// <inheritdoc />
    public override string EngineVersionHeading => "Versión del motor";

    /// <inheritdoc />
    public override string EngineVersionText =>
        "La versión del motor cambia siempre que un cambio en Quant pueda alterar un número generado: el generador, "
        + "la forma de derivar los flujos, una transformación o un método numérico. Un cambio que solo afecta al "
        + $"dibujo no la cambia. La versión actual es {EngineVersion.Current}. Un enlace creado con otra versión se "
        + "sigue abriendo con tus parámetros y tu semilla, pero la página avisa de que la muestra puede diferir de la "
        + "que vio quien lo envió.";

    /// <inheritdoc />
    public override string StatisticsHeading => "Cómo se calculan las estadísticas";

    /// <inheritdoc />
    public override string AllObservationsCount =>
        "Cuentan todas las observaciones. Las estadísticas usan todas las observaciones extraídas hasta el momento, "
        + "nunca solo las visibles en pantalla.";

    /// <inheritdoc />
    public override string Welford =>
        "Se actualizan observación a observación con el método de Welford (1962), que se mantiene preciso en "
        + "ejecuciones largas.";

    /// <inheritdoc />
    public override string AffineRunningMean =>
        "Las medias acumuladas de «Ley de los grandes números» son afines. Una media acumulada es la parte de la "
        + "actualización de Welford que corresponde a la media, r ← r + (x − r)/k, sobre los primeros k valores de una "
        + "secuencia. Para las distribuciones normal, uniforme, exponencial y de Cauchy esos valores son los "
        + "estandarizados - Φ⁻¹(U), U, −ln(1 − U) y tan(π(U − ½)) - y la media acumulada es r transformada por los "
        + "parámetros: μ + σ·r, a + (b − a)·r, r/λ y x₀ + γ·r. Así, cambiar un parámetro desplaza cada trayectoria "
        + "sin recalcularla, y el resultado coincide con la media de las observaciones salvo redondeo. Para las "
        + "distribuciones binomial y de Poisson los valores son las propias observaciones.";

    /// <inheritdoc />
    public override string StandardisedMean =>
        "«Teorema central del límite» estandariza la media de cada réplica. Con x̄ la media de las n observaciones de "
        + "una réplica, y μ y σ la media y la desviación típica de la distribución, Z = √n·(x̄ − μ)/σ. Para las "
        + "distribuciones normal, uniforme y exponencial, Quant calcula x̄ como en «Ley de los grandes números», a "
        + "partir de la media acumulada de los valores estandarizados, así que Z depende solo de las extracciones: "
        + "cambiar un parámetro no mueve ninguna Z. Para las distribuciones binomial y de Poisson, Quant acumula "
        + "exactamente las observaciones enteras en su suma S y calcula Z = (S − nμ)/(σ·√n).";

    /// <inheritdoc />
    public override string SkewnessAndKurtosis =>
        "La asimetría y el exceso de curtosis son los estimadores muestrales con corrección de sesgo G1 y G2 (Joanes "
        + "y Gill, 1998). Sobre k valores, con mᵢ = Mᵢ/k y las sumas de potencias de las desviaciones M2, M3 y M4 "
        + "actualizadas valor a valor (Pébay, 2008), G1 = √(k(k − 1))/(k − 2) · m3/m2^(3/2) y "
        + "G2 = (k − 1)/((k − 2)(k − 3)) · ((k + 1)(m4/m2² − 3) + 6). G1 necesita al menos 3 valores y G2 al menos 4, "
        + "y ambos quedan indefinidos cuando todos los valores son iguales. La teoría da la asimetría de Z como γ₁/√n "
        + "y su exceso de curtosis como γ₂/n, donde γ₁ y γ₂ son los de la distribución.";

    /// <inheritdoc />
    public override string ConfidenceIntervals =>
        "«Estimación e intervalos de confianza» calcula cada réplica en forma estándar. Sus observaciones son μ + σ·e "
        + "con e = Φ⁻¹(U). Con m la media y s₀ la desviación típica muestral de los n valores estandarizados e de una "
        + "réplica, la semiamplitud es h₀ = q·s₀/√n y el intervalo va de μ + σ·(m − h₀) a μ + σ·(m + h₀) - exactamente "
        + "x̄ ± q·s/√n. El intervalo cubre μ cuando |m| ≤ h₀, extremos incluidos. Esa comprobación no lee ni μ ni σ, "
        + "así que cambiarlos desplaza y estira cada intervalo sin cambiar cuáles cubren μ: el procedimiento es "
        + "pivotal. Solo el cuantil q depende del nivel de confianza y del método.";

    /// <inheritdoc />
    public override string StudentTQuantile =>
        "Quant calcula por sí mismo la distribución t de Student. Su función de distribución se obtiene de la "
        + "función beta incompleta regularizada, evaluada mediante su fracción continua (Abramowitz y Stegun 26.5.8) "
        + "con el método de Lentz modificado. La menor de las dos colas se calcula directamente, nunca como 1 menos la "
        + "otra, así que las colas lejanas conservan su precisión. El cuantil q = t₁₋α/₂, n−1 se obtiene por el método "
        + "de Newton en ln t, dentro de un intervalo que siempre contiene la solución, recurriendo a la bisección cada "
        + "vez que un paso fuera a salir de él. Para 1 y 2 grados de libertad Quant usa en su lugar las fórmulas exactas.";

    /// <inheritdoc />
    public override string C4 =>
        "El ancho esperado usa c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n − 1)/2), la desviación típica muestral esperada "
        + "dividida por σ. Quant calcula el cociente de funciones gamma por su recurrencia, partiendo de "
        + "Γ(1)/Γ(½) = 1/√π y obteniendo cada paso a partir del anterior, así que no se evalúa ninguna función gamma y "
        + "nada desborda.";

    /// <inheritdoc />
    public override string HypothesisTests =>
        "«Contrastes de hipótesis» calcula cada contraste en forma estándar. Los n valores estandarizados de una "
        + "réplica son e = Φ⁻¹(U); con ē su media, W = √n·ē depende solo de las extracciones, y el estadístico de "
        + "contraste es Z = W + Δ con Δ = √n·(μ − μ₀)/σ - exactamente √n·(x̄ − μ₀)/σ. Así, cambiar μ, μ₀ o σ desplaza "
        + "cada Z en el mismo Δ y no extrae nada. El histograma se construye sobre W, en 40 intervalos de ancho 0.2 de "
        + "−4 a 4; en el gráfico los intervalos se desplazan con Δ mientras sus recuentos se mantienen. Un contraste "
        + "rechaza H₀ cuando |Z| > z₁₋α/₂, en sentido estricto, así que un estadístico exactamente igual al valor "
        + "crítico no rechaza. La decisión se toma a partir de Z, y el valor p 2·Φ(−|Z|) se muestra a su lado; ambos "
        + "solo pueden discrepar a una distancia de redondeo del valor crítico, y ahí prevalece la decisión.";

    /// <inheritdoc />
    public override string Families =>
        "Las familias son bloques consecutivos de contrastes. Con tamaño de familia m, la primera familia contiene "
        + "los primeros m contrastes, la segunda los m siguientes, y así sucesivamente, de modo que tras r contrastes "
        + "hay ⌊r/m⌋ familias completas. Los contrastes posteriores a la última familia completa forman una "
        + "incompleta, que queda fuera de la proporción de familias hasta que se completa. Cambiar m reagrupa los "
        + "mismos contrastes y no extrae nada.";

    /// <inheritdoc />
    public override string JointFamilies =>
        "El par normal es (Z₁, ρZ₁ + √(1 − ρ²)Z₂). El par t de Student lo divide entre √W, con W = G₁² + G₂² + G₃². "
        + "La mezcla toma (Z₁, Z₂) y, con probabilidad 5 %, lo desplaza a lo largo de la diagonal (la ascendente para ρ "
        + "positivo, la descendente para ρ negativo) una distancia elegida para que la correlación sea ρ, y después lo "
        + "reescala a medias 0 y varianzas 1; con ρ = 0 la distancia es 0 y la mezcla es el par independiente (Z₁, Z₂). "
        + "El par de la parábola es (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Después cada par se escala por σₓ y σᵧ. Los "
        + "momentos muestrales usan el divisor n − 1.";

    /// <inheritdoc />
    public override string RandomWalks =>
        "Un paso sube exactamente cuando su número uniforme U es menor que p, en sentido estricto, y baja en caso "
        + "contrario, así que p = 0 da solo pasos de bajada y p = 1 solo pasos de subida, y aumentar p solo convierte "
        + "pasos de bajada en pasos de subida. Cambiar p vuelve a recorrer cada paseo con los mismos números "
        + "uniformes. Las lecturas se calculan a partir de números enteros - las posiciones, sus sumas y el recuento "
        + "por encima de 0 - con una sola división al final, así que son exactas. La distribución de las posiciones se "
        + "muestra sobre el rango central de la distribución binomial, de su cuantil del 0.05 % a su cuantil del "
        + "99.95 %, y los paseos que quedan fuera se cuentan por debajo y por encima. La fracción del tiempo por "
        + "encima de 0 cuenta los pasos que terminan estrictamente por encima de 0, en 20 intervalos iguales; una "
        + "fracción en el borde de un intervalo va al intervalo superior. La teoría P(Sₖ > 0) suma las probabilidades "
        + "binomiales de las posiciones por encima de 0, empezando por las menores, así que una probabilidad muy "
        + "pequeña conserva su precisión. La curva del arcoseno es la forma cerrada 1/(π√(x(1 − x))), y una fracción "
        + "de exactamente 1 va al último intervalo.";

    /// <inheritdoc />
    public override string MonteCarlo =>
        "«Monte Carlo» calcula ambos estimadores a partir de los mismos puntos en una sola pasada. Un punto está "
        + "dentro del cuarto de círculo cuando U₁·U₁ + U₂·U₂ ≤ 1, calculado como dos productos y una suma, cada uno "
        + "redondeado a 64 bits y nunca fusionados, así que todos los dispositivos cuentan los mismos aciertos. El "
        + "valor medio es el promedio de 4·√(1 − U₁²). Las raíces cuadradas, las sumas y los cocientes se redondean "
        + "correctamente, así que cada estimación es idéntica en todos los dispositivos. La densidad del cuadrado "
        + "cuenta los puntos posteriores a los primeros 20 000 en una malla de 100 × 100; solo se dibuja y nunca "
        + "entra en una estadística.";

    /// <inheritdoc />
    public override string BrownianMotion =>
        "Cada perturbación es una normal estándar Z = Φ⁻¹(U). Una trayectoria guarda la suma acumulada de sus "
        + "perturbaciones, y el movimiento browniano es esa suma multiplicada por √(T/K), así que cambiar el horizonte "
        + "T reescala las mismas sumas y cambiar el número de pasos K coloca las mismas perturbaciones sobre una nueva "
        + "malla temporal. El precio es S₀ + νt + σWₜ, y su gemelo MBG, "
        + "S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)Wₜ). La media y la varianza de W en cada paso son estadísticas "
        + "acumuladas sobre todas las trayectorias, en el orden de las trayectorias (Welford). El histograma de "
        + "precios cubre la banda del 99.8 % en torno a la media a lo largo de todo el horizonte, en 40 intervalos "
        + "iguales; las perturbaciones se cuentan en 40 intervalos de 0.2 de −4 a 4. P(Sₜ < 0) es Φ de una forma "
        + "cerrada.";

    /// <inheritdoc />
    public override string LocalVolatility =>
        "Los precios de las opciones call salen de la ecuación forward ∂C/∂T = ½σ²K²∂²C/∂K², con σ la "
        + "volatilidad local, sobre 201 precios de ejercicio y 100 pasos de vencimiento: primero cuatro semipasos "
        + "implícitos, para suavizar el quiebro del pago (el arranque de Rannacher), y después pasos de "
        + "Crank–Nicolson, cada uno de los cuales resuelve un sistema tridiagonal. La volatilidad implícita invierte "
        + "el precio de Black–Scholes por el método de Newton, dentro de un intervalo que siempre contiene la solución "
        + "y recurriendo a la bisección cada vez que un paso fuera a salir de él, hasta 1e-12 en volatilidad. La "
        + "fórmula de Dupire usa diferencias centrales sobre la malla de cotizaciones; una celda es inválida, por la "
        + "primera regla que se cumpla, en el borde de la malla, cuando ∂²C/∂K² es menor que 1e-6, cuando el precio "
        + "baja con el vencimiento o cuando el resultado no es un número finito y no negativo. La revaloración "
        + "resuelve de nuevo la ecuación forward con la volatilidad recuperada; cada celda inválida toma el valor "
        + "válido más cercano, con interpolación bilineal entre cotizaciones.";

    /// <inheritdoc />
    public override string FourierPricing =>
        "La FFT valora opciones call en N precios de ejercicio logarítmicos k_u = ln S₀ − Nλ/2 + λu a partir de "
        + "la transformada ψ del precio de la opción call amortiguado por e^{ak}, en las frecuencias v_j = jη, con "
        + "λ = 2π/(Nη). La integral es una suma de Simpson o de trapecios, calculada con una sola FFT de base 2 en "
        + "doble precisión; los precios entre los nodos de la malla se interpolan en k, linealmente o con la cúbica que "
        + "pasa por los cuatro nodos más cercanos. Los errores se miden frente a la fórmula de Black–Scholes en la "
        + "ventana de precisión 0.7–1.4 × S₀. Monte Carlo valora los siete precios de ejercicio S₀·2^{(s−3)/3}, "
        + "s = 0…6, a partir de las mismas trayectorias, S_T = S₀ exp((r − ½σ²)T + σ√T Z), con el error estándar de "
        + "la media.";

    /// <inheritdoc />
    public override string StochasticVolatility =>
        "LAB15 valora opciones call europeas en el modelo de Heston a partir de la función característica del "
        + "logaritmo del precio, escrita en la forma de Albrecher y otros (2007), que se mantiene continua para "
        + "cualquier vencimiento, y de una sola integral en la forma de Lewis, calculada por cuadratura de "
        + "Gauss–Legendre tras transformar el intervalo infinito en uno finito. Las volatilidades implícitas salen de "
        + "la opción fuera del dinero - por debajo del precio forward, la put, por la paridad put–call - mediante la "
        + "misma inversión de Black–Scholes que usa LAB11; un precio inferior a 10⁻⁹ veces el precio spot no da "
        + "ninguna. Los precios no dependen de la semilla.";

    /// <inheritdoc />
    public override string Regression =>
        "Las rentabilidades de cada mes son x = mₓ + sₓ·Zₓ e y = α + β·x + s_ε·Z, con Zₓ y Z normales estándar. Las "
        + "estimaciones son de mínimos cuadrados ordinarios sobre los meses transcurridos y se guardan como sumas "
        + "acumuladas de las perturbaciones (la actualización de Welford para medias y comomentos), así que cambiar un "
        + "valor del modelo transforma las mismas sumas. Los errores estándar usan s_e² = SSR/(n − 2); el valor p de "
        + "α̂ es bilateral, a partir de la t de Student con n − 2 grados de libertad.";

    /// <inheritdoc />
    public override string BlackScholesPricing =>
        "«Black–Scholes y replicación» valora una opción europea sobre una acción sin dividendos con la fórmula de "
        + "Black–Scholes, con Φ calculada como se describe más abajo. El precio al vencimiento de una trayectoria de "
        + "Monte Carlo es S_T = S₀·exp((b − ½σ²)T + σ√T·Z), con b = r bajo Q y b = μ bajo P, y su pago descontado es "
        + "e⁻ʳᵀ·max(S_T − K, 0) para una opción call o e⁻ʳᵀ·max(K − S_T, 0) para una put. La estimación es "
        + "la media de los pagos descontados sobre las trayectorias hasta el momento y su error estándar es s/√n, con "
        + "s su desviación típica muestral; ambos son estadísticas acumuladas en el orden de las trayectorias "
        + "(Welford). En T = 0 el precio es el pago; cuando σ = 0 y T > 0 es el límite max(S₀ − Ke⁻ʳᵀ, 0) para una "
        + "opción call y max(Ke⁻ʳᵀ − S₀, 0) para una put. En ambos casos las griegas no están definidas.";

    /// <inheritdoc />
    public override string DeltaHedging =>
        "«Black–Scholes y replicación» cubre una opción vendida a lo largo de M trayectorias de precio bajo P, cada "
        + "una de n = max(1, round(252T)) días hábiles, con Δt = T/n y S_i = S_(i−1)·exp((μ − ½σ²)Δt + σ√Δt·Z_i). "
        + "Quien cubre solo conoce su propio modelo: la prima V₀, cada delta Δ y el valor de modelo C_i son valores de "
        + "Black–Scholes con la volatilidad de cobertura σₕ y el tiempo restante (n − i)T/n, y en el paso n el valor "
        + "de modelo es el pago. Quien cubre recibe V₀, compra Δ₀ acciones y guarda el efectivo "
        + "B₀ = V₀ − Δ₀S₀ − κ|Δ₀|S₀, de modo que la primera compra paga el coste proporcional κ. En cada paso el "
        + "efectivo crece hasta B·e^{rΔt} y el precio se mueve; en una fecha de rebalanceo, cada 1, 5, 21 o 63 días "
        + "hábiles desde el paso 0 y antes del paso n, la cobertura se ajusta a la nueva delta y paga la operación con "
        + "su efectivo: B cambia en −(Δ_new − Δ_old)·S − κ·|Δ_new − Δ_old|·S. En T no se negocia ni se paga nada. El "
        + "valor de la cobertura es Π_i = Δ·S_i + B_i y su error es e_i = Π_i − C_i, frente al valor de modelo antes "
        + "de T y frente al pago en T; e₀ = −κ|Δ₀|S₀. En cada paso, la media y la desviación típica muestral de e "
        + "sobre las M trayectorias se calculan en el orden de las trayectorias (Welford), y el error estándar de la "
        + "media es la desviación típica dividida por √M; la desviación típica y el error estándar necesitan al menos "
        + "2 trayectorias. La dispersión de referencia al vencimiento es la aproximación de Kamal y Derman "
        + "e^{rT}·√(π/4)·σ·vega/√R, con vega la vega de Black–Scholes por unidad de σ en la σ verdadera y "
        + "R = ⌈n/d⌉ el número de fechas de rebalanceo, separadas por d días hábiles; está pensada para una opción "
        + "cerca del dinero cubierta con σₕ = σ y sin costes. Cuando σ√T o σₕ√Δt es 0, la pestaña se desactiva.";

    /// <inheritdoc />
    public override string NormalCdf =>
        "Quant calcula por sí mismo la función de distribución normal Φ, con las aproximaciones racionales de "
        + "Chebyshev de W. J. Cody (1969): una función racional para |x| hasta aproximadamente 0.66, una segunda hasta "
        + "√32 y una forma asintótica más allá, con exp(−x²/2) separada en dos factores para que su redondeo siga "
        + "siendo pequeño. La cola menor Φ(−|x|) se calcula directamente, nunca como 1 menos la otra, así que los "
        + "valores p diminutos conservan su precisión; Φ(x) para x > 0 es 1 menos esa cola. Más allá de |x| de "
        + "aproximadamente 38.5 la cola es menor que el menor número positivo de 64 bits, y Quant devuelve 0.";

    /// <inheritdoc />
    public override string UndefinedIsNotZero =>
        "Indefinido no es cero. Sin observaciones no hay media, y con menos de dos no hay varianza. Quant muestra «—» "
        + "y explica por qué, nunca 0 ni un valor desactualizado.";

    /// <inheritdoc />
    public override string TheoryAndSample =>
        "La teoría y la muestra se mantienen separadas. Cada estadística muestral aparece junto al valor que predice "
        + "el modelo, con etiquetas como x̄ y E[X]. No se espera que una muestra finita coincida exactamente con la "
        + "teoría.";

    /// <inheritdoc />
    public override string HistogramsHeading => "Cómo se construyen los histogramas";

    /// <inheritdoc />
    public override IReadOnlyList<string> Histograms { get; } =
    [
        "Distribuciones continuas: las barras son intervalos de igual ancho entre los puntos del 0.1 % y del 99.9 % "
            + "de la distribución, o el extremo de su soporte cuando lo tiene (0 para la exponencial, a y b para la "
            + "uniforme). Los intervalos se desplazan con los parámetros.",
        "Bordes de los intervalos: cada intervalo incluye su borde izquierdo y excluye el derecho, así que un valor "
            + "situado exactamente en el borde entre dos intervalos va al superior. El último intervalo incluye ambos "
            + "bordes.",
        "Distribuciones discretas: una barra por cada número entero desde el punto del 0.05 % hasta el del 99.95 %, "
            + "que contiene al menos el 99.9 % de la probabilidad.",
        "Por debajo y por encima: las observaciones fuera de las barras no se descartan. Se cuentan en «◂ Por debajo "
            + "del rango» y «Por encima del rango ▸» y se incluyen en cada fracción, así que todas las barras más los "
            + "dos contadores suman el 100 %.",
    ];

    /// <inheritdoc />
    public override string YAxisIntro => "El eje Y indica qué se muestra:";

    /// <inheritdoc />
    public override string DiscreteBars =>
        "En una distribución discreta cada barra es una masa de probabilidad: la fracción de observaciones iguales a "
        + "ese valor.";

    /// <inheritdoc />
    public override string AccuracyHeading => "Precisión numérica";

    /// <inheritdoc />
    public override IReadOnlyList<string> Accuracy { get; } =
    [
        "La aritmética usa números de coma flotante de 64 bits, con unas 15 a 16 cifras significativas.",
        "Las fórmulas con forma cerrada (medias, varianzas, probabilidades) coinciden con valores de referencia de "
            + "alta precisión con un error relativo de 10⁻¹² o menos.",
        "El cuantil de la t de Student no tiene forma cerrada; coincide con valores de referencia de alta precisión "
            + "con un error relativo de 10⁻¹⁰ o menos.",
        "La función de distribución normal Φ tampoco tiene forma cerrada; su cola menor coincide con valores de "
            + "referencia de alta precisión con un error relativo de 10⁻¹³ o menos hasta aproximadamente 10⁻³⁰⁰. Las "
            + "lecturas muestran un valor p inferior a 10⁻⁹⁹ como «< 1e−99».",
        "Las lecturas muestran 4 cifras significativas.",
        "El mismo enlace en dos dispositivos: los bits aleatorios son idénticos en todas partes. Funciones como los "
            + "logaritmos pueden diferir en la última cifra entre dispositivos, así que un valor mostrado puede "
            + "diferir hasta en una parte en 10⁹. Muy raramente una observación cae a una distancia de redondeo de un "
            + "borde de intervalo o de un salto de una distribución discreta, y un recuento difiere en uno.",
        "Las pruebas automatizadas de Quant comprueban el generador frente a sus salidas de referencia publicadas, "
            + "las fórmulas frente a valores conocidos y las estadísticas muestrales frente a la teoría en muchas "
            + "ejecuciones simuladas.",
    ];

    /// <inheritdoc />
    public override string NotClaimedHeading => "Lo que no afirmamos";

    /// <inheritdoc />
    public override IReadOnlyList<string> NotClaimed { get; } =
    [
        "Una muestra no es la distribución. Las diferencias entre muestra y teoría son reales y esperables; se "
            + "reducen aproximadamente como 1/√n, pero nunca desaparecen.",
        "Pseudoaleatorio no es aleatorio. A efectos de estos laboratorios, los números se comportan como "
            + "extracciones aleatorias independientes; no son secretos ni impredecibles, y no sirven para "
            + "criptografía ni para juegos de azar.",
        "Misma versión, mismos números. Los resultados son reproducibles dentro de una misma versión del motor; una "
            + "versión nueva puede producir una muestra distinta a partir del mismo enlace.",
        "Los modelos no son el mundo. Las distribuciones y los modelos de Quant son idealizaciones; los datos reales "
            + "rara vez los siguen exactamente.",
    ];

    /// <inheritdoc />
    public override string ReferencesHeading => "Referencias";

    /// <inheritdoc />
    public override IReadOnlyList<string> References { get; } =
    [
        "D. Blackman, S. Vigna, \"Scrambled linear pseudorandom number generators\", ACM TOMS 47(4), 2021 "
            + "(preprint 2018), reference code at prng.di.unimi.it.",
        "G. L. Steele Jr., D. Lea, C. H. Flood, \"Fast splittable pseudorandom number generators\", OOPSLA 2014.",
        "M. J. Wichura, \"Algorithm AS 241: The percentage points of the normal distribution\", Applied Statistics "
            + "37(3), 1988.",
        "W. J. Cody, \"Rational Chebyshev approximations for the error function\", Mathematics of Computation 23, "
            + "1969.",
        "M. Abramowitz, I. A. Stegun (eds.), \"Handbook of Mathematical Functions\", National Bureau of Standards, "
            + "1964, formula 26.5.8.",
        "W. H. Press, S. A. Teukolsky, W. T. Vetterling, B. P. Flannery, \"Numerical Recipes\", 3rd edition, "
            + "Cambridge University Press, 2007, sections 5.2 and 9.4.",
        "B. P. Welford, \"Note on a method for calculating corrected sums of squares and products\", Technometrics "
            + "4(3), 1962.",
        "D. N. Joanes, C. A. Gill, \"Comparing measures of sample skewness and kurtosis\", Journal of the Royal "
            + "Statistical Society, Series D (The Statistician) 47(1), 1998.",
        "P. Pébay, \"Formulas for robust, one-pass parallel computation of covariances and arbitrary-order "
            + "statistical moments\", Sandia report SAND2008-6212, 2008.",
        "P. L'Ecuyer, R. Simard, \"TestU01: A C library for empirical testing of random number generators\", "
            + "ACM TOMS 33(4), 2007.",
    ];
}
