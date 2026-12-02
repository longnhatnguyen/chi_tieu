namespace ChiTieu.Models;

public static class TienExt
{
	public static string ToK(this decimal v)
	{
		return v.ToString("#,##0.###") + "K";
	}
}
