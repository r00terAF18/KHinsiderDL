using HtmlAgilityPack;
using Flurl.Http;

namespace KHinsiderDL;

public class Album
{
    private const string BASE_URL = "https://downloads.khinsider.com";
    private readonly HtmlWeb _web = new();
    private HtmlDocument _doc = new();

    public string Title { get; private set; } = "Unknown";
    public string Link { get; }
    public List<Track> Tracks { get; private set; } = new();

    private Album(string link) => Link = link;

    public static async Task<Album> CreateAsync(string link)
    {
        Album album = new Album(link);
        await album.LoadAsync();
        return album;
    }

    private async Task LoadAsync()
    {
        _doc = await _web.LoadFromWebAsync(Link);
        Title = _doc.DocumentNode
            .SelectSingleNode("//div[@id='pageContent']/h2")
            ?.InnerText.Trim() ?? "Unknown";

        Tracks = _doc.DocumentNode
            .SelectNodes("//td[@class='clickable-row']")
            ?.Where(td => !td.Attributes.Contains("align"))
            .Select(td => new Track
            {
                Name = td.SelectSingleNode(".//a")?.InnerText.Trim() ?? "Unknown",
                Link = td.SelectSingleNode(".//a")?.GetAttributeValue("href", "")
            })
            .Where(t => !string.IsNullOrEmpty(t.Link))
            .ToList() ?? new();

        await ResolveDownloadLinksAsync();
    }

    private async Task ResolveDownloadLinksAsync()
    {
        foreach (Track track in Tracks)
        {
            HtmlDocument doc = await _web.LoadFromWebAsync(BASE_URL + track.Link);
            foreach (HtmlNode span in doc.DocumentNode.SelectNodes("//span[@class='songDownloadLink']"))
            {
                if (span.InnerText.Contains("mp3", StringComparison.OrdinalIgnoreCase))
                    track.MP3_Link = span.ParentNode.GetAttributeValue("href", "");

                if (span.InnerText.Contains("flac", StringComparison.OrdinalIgnoreCase))
                    track.FLAC_Link = span.ParentNode.GetAttributeValue("href", "");
            }
        }
    }

    public async Task DownloadAsync(
        TrackFormat format,
        int parallelCount,
        Action onTrackCompleted)
    {
        string root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            "KHINSIDER",
            Sanitize(Title));

        Directory.CreateDirectory(root);

        ParallelOptions options = new ParallelOptions
        {
            MaxDegreeOfParallelism = parallelCount
        };
        
        Random rSleep = new Random();

        await Parallel.ForEachAsync(Tracks, options, async (track, token) =>
        {
            string url = format == TrackFormat.FLAC
                ? track.FLAC_Link
                : track.MP3_Link;

            if (string.IsNullOrEmpty(url))
                return;

            string ext = format == TrackFormat.FLAC ? ".flac" : ".mp3";

            await url.DownloadFileAsync(
                root,
                Sanitize(track.Name) + ext,
                cancellationToken: token);

            onTrackCompleted();
            
            Thread.Sleep(rSleep.Next(500, 5500));
        });
    }

    private static string Sanitize(string input) =>
        string.Concat(input.Select(c =>
            Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}

public enum TrackFormat
{
    MP3,
    FLAC
}

public class Track
{
    public string Name { get; set; } = "";
    public string Link { get; set; } = "";
    public string MP3_Link { get; set; } = "";
    public string FLAC_Link { get; set; } = "";
}