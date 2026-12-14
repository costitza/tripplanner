using System.Text.RegularExpressions;
using System.Web;

namespace TripPlanner.Helpers;

public static class EmbedLink
{
    public static string? ToEmbedUrl(string link)
    {
        if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri))
        {
            return null;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host.StartsWith("www."))
        {
            host = host[4..];
        }
        else if (host.StartsWith("m."))
        {
            host = host[2..];
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/');

        var youtubeId = host switch
        {
            "youtu.be" => segments[0],
            "youtube.com" when segments[0] == "watch" => HttpUtility.ParseQueryString(uri.Query)["v"],
            "youtube.com" when segments.Length == 2 && segments[0] is "embed" or "shorts" => segments[1],
            _ => null
        };

        if (youtubeId is not null && Regex.IsMatch(youtubeId, "^[A-Za-z0-9_-]{11}$"))
        {
            return $"https://www.youtube.com/embed/{youtubeId}";
        }

        var vimeoId = host switch
        {
            "vimeo.com" => segments[0],
            "player.vimeo.com" when segments.Length == 2 && segments[0] == "video" => segments[1],
            _ => null
        };

        if (vimeoId is not null && Regex.IsMatch(vimeoId, "^[0-9]+$"))
        {
            return $"https://player.vimeo.com/video/{vimeoId}";
        }

        return null;
    }
}