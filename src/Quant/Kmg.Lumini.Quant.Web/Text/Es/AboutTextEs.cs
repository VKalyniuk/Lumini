namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The About page's copy in Spanish (spec Q-059, R16; the copy file's *AboutText*). The video
/// title and the references stay English (R18).
/// </summary>
public sealed class AboutTextEs : AboutText
{
    /// <inheritdoc />
    public override string Title => "Acerca de - Quant";

    /// <inheritdoc />
    public override string Description =>
        "Qué es Quant, qué está disponible ahora, qué viene después, y los artículos y fuentes en los que se basa.";

    /// <inheritdoc />
    public override string Heading => "Acerca de Quant";

    /// <inheritdoc />
    public override string WhatQuantIsHeading => "Qué es Quant";

    /// <inheritdoc />
    public override string WhatQuantIs =>
        "Quant es un lugar para aprender las matemáticas del azar y de los mercados jugando con ellas. Cada "
        + "laboratorio toma una idea - una distribución, una media, un paseo aleatorio, el precio de una opción - y "
        + "la convierte en un modelo que puedes cambiar y ejecutar. Ves lo que predice la teoría junto a lo que hace "
        + "realmente una muestra aleatoria, y puedes compartir cualquier estado con un enlace. Quant es para "
        + "personas curiosas, estudiantes, desarrolladores y analistas, y para docentes que quieren mostrar una idea "
        + "en clase. Todos los laboratorios son gratuitos y no necesitan cuenta.";

    /// <inheritdoc />
    public override string RoadmapHeading => "Hoja de ruta";

    /// <inheritdoc />
    public override string NowLabel => "Disponible ahora";

    /// <inheritdoc />
    public override string NextLabel => "Próximamente";

    /// <inheritdoc />
    public override string Next => "un Portfolio Lab para explorar carteras a largo plazo.";

    /// <inheritdoc />
    public override string CreditsHeading => "Créditos y referencias";

    /// <inheritdoc />
    public override string VideoLead => "Los laboratorios de finanzas siguen el vídeo de Roman Paolucci";

    /// <inheritdoc />
    public override string MethodologyLead => "Cómo funcionan las simulaciones, con sus propias referencias: consulta";
}
