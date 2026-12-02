namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The home page's strings in Spanish (spec Q-059, R16; the copy file's *HomeText*). The hero's
/// number is grouped as the English source groups it (U+202F).
/// </summary>
public sealed class HomeTextEs : HomeText
{
    /// <inheritdoc />
    public override string Title =>
        "Quant - laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas";

    /// <inheritdoc />
    public override string Description =>
        "Laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas. Cambia un parámetro, "
        + "observa cómo responde el modelo y comparte cualquier estado con un enlace.";

    /// <inheritdoc />
    public override string Headline => "Mira cómo ocurre la probabilidad.";

    /// <inheritdoc />
    public override string Pitch =>
        "Quant es un conjunto de laboratorios interactivos de probabilidad, estadística y finanzas cuantitativas. "
        + "Arrastra un parámetro y el modelo cambia de forma ante tus ojos; pulsa reproducir y observa cómo se forma "
        + "una muestra, un sorteo aleatorio cada vez. Todos los laboratorios son gratuitos, se ejecutan en tu "
        + "navegador y te dan un enlace que reproduce exactamente lo que ves.";

    /// <inheritdoc />
    public override string PrimaryAction => "Empieza por Distribuciones";

    /// <inheritdoc />
    public override string SecondaryAction => "Ver todos los laboratorios";

    /// <inheritdoc />
    public override string StartHereHeading => "Empieza aquí";

    /// <inheritdoc />
    public override string PauseAnimation => "Pausar animación";

    /// <inheritdoc />
    public override string PlayAnimation => "Reproducir animación";

    /// <inheritdoc />
    public override string ReplayAnimation => "Repetir animación";

    /// <inheritdoc />
    public override string OpenInLab => "Abrir esto en el laboratorio";

    /// <inheritdoc />
    public override string HeroAlternative =>
        "Ejemplo animado: 5 000 sorteos aleatorios de una distribución normal llenan un histograma que se "
        + "asienta sobre la campana.";
}
