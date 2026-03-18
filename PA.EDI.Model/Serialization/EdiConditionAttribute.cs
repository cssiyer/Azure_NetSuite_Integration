namespace PA.EDI.Model;

public enum EdiConditionCheckType
{
    Equal = 1,

    NotEqual = 2
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = true)]
public abstract class EdiConditionBaseAttribute : EdiPathAttribute, IEdiCondition
{
    /// <summary>
    /// The value used to compare against.
    /// </summary>
    public string MatchValue { get; }

    public EdiConditionBaseAttribute(string matchValue)
        : base(new EdiPath()) {
        MatchValue = matchValue;
    }

    /// <summary>
    /// Checks if the condition is satisfied.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    public abstract bool SatisfiedBy(string value);

    /// <summary>
    /// Returns a string that represents the condition.
    /// </summary>
    /// <returns></returns>
    public override string ToString() => $"Condition = {MatchValue}";
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, Inherited = true, AllowMultiple = true)]
public sealed class EdiConditionAttribute : EdiConditionBaseAttribute
{
    /// <summary>
    /// Possible values to check against.
    /// </summary>
    public string[] Options { get; }

    public EdiConditionCheckType CheckFor { get; set; } = EdiConditionCheckType.Equal;
    
    public EdiConditionAttribute(string matchValue)
        : base(matchValue) {
    }

    /// <summary>
    /// Creates a Condition attribute by passing the two possible values to check against.
    /// </summary>
    /// <param name="optionOne">One of the possible expected values</param>
    /// <param name="optionTwo">The second possibly expected value</param>
    public EdiConditionAttribute(string optionOne, string optionTwo)
        : base(null) {
        Options = [optionOne, optionTwo];
    }

    /// <summary>
    /// Creates a Condition attribute by passing the multiple (more than two) values to check against.
    /// </summary>
    /// <param name="optionOne">One of the possible expected values</param>
    /// <param name="optionTwo">The second possibly expected value</param>
    /// <param name="options">The rest values.</param>
    public EdiConditionAttribute(string optionOne, string optionTwo, params string[] options)
      : base(null) {
        Options = options.Concat([optionOne, optionTwo]).ToArray();
    }

    /// <summary>
    /// Checks if the condition is satisfied.
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    public override bool SatisfiedBy(string value) {
        switch (CheckFor) {
            case EdiConditionCheckType.Equal:
                return Options == null ? MatchValue == value : Options.Contains(value);
            case EdiConditionCheckType.NotEqual:
                return Options == null ? MatchValue != value : !Options.Contains(value);
            default:
                throw new ArgumentOutOfRangeException(nameof(CheckFor), $"Not expected {CheckFor}");
        }
    }
    
    /// <summary>
    /// Returns a string that represents the condition.
    /// </summary>
    /// <returns></returns>
    public override string ToString() {
        switch (CheckFor) {
            case EdiConditionCheckType.Equal:
                if(Options == null || Options.Length == 1) {
                    return $"Condition = {MatchValue}";
                }
                return $"Condition in ({string.Join(", ", Options)})";
            case EdiConditionCheckType.NotEqual:
                if(Options == null || Options.Length == 1) {
                    return $"Condition != {MatchValue}";
                }
                return $"Condition not in ({string.Join(", ", Options)})";
            default:
                throw new EdiException($"Unexpected condition type {CheckFor}");
        }
    }
}
