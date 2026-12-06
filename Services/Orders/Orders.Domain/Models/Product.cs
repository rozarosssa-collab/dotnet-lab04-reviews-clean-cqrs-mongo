namespace Orders.Domain.Models;

/// <summary>
/// Локальна копія назви й ціни товару з каталогу. Залишок на складі сюди навмисно не
/// потрапляє: за політикою дублювання з Лаб. 01 ним володіє лише каталог.
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public DateTime UpdatedAt { get; set; }
}
