namespace SheriffOfNottingham.Models;

public class BagData
{
    public List<int> CardIndexes { get; init; } = new();
    public string AnnouncedProduct { get; init; } = "";

    public int AnnouncedCount => CardIndexes.Count;
}
