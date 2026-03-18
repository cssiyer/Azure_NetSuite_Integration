using System.Text.RegularExpressions;

namespace PA.EDI.Model;

public abstract class EdiAttribute : Attribute
{
    public override string ToString() => Regex.Replace(GetType().Name, "Edi(.*)Attribute", "$1");
}
