namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The catalogue's strings in Spanish (spec Q-059, R16; the copy file's *CatalogueText*): lab
/// titles and group labels from the glossary (DEC-440), questions and prerequisites per lab.
/// </summary>
public sealed class CatalogueTextEs : CatalogueText
{
    /// <inheritdoc />
    public override string PageTitle => "Laboratorios - Quant";

    /// <inheritdoc />
    public override string Description =>
        "Todos los laboratorios de Quant: modelos interactivos de probabilidad, estadística y finanzas "
        + "cuantitativas, cada uno con sus requisitos previos y su tiempo estimado.";

    /// <inheritdoc />
    public override string Heading => "Laboratorios";

    /// <inheritdoc />
    public override string Intro =>
        "Cada laboratorio es un modelo con el que puedes jugar. Cambia un parámetro y la imagen responde al "
        + "instante; pulsa reproducir y observa cómo se acumula el azar. Cada laboratorio indica lo que necesitas "
        + "saber antes de empezar.";

    /// <inheritdoc />
    public override string PrerequisitesLabel => "Requisitos previos";

    /// <inheritdoc />
    public override string EstimatedTimeLabel => "Tiempo estimado";

    /// <inheritdoc />
    public override string Lab01Title => "Distribuciones";

    /// <inheritdoc />
    public override string Lab01Question =>
        "¿Cómo es una muestra de una distribución y cómo se acerca a la forma de la distribución?";

    /// <inheritdoc />
    public override string Lab01Prerequisites => "álgebra de secundaria";

    /// <inheritdoc />
    public override string Lab02Title => "Ley de los grandes números";

    /// <inheritdoc />
    public override string Lab02Question => "¿Por qué se estabiliza la media de muchos sorteos, y a qué velocidad?";

    /// <inheritdoc />
    public override string Lab02Prerequisites => "álgebra de secundaria; ayuda el laboratorio Distribuciones";

    /// <inheritdoc />
    public override string Lab03Title => "Teorema central del límite";

    /// <inheritdoc />
    public override string Lab03Question => "¿Por qué las medias de casi cualquier cosa parecen normales?";

    /// <inheritdoc />
    public override string Lab03Prerequisites =>
        "álgebra de secundaria; ayuda el laboratorio Ley de los grandes números";

    /// <inheritdoc />
    public override string Lab04Title => "Estimación e intervalos de confianza";

    /// <inheritdoc />
    public override string Lab04Question => "¿Qué promete realmente una «confianza del 95 %»?";

    /// <inheritdoc />
    public override string Lab04Prerequisites =>
        "álgebra de secundaria; ayuda el laboratorio Teorema central del límite";

    /// <inheritdoc />
    public override string Lab05Title => "Contrastes de hipótesis";

    /// <inheritdoc />
    public override string Lab05Question =>
        "¿Qué significan el nivel de significación, los rechazos falsos y la potencia?";

    /// <inheritdoc />
    public override string Lab05Prerequisites =>
        "álgebra de secundaria; ayuda el laboratorio Estimación e intervalos de confianza";

    /// <inheritdoc />
    public override string Lab06Title => "Paseos aleatorios";

    /// <inheritdoc />
    public override string Lab06Question =>
        "¿Cuánto se aleja un paseo aleatorio, y cuánto más predecible es la multitud de paseos que un solo paseo?";

    /// <inheritdoc />
    public override string Lab06Prerequisites =>
        "álgebra de secundaria; ayuda el laboratorio Teorema central del límite";

    /// <inheritdoc />
    public override string Lab07Title => "Monte Carlo";

    /// <inheritdoc />
    public override string Lab07Question =>
        "¿Cómo calcula el azar un número determinista, y con qué precisión tras N sorteos?";

    /// <inheritdoc />
    public override string Lab07Prerequisites =>
        "álgebra de secundaria; ayuda el laboratorio Ley de los grandes números";

    /// <inheritdoc />
    public override string Lab08Title => "Bachelier y el movimiento browniano";

    /// <inheritdoc />
    public override string Lab08Question =>
        "¿Qué es el movimiento browniano y cómo es un modelo de precios basado en él?";

