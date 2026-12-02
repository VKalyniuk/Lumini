namespace Kmg.Lumini.Quant.Web.Text.Uk;

/// <summary>
/// The About page's copy in Ukrainian (spec Q-059, R16; the copy file's *AboutText*). The video
/// title and the references stay English (R18).
/// </summary>
public sealed class AboutTextUk : AboutText
{
    /// <inheritdoc />
    public override string Title => "Про проєкт - Quant";

    /// <inheritdoc />
    public override string Description =>
        "Що таке Quant, що доступно зараз, що буде далі, а також статті й джерела, на яких він ґрунтується.";

    /// <inheritdoc />
    public override string Heading => "Про Quant";

    /// <inheritdoc />
    public override string WhatQuantIsHeading => "Що таке Quant";

    /// <inheritdoc />
    public override string WhatQuantIs =>
        "Quant - це місце, де можна вивчати математику випадковості й ринків, граючися з нею. Кожна лабораторія "
        + "бере одну ідею - розподіл, середнє, випадкове блукання, ціну опціону - і перетворює її на модель, яку "
        + "можна змінювати й запускати. Ви бачите, що передбачає теорія, поруч із тим, що насправді робить випадкова "
        + "вибірка, і можете поділитися будь-яким станом за посиланням. Quant - для допитливих, студентів, "
        + "розробників і аналітиків, а також для викладачів, які хочуть показати ідею на занятті. Кожна лабораторія "
        + "безкоштовна й не потребує облікового запису.";

    /// <inheritdoc />
    public override string RoadmapHeading => "Дорожня карта";

    /// <inheritdoc />
    public override string NowLabel => "Доступно зараз";

    /// <inheritdoc />
    public override string NextLabel => "Далі";

    /// <inheritdoc />
    public override string Next => "Portfolio Lab - лабораторія для дослідження довгострокових портфелів.";

    /// <inheritdoc />
    public override string CreditsHeading => "Подяки та джерела";

    /// <inheritdoc />
    public override string VideoLead => "Фінансові лабораторії йдуть за відео Романа Паолуччі (Roman Paolucci)";

    /// <inheritdoc />
    public override string MethodologyLead => "Як працюють симуляції, з власними джерелами: дивіться";
}
