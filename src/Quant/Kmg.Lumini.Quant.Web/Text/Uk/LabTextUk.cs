using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The UI strings every lab shares, in Ukrainian (spec Q-060, R8): written by the recipe with the
/// glossary (<c>docs/Quant/spec/09-translation-glossary.md</c>; DEC-440). Keycap names, symbols
/// and numbers stay as in English (DEC-439, DEC-445).
/// </summary>
public sealed class LabTextUk : LabText
{
    /// <inheritdoc />
    public override string WhatYouSeeHeading => "Що ви бачите";

    /// <inheritdoc />
    public override string TheoryHeading => "Теорія";

    /// <inheritdoc />
    public override string TryThisHeading => "Спробуйте";

    /// <inheritdoc />
    public override string SetUp(string title) => $"Налаштовано: {title}.";

    /// <inheritdoc />
    public override string CaveatsHeading => "Застереження";

    /// <inheritdoc />
    public override string PresetsHeading => "Готові налаштування";

    /// <inheritdoc />
    public override string ResetToDefaults => "Скинути до типових";

    /// <inheritdoc />
    public override string ParametersHeading => "Параметри";

    /// <inheritdoc />
    public override string ReadoutsHeading => "Показники";

    /// <inheritdoc />
    public override string CloseParameters => "Закрити параметри";

    /// <inheritdoc />
    public override string ShowParameters => "Показати параметри";

    /// <inheritdoc />
    public override string ExpandParameters => "Розгорнути параметри";

    /// <inheritdoc />
    public override string HideParameters => "Сховати параметри";

    /// <inheritdoc />
    public override string AllReadouts => "Усі показники";

    /// <inheritdoc />
    public override string SampleColumn => "Вибірка";

    /// <inheritdoc />
    public override string TheoryColumn => "Теорія";

    /// <inheritdoc />
    public override string LegendSample => "Вибірка (заповнені стовпці)";

    /// <inheritdoc />
    public override string LegendTheory => "Теорія (пунктир)";

    /// <inheritdoc />
    public override string LegendTheoryDiscrete => "Теорія (контурні маркери)";

    /// <inheritdoc />
    public override string Playback => "Відтворення";

    /// <inheritdoc />
    public override string Play => "Відтворити";

    /// <inheritdoc />
    public override string Pause => "Пауза";

    /// <inheritdoc />
    public override string Step => "Крок";

    /// <inheritdoc />
    public override string Restart => "Спочатку";

    /// <inheritdoc />
    public override string RunToEnd => "До кінця";

    /// <inheritdoc />
    public override string Speed => "Швидкість";

    /// <inheritdoc />
    public override string Progress => "Прогрес";

    /// <inheritdoc />
    public override string KeyboardShortcuts => "Клавіатурні скорочення";

    /// <inheritdoc />
    public override string ShortcutHint =>
        "Space: відтворити або пауза · →: крок · Home: спочатку · End: до кінця. Не діють, поки ви вводите текст у поле або рухаєте повзунок.";

    /// <inheritdoc />
    public override string Loading => "Завантаження лабораторії…";

    /// <inheritdoc />
    public override string Seed => "Зерно";

    /// <inheritdoc />
    public override string Copy => "Копіювати";

    /// <inheritdoc />
    public override string NewSeed => "Нове зерно";

    /// <inheritdoc />
    public override string SeedCopied => "Зерно скопійовано";

    /// <inheritdoc />
    public override string CopyThisSeed => "Скопіюйте це зерно:";

    /// <inheritdoc />
    public override string SeedInvalid => "Зерно має містити від 1 до 8 шістнадцяткових символів (0-9, a-f).";

    /// <inheritdoc />
    public override string Share => "Поділитися";

    /// <inheritdoc />
    public override string ShareLink => "Поділитися посиланням";

    /// <inheritdoc />
    public override string LinkCopied => "Посилання скопійовано";

    /// <inheritdoc />
    public override string CopyThisLink => "Скопіюйте це посилання:";

    /// <inheritdoc />
    public override string Close => "Закрити";

    /// <inheritdoc />
    public override string AboutThePaper => "Про статтю";

    /// <inheritdoc />
    public override string AboutTheBook => "Про книгу";

    /// <inheritdoc />
    public override string DismissNotice => "Закрити повідомлення";

    /// <inheritdoc />
    public override string NoScriptNotice =>
        "Інтерактивній лабораторії потрібен JavaScript. Без нього ви бачите цей вигляд як нерухоме зображення.";

    /// <inheritdoc />
    public override string StartFailureNotice =>
        "Не вдалося запустити інтерактивну лабораторію. Перезавантажте сторінку, щоб спробувати ще раз.";