    /// <inheritdoc />
    public override string Lab08Prerequisites =>
        "cálculo de primer curso y probabilidad básica; ayuda el laboratorio Paseos aleatorios";

    /// <inheritdoc />
    public override string Lab09Title => "Sharpe y el CAPM";

    /// <inheritdoc />
    public override string Lab09Question =>
        "¿Qué parte del riesgo de un activo es riesgo de mercado, qué significan α y β, y con qué precisión "
        + "podemos estimarlos?";

    /// <inheritdoc />
    public override string Lab09Prerequisites =>
        "estadística básica (media, varianza, ajuste de una recta); ayuda el laboratorio Contrastes de hipótesis";

    /// <inheritdoc />
    public override string Lab10Title => "Black–Scholes y replicación";

    /// <inheritdoc />
    public override string Lab10Question =>
        "¿Por qué una opción tiene un precio único que no depende de la rentabilidad esperada, y qué ocurre cuando la "
        + "cobertura no es continua?";

    /// <inheritdoc />
    public override string Lab10Prerequisites =>
        "probabilidad básica y la distribución normal; ayuda el laboratorio Bachelier y el movimiento browniano";

    /// <inheritdoc />
    public override string Lab11Title => "Dupire y la volatilidad local";

    /// <inheritdoc />
    public override string Lab11Question =>
        "¿Cómo se convierte toda una superficie de precios de opciones en una volatilidad que depende del tiempo y "
        + "del precio, y por qué es frágil?";

    /// <inheritdoc />
    public override string Lab11Prerequisites =>
        "derivadas parciales y volatilidad implícita; ayuda el laboratorio Black–Scholes y replicación";

    /// <inheritdoc />
    public override string Lab12Title => "Carr–Madan y la valoración con FFT";

    /// <inheritdoc />
    public override string Lab12Question =>
        "¿Cómo se calcula de una vez toda una franja de precios de opciones a partir de una función característica, "
        + "y qué controla su precisión?";

    /// <inheritdoc />
    public override string Lab12Prerequisites =>
        "cálculo de primer curso, probabilidad básica y números complejos; ayuda el laboratorio Black–Scholes y "
        + "replicación";

    /// <inheritdoc />
    public override string Lab13Title => "Distribuciones conjuntas, covarianza y correlación";

    /// <inheritdoc />
    public override string Lab13Question =>
        "¿Cómo varían juntas dos magnitudes aleatorias, qué miden la covarianza y la correlación, y qué se les "
        + "escapa?";

    /// <inheritdoc />
    public override string Lab13Prerequisites => "álgebra de secundaria; ayuda el laboratorio Distribuciones";

    /// <inheritdoc />
    public override string Lab14Title => "Regresión lineal y mínimos cuadrados";

    /// <inheritdoc />
    public override string Lab14Question =>
        "¿Qué recta se ajusta mejor a una nube de puntos, cuánta confianza merece su pendiente y qué puede "
        + "estropearla?";

    /// <inheritdoc />
    public override string Lab14Prerequisites =>
        "estadística básica (media, varianza, contrastes de hipótesis); ayuda el laboratorio Distribuciones "
        + "conjuntas, covarianza y correlación";

    /// <inheritdoc />
    public override string Lab15Title => "Heston y la volatilidad estocástica";

    /// <inheritdoc />
    public override string Lab15Question =>
        "¿Qué les pasa a los precios de las opciones cuando la propia volatilidad es aleatoria, y qué parámetro da "
        + "forma a la sonrisa de volatilidad implícita?";

    /// <inheritdoc />
    public override string Lab15Prerequisites =>
        "precios de opciones, volatilidad implícita y movimiento browniano; ayuda el laboratorio Dupire y la "
        + "volatilidad local";

    /// <inheritdoc />
    public override string ProbabilityAndStatisticsLabel => "Probabilidad y estadística";

    /// <inheritdoc />
    public override string QuantitativeFinanceLabel => "Finanzas cuantitativas";

    /// <inheritdoc />
    public override string Time(int minutes) => $"Unos {minutes} min";
}
