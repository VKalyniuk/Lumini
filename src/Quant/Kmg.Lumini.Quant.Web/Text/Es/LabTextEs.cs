using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Es;

/// <summary>
/// The UI strings every lab shares, in Spanish (spec Q-060, R8): written by the recipe with the
/// glossary (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). Keycap names, symbols
/// and numbers stay as in English (DEC-439, DEC-445).
/// </summary>
public sealed class LabTextEs : LabText
{
    /// <inheritdoc />
    public override string WhatYouSeeHeading => "Qué ves";

    /// <inheritdoc />
    public override string TheoryHeading => "Teoría";

    /// <inheritdoc />
    public override string TryThisHeading => "Prueba esto";

    /// <inheritdoc />
    public override string SetUp(string title) => $"Configurado: {title}.";

    /// <inheritdoc />
    public override string CaveatsHeading => "Advertencias";

    /// <inheritdoc />
    public override string PresetsHeading => "Ajustes predefinidos";

    /// <inheritdoc />
    public override string ResetToDefaults => "Restablecer valores predeterminados";

    /// <inheritdoc />
    public override string ParametersHeading => "Parámetros";

    /// <inheritdoc />
    public override string ReadoutsHeading => "Lecturas";

    /// <inheritdoc />
    public override string CloseParameters => "Cerrar parámetros";

    /// <inheritdoc />
    public override string ShowParameters => "Mostrar parámetros";

    /// <inheritdoc />
    public override string ExpandParameters => "Ampliar parámetros";

    /// <inheritdoc />
    public override string HideParameters => "Ocultar parámetros";

    /// <inheritdoc />
    public override string AllReadouts => "Todas las lecturas";

    /// <inheritdoc />
    public override string SampleColumn => "Muestra";

    /// <inheritdoc />
    public override string TheoryColumn => "Teoría";

    /// <inheritdoc />
    public override string LegendSample => "Muestra (barras rellenas)";

    /// <inheritdoc />
    public override string LegendTheory => "Teoría (discontinua)";

    /// <inheritdoc />
    public override string LegendTheoryDiscrete => "Teoría (marcadores huecos)";

    /// <inheritdoc />
    public override string Playback => "Reproducción";

    /// <inheritdoc />
    public override string Play => "Reproducir";

    /// <inheritdoc />
    public override string Pause => "Pausa";

    /// <inheritdoc />
    public override string Step => "Paso";

    /// <inheritdoc />
    public override string Restart => "Reiniciar";

    /// <inheritdoc />
    public override string RunToEnd => "Ir al final";

    /// <inheritdoc />
    public override string Speed => "Velocidad";

    /// <inheritdoc />
    public override string Progress => "Progreso";

    /// <inheritdoc />
    public override string KeyboardShortcuts => "Atajos de teclado";

    /// <inheritdoc />
    public override string ShortcutHint =>
        "Space: reproducir o pausar · →: avanzar un paso · Home: reiniciar · End: ir al final. No funcionan mientras escribes en un campo o usas un control deslizante.";

    /// <inheritdoc />
    public override string Loading => "Cargando el laboratorio…";

    /// <inheritdoc />
    public override string Seed => "Semilla";

    /// <inheritdoc />
    public override string Copy => "Copiar";

    /// <inheritdoc />
    public override string NewSeed => "Nueva semilla";

    /// <inheritdoc />
    public override string SeedCopied => "Semilla copiada";

    /// <inheritdoc />
    public override string CopyThisSeed => "Copia esta semilla:";

    /// <inheritdoc />
    public override string SeedInvalid => "La semilla debe tener de 1 a 8 caracteres hexadecimales (0-9, a-f).";

    /// <inheritdoc />
    public override string Share => "Compartir";

    /// <inheritdoc />
    public override string ShareLink => "Compartir enlace";

    /// <inheritdoc />
    public override string LinkCopied => "Enlace copiado";

    /// <inheritdoc />
    public override string CopyThisLink => "Copia este enlace:";

    /// <inheritdoc />
    public override string Close => "Cerrar";

    /// <inheritdoc />
    public override string AboutThePaper => "Sobre el artículo";

    /// <inheritdoc />
    public override string AboutTheBook => "Sobre el libro";

