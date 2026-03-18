namespace PA.EDI.Model;

public interface IEdiCondition
{
    bool SatisfiedBy(string value);
}
