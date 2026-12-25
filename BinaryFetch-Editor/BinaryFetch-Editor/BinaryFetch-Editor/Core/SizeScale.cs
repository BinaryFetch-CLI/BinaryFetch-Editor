namespace BinaryFetchEditor.Core;

/// <summary>Slider position 0..1000 to size percent: the middle is 100%, the end is 500%.</summary>
public static class SizeScale
{
    public const double Max = 1000;

    public static double ToPercent(double position) =>
        Math.Round(position <= 500 ? 1 + position / 500 * 99 : 100 + (position - 500) / 500 * 400);

    public static double ToPosition(double percent)
    {
        percent = Math.Clamp(percent, 1, 500);
        return percent <= 100 ? (percent - 1) / 99 * 500 : 500 + (percent - 100) / 400 * 500;
    }
}