    /// <inheritdoc />
    public override string DismissNotice => "Descartar aviso";

    /// <inheritdoc />
    public override string NoScriptNotice =>
        "El laboratorio interactivo necesita JavaScript. Sin él, ves esta vista como una imagen fija.";

    /// <inheritdoc />
    public override string StartFailureNotice =>
        "No se pudo iniciar el laboratorio interactivo. Recarga la página para intentarlo de nuevo.";

    /// <inheritdoc />
    public override string FailureFallbackReason => "el cálculo no pudo terminar con estos valores";

    /// <inheritdoc />
    public override string PartialNotice =>
        "Resultado parcial: " + FailureFallbackReason
        + ". Se muestra la última vista completa; cambia un valor para intentarlo de nuevo.";

    /// <inheritdoc />
    public override string NoResultNotice =>
        "Sin resultado: " + FailureFallbackReason + "; cambia un valor para intentarlo de nuevo.";

    /// <inheritdoc />
    public override string StageStoppedNotice =>
        "La vista interactiva dejó de funcionar. Recarga la página para intentarlo de nuevo.";

    /// <inheritdoc />
    public override string ProgressKeyLabel => "Progreso";

    /// <inheritdoc />
    public override string EngineVersionKeyLabel => "Versión del motor";

    /// <inheritdoc />
    public override string VersionNotice(int linkEngineVersion, int currentEngineVersion) =>
        "Este enlace se creó con otra versión del motor de simulación de Quant "
        + $"(v{linkEngineVersion}; esta página usa v{currentEngineVersion}). "
        + "Se conservan tus ajustes, pero la muestra aleatoria puede ser distinta de la que vio quien te lo envió.";

    /// <inheritdoc />
    public override string RejectedNotice(IEnumerable<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        return "Algunos ajustes de este enlace no eran válidos, así que se usan sus valores predeterminados: "
            + string.Join(", ", labels) + ".";
    }

    /// <inheritdoc />
    public override string RangeMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} debe estar entre {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} y {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string WholeNumberMessage(string symbol, double min, double max) =>
        $"{symbol} debe ser un número entero entre {NumberFormat.Prose.Plain(min)} y {NumberFormat.Prose.Plain(max)}.";

    /// <inheritdoc />
    public override string NumberMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} debe ser un número entre {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} y {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string CommaDecimalMessage => "Usa un punto para los decimales, como 1.5.";

    /// <inheritdoc />
    public override string GapMessage(string lowerSymbol, string upperSymbol, double minGap) =>
        $"{upperSymbol} debe ser al menos {NumberFormat.Prose.Plain(minGap)} mayor que {lowerSymbol}.";

    /// <inheritdoc />
    public override string AllowedRange(double min, double max, string? unit = null) =>
        $"Rango permitido de {NumberFormat.Plain(min)}{UnitSuffix(unit)} a {NumberFormat.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Se necesita al menos 1 observación.",
        NeedsAtLeastObservations needs => $"Se necesitan al menos {NumberFormat.Prose.Integer(needs.Count)} observaciones.",
        NoFiniteMean => "No definido - la ley de los grandes números no se aplica.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string AboveLevelCaption =>
        "Demasiadas extracciones para calcularlas de antemano: esta ejecución se calcula en tu navegador.";

    /// <inheritdoc />
    public override string AboveLevelReason => "Demasiadas extracciones para calcularlas de antemano.";

    /// <inheritdoc />
    public override string Computing => "Calculando…";

    /// <inheritdoc />
    public override string PreviewTagNarrow => "Vista previa: {0} de {1}";

    /// <inheritdoc />
    public override string UpdatingTag => "Actualizando…";

    /// <inheritdoc />
    public override string MeasureP => "Medida P (mundo real)";

    /// <inheritdoc />
    public override string MeasureQ => "Medida Q (neutral al riesgo)";

    /// <inheritdoc />
    public override string UnderP => "Bajo P (mundo real): ";

    /// <inheritdoc />
    public override string UnderQ => "Bajo Q (neutral al riesgo): ";

    // A unit after a bound, joined by a no-break space; nothing without one.
    private static string UnitSuffix(string? unit) => unit is null ? string.Empty : NumberFormat.ProseGroupSeparator + unit;
}
