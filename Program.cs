using Spectre.Console;
using KHinsiderDL;

AnsiConsole.Clear();

AnsiConsole.Write(
    new FigletText("KHinsiderDL")
        .Centered()
        .Color(Color.Cyan));

AnsiConsole.Write(
    new Panel("Kingdom Hearts Insider Downloader")
        .BorderColor(Color.Cyan)
        .Header("Welcome")
        .Expand());

string albumUrl = AnsiConsole.Prompt(
    new TextPrompt<string>("Enter [green]album URL[/]:")
        .Validate(url =>
            Uri.IsWellFormedUriString(url, UriKind.Absolute)
                ? ValidationResult.Success()
                : ValidationResult.Error("[red]Invalid URL[/]")));

TrackFormat format = AnsiConsole.Prompt(
    new SelectionPrompt<TrackFormat>()
        .Title("Select format")
        .AddChoices(TrackFormat.MP3, TrackFormat.FLAC));

int parallelCount = AnsiConsole.Prompt(
    new TextPrompt<int>("Concurrent downloads?")
        .DefaultValue(3)
        .Validate(v => v is >= 1 and <= 10));

Album album = null;

// ✅ ONE status, top-level
await AnsiConsole.Status()
    .Spinner(Spinner.Known.Dots)
    .SpinnerStyle("cyan")
    .StartAsync("Loading album...", async _ => { album = await Album.CreateAsync(albumUrl); });

if (album == null) return;

AnsiConsole.MarkupLine($"[yellow]Album:[/] {album.Title}");
AnsiConsole.MarkupLine($"[cyan]Tracks:[/] {album.Tracks.Count}");

await AnsiConsole.Progress()
    .AutoClear(false)
    .Columns(
        new TaskDescriptionColumn(),
        new ProgressBarColumn(),
        new PercentageColumn(),
        new SpinnerColumn())
    .StartAsync(async ctx =>
    {
        ProgressTask task = ctx.AddTask("Downloading tracks",true, album.Tracks.Count);
        await album.DownloadAsync(format, parallelCount, () => task.Increment(1));
    });

AnsiConsole.Write(
    new Panel("[green]All downloads completed[/]")
        .BorderColor(Color.Green)
        .Expand());

AnsiConsole.MarkupLine("[grey]Press any key to exit...[/]");
Console.ReadKey();