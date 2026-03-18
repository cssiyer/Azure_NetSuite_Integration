namespace PA.EDI.Model;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
public class EdiPathAttribute : EdiAttribute
{
    private EdiPath _Path;

    public string Path {
        get { return _Path; }
        set { _Path = (EdiPath)value; }
    }

    internal EdiPath PathInternal => _Path;

    public string Segment => _Path.Segment;

    public int ElementIndex => _Path.ElementIndex;

    public int ComponentIndex => _Path.ComponentIndex;

    public EdiPathAttribute(string path) 
        : this((EdiPath)path){

    }

    public EdiPathAttribute(string segmentPart, string elementPart, string componentPart) 
        : this(new EdiPath(new EdiPathFragment(segmentPart), new EdiPathFragment(elementPart), new EdiPathFragment(componentPart))) {

    }

    public EdiPathAttribute(EdiPath path) {
        _Path = path;
    }

    public override string ToString() => $"Path = {_Path.ToString("o")}";
}
