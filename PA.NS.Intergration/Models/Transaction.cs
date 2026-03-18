namespace PA.NS.Intergration.Models;

public class Transaction(string id, string name, string epic)
{
    public string ID { get; set; } = id;
    public string Name { get; set; } = name;
    public string Epic { get; set; } = epic;
}