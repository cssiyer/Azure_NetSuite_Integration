namespace PA.EDI.Model;

public enum EdiConditionStackMode : byte
{
    All = 0,

    Any = 1
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
public sealed class EdiAnyAttribute : EdiAttribute
{
}
