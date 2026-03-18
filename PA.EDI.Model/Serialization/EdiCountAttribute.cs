namespace PA.EDI.Model;


/// <summary>
/// The scope of the EDI Control count.
/// </summary>
public enum EdiCountScope : byte
{
    Segments = 0,

    Messages = 1,

    Groups = 2,
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, Inherited = false, AllowMultiple = false)]
public sealed class EdiCountAttribute : EdiAttribute
{
    public EdiCountScope Scope { get; }

    public EdiCountAttribute(EdiCountScope scope) {
        Scope = scope;
    }

    public override string ToString() => $"{Scope} count";
}
