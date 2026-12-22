namespace LamsatBeauty.Api.Models;

// One row per year; incremented atomically so concurrent orders never share a number.
public class OrderNumberCounter
{
    public int Year { get; set; }
    public int LastNumber { get; set; }
}