    /// <inheritdoc />
    public override string FailureFallbackReason => "обчислення не вдалося завершити з цими значеннями";

    /// <inheritdoc />
    public override string PartialNotice =>
        "Частковий результат: " + FailureFallbackReason
        + ". Показано останній повний вигляд; змініть значення, щоб спробувати ще раз.";

    /// <inheritdoc />
    public override string NoResultNotice =>
        "Немає результату: " + FailureFallbackReason + "; змініть значення, щоб спробувати ще раз.";

    /// <inheritdoc />
    public override string StageStoppedNotice =>
        "Інтерактивний вигляд перестав працювати. Перезавантажте сторінку, щоб спробувати ще раз.";

    /// <inheritdoc />
    public override string ProgressKeyLabel => "Прогрес";

    /// <inheritdoc />
    public override string EngineVersionKeyLabel => "Версія рушія";

    /// <inheritdoc />
    public override string VersionNotice(int linkEngineVersion, int currentEngineVersion) =>
        "Це посилання створено іншою версією симуляційного рушія Quant "
        + $"(v{linkEngineVersion}; ця сторінка використовує v{currentEngineVersion}). "
        + "Ваші налаштування збережено, але випадкова вибірка може відрізнятися від тієї, яку бачив відправник.";

    /// <inheritdoc />
    public override string RejectedNotice(IEnumerable<string> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        return "Деякі налаштування в цьому посиланні були недійсні, тому використано їхні типові значення: "
            + string.Join(", ", labels) + ".";
    }

    /// <inheritdoc />
    public override string RangeMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} має бути від {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} до {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string WholeNumberMessage(string symbol, double min, double max) =>
        $"{symbol} має бути цілим числом від {NumberFormat.Prose.Plain(min)} до {NumberFormat.Prose.Plain(max)}.";

    /// <inheritdoc />
    public override string NumberMessage(string symbol, double min, double max, string? unit = null) =>
        $"{symbol} має бути числом від {NumberFormat.Prose.Plain(min)}{UnitSuffix(unit)} до {NumberFormat.Prose.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string CommaDecimalMessage => "Використовуйте крапку для десяткових дробів, наприклад 1.5.";

    /// <inheritdoc />
    public override string GapMessage(string lowerSymbol, string upperSymbol, double minGap) =>
        $"{upperSymbol} має бути більшим за {lowerSymbol} щонайменше на {NumberFormat.Prose.Plain(minGap)}.";

    /// <inheritdoc />
    public override string AllowedRange(double min, double max, string? unit = null) =>
        $"Допустимий діапазон від {NumberFormat.Plain(min)}{UnitSuffix(unit)} до {NumberFormat.Plain(max)}{UnitSuffix(unit)}.";

    /// <inheritdoc />
    public override string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Потрібне щонайменше 1 спостереження.",
        NeedsAtLeastObservations needs =>
            $"Потрібно щонайменше {NumberFormat.Prose.Integer(needs.Count)} {Observations(needs.Count)}.",
        NoFiniteMean => "Не визначено - закон великих чисел не діє.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    /// <inheritdoc />
    public override string AboveLevelCaption =>
        "Забагато значень, щоб обчислити їх заздалегідь: цей запуск обчислюється у вашому браузері.";

    /// <inheritdoc />
    public override string AboveLevelReason => "Забагато значень, щоб обчислити їх заздалегідь.";

    /// <inheritdoc />
    public override string Computing => "Обчислення…";

    /// <inheritdoc />
    public override string PreviewTagNarrow => "Попередній перегляд: {0} з {1}";

    /// <inheritdoc />
    public override string UpdatingTag => "Оновлення…";

    /// <inheritdoc />
    public override string MeasureP => "Міра P (реальний світ)";

    /// <inheritdoc />
    public override string MeasureQ => "Міра Q (ризик-нейтральна)";

    /// <inheritdoc />
    public override string UnderP => "За мірою P (реальний світ): ";

    /// <inheritdoc />
    public override string UnderQ => "За мірою Q (ризик-нейтральна): ";

    // "спостереження" after a count ending in 1-4 (not 11-14), "спостережень" otherwise.
    private static string Observations(long count) =>
        count % 10 is >= 1 and <= 4 && count % 100 is < 11 or > 14 ? "спостереження" : "спостережень";

    // A unit after a bound, joined by a no-break space; nothing without one.
    private static string UnitSuffix(string? unit) => unit is null ? string.Empty : NumberFormat.ProseGroupSeparator + unit;
}
