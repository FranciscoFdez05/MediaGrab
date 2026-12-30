using System.Collections.Generic;
using System.Linq;

namespace MediaGrab.Models;

/// <summary>
/// Opción del selector de calidad. <see cref="Value"/> se interpreta según el formato
/// (ver <see cref="DownloadRequest.Quality"/>).
/// </summary>
internal sealed class QualityOption
{
    private QualityOption(string text, int value)
    {
        Text = text;
        Value = value;
    }

    public string Text { get; }

    public int Value { get; }

    /// <param name="format">Formato elegido.</param>
    /// <param name="availableHeights">Alturas que ofrece el vídeo, si se conocen por la vista previa.</param>
    public static IReadOnlyList<QualityOption> For(DownloadFormat format, IReadOnlyList<int> availableHeights = null)
    {
        if (format == DownloadFormat.Mp3)
        {
            return Audio;
        }

        if (availableHeights == null || availableHeights.Count == 0)
        {
            return Video;
        }

        List<int> heights = availableHeights.Distinct().OrderByDescending(height => height).ToList();

        return new[] { new QualityOption($"La mejor ({heights[0]}p)", 0) }
            .Concat(heights.Select(height => new QualityOption($"{height}p", height)))
            .ToArray();
    }

    /// <summary>
    /// Índice de la opción más parecida a la calidad preferida sin superarla. Si todas la superan, la menor.
    /// </summary>
    public static int IndexOfClosest(IReadOnlyList<QualityOption> options, int wanted)
    {
        if (wanted <= 0)
        {
            return 0;
        }

        // Las opciones van de mayor a menor, con "La mejor" (0) al principio.
        for (int i = 1; i < options.Count; i++)
        {
            if (options[i].Value <= wanted)
            {
                return i;
            }
        }

        return options.Count - 1;
    }

    public override string ToString() => Text;

    private static readonly QualityOption[] Video =
    {
        new QualityOption("La mejor", 0),
        new QualityOption("2160p (4K)", 2160),
        new QualityOption("1440p", 1440),
        new QualityOption("1080p", 1080),
        new QualityOption("720p", 720),
        new QualityOption("480p", 480),
        new QualityOption("360p", 360)
    };

    private static readonly QualityOption[] Audio =
    {
        new QualityOption("La mejor", 0),
        new QualityOption("320 kbps", 320),
        new QualityOption("192 kbps", 192),
        new QualityOption("128 kbps", 128)
    };
}
