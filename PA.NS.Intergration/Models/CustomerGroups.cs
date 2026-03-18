namespace PA.NS.Intergration.Models;

public class CustomerGroups(string customerGroup, string companyName, string primaryCurrency, string childOf, int decimalFormat, string customerLanguage)
{
    public string CustomerGroup { get; set; } = customerGroup;
    public string CompanyName { get; set; } = companyName;
    public string PrimaryCurrency { get; set; } = primaryCurrency;
    public string ChildOf { get; set; } = childOf;
    public int DecimalFormat { get; set; } = decimalFormat;
    public string CustomerLanguage { get; set; } = customerLanguage;
}

public class Language(string id, string name, string epic)
{
    public string ID { get; set; } = id;
    public string Name { get; set; } = name;
    public string Epic { get; set; } = epic;
}

public class Currency(string currencyCode, string currencyName)
{
    public string CurrencyCode { get; set; } = currencyCode;
    public string CurrencyName { get; set; } = currencyName;
}

public class NumberFormat(int id, string Name)
{
    public int ID { get; set; } = id;
    public string Name { get; set; } = Name;
}
