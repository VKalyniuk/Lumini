namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The home page's strings in Ukrainian (spec Q-059, R16; the copy file's *HomeText*). The hero's
/// number is grouped as the English source groups it (U+202F).
/// </summary>
public sealed class HomeTextUk : HomeText
{
    /// <inheritdoc />
    public override string Title =>
        "Quant - інтерактивні лабораторії з теорії ймовірностей, статистики та кількісних фінансів";

    /// <inheritdoc />
    public override string Description =>
        "Інтерактивні лабораторії з теорії ймовірностей, статистики та кількісних фінансів. Змініть параметр, "
        + "подивіться, як відповідає модель, і поділіться будь-яким станом за посиланням.";

    /// <inheritdoc />
    public override string Headline => "Побачте ймовірність у дії.";

    /// <inheritdoc />
    public override string Pitch =>
        "Quant - це набір інтерактивних лабораторій з теорії ймовірностей, статистики та кількісних фінансів. "
        + "Потягніть параметр - і модель змінює форму просто перед вами; натисніть «Відтворити» - і вибірка наростає, "
        + "по одному випадковому значенню за раз. Кожна лабораторія безкоштовна, працює у вашому браузері й дає "
        + "посилання, яке відтворює саме те, що ви бачите.";

    /// <inheritdoc />
    public override string PrimaryAction => "Почніть із розподілів";

    /// <inheritdoc />
    public override string SecondaryAction => "Усі лабораторії";

    /// <inheritdoc />
    public override string StartHereHeading => "Почніть звідси";

    /// <inheritdoc />
    public override string PauseAnimation => "Призупинити анімацію";

    /// <inheritdoc />
    public override string PlayAnimation => "Відтворити анімацію";

    /// <inheritdoc />
    public override string ReplayAnimation => "Повторити анімацію";

    /// <inheritdoc />
    public override string OpenInLab => "Відкрити це в лабораторії";

    /// <inheritdoc />
    public override string HeroAlternative =>
        "Анімований приклад: 5 000 випадкових значень із нормального розподілу заповнюють гістограму, яка лягає "
        + "на дзвоноподібну криву.";
}
