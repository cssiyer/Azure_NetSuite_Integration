using PA.EDI.Utility;

namespace PA.EDI.Model;

internal class EdiStructure {
    private static readonly ThreadSafeStore<Type, EdiTypeDescriptor> typeStore = new ThreadSafeStore<Type, EdiTypeDescriptor>(GetTypeDescriptor);
    private readonly EdiStructureType _StructureType;
    private readonly EdiStructure _Container;
    private readonly int _Index;
    private readonly object _Instance;
    private readonly EdiTypeDescriptor _Descriptor;
    private readonly Queue<EdiEntry> _CachedReads;
    private readonly EdiConditionAttribute[] _Conditions;
    private readonly EdiConditionStackMode _ConditionStackMode;
    private bool _isClosed;

    public EdiStructureType StructureType {
        get { return _StructureType; }
    }
    

    public EdiStructure Container {
        get { return _Container; }
    }

    public EdiTypeDescriptor Descriptor {
        get { return _Descriptor; }
    }

    public int Index {
        get { return _Index; }
    }

    public object Instance {
        get { return _Instance; }
    }


    public Queue<EdiEntry> CachedReads {
        get { return _CachedReads; }
    }

    public EdiConditionAttribute[] Conditions {
        get { return _Conditions; }
    }

    public EdiConditionStackMode ConditionStackMode {
        get { return _ConditionStackMode; }
    }

    public bool IsClosed {
        get { return _isClosed; }
    }

    public bool IsGroup {
        get { return Descriptor.IsSegmentGroup; }
    }

    public EdiPath GroupStart {
        get {
            return Descriptor.SegmentGroupInfo.StartInternal;
        }
    }

    public EdiPath? SequenceEnd {
        get {
            return Descriptor.SegmentGroupInfo.SequenceEndInternal;
        }
    }

    public EdiPath[] GroupMembers {
        get {
            return Descriptor.SegmentGroupInfo.Members;
        }
    }

    public bool GroupContains(string segmentName) => Descriptor.SegmentGroupInfo.Contains(segmentName);

    public EdiStructure(EdiStructureType structureType, object instance)
        : this(structureType, null, null, instance, 0, new Queue<EdiEntry>()) {
    }

    public EdiStructure(EdiStructureType structureType, EdiStructure parent, EdiPropertyDescriptor property, object instance)
        : this(structureType, 
               parent, 
               property, 
               instance, 
               (structureType == EdiStructureType.Element && property.PathInfo.PathInternal.Element.HasIndex) ? property.PathInfo.PathInternal.Element.Index : 0, 
               new Queue<EdiEntry>()) {
    }

    public EdiStructure(EdiStructureType structureType, EdiStructure parent, EdiPropertyDescriptor property, object instance, int index, Queue<EdiEntry> cache) {
        ValidationUtils.ArgumentNotNull(instance, "instance");
        _StructureType = structureType;
        _Container = parent;
        _Instance = instance;
        _Index = index;
        _Descriptor = typeStore.Get(instance.GetType());
        _CachedReads = cache;
        _Conditions = Descriptor.Attributes.OfType<EdiConditionAttribute>().Concat(property?.Conditions ?? []).ToArray();
        _ConditionStackMode = _Conditions.Length > 0 && (
            property?.ConditionStackMode == EdiConditionStackMode.Any ||
            Descriptor.Attributes.OfType<EdiAnyAttribute>().Any())
            ? EdiConditionStackMode.Any : EdiConditionStackMode.All;
    }

    private static EdiTypeDescriptor GetTypeDescriptor(Type type) => new EdiTypeDescriptor(type);

    public EdiPropertyDescriptor[] GetMatchingProperties(EdiStructureType sructureType) =>
        Descriptor.Properties.Where(p => p.Attributes.OfType(sructureType).Any()).ToArray();

    public EdiPropertyDescriptor[] GetMatchingProperties(string segmentName) =>
        Descriptor.Properties.Where(p => p.PathInfo?.PathInternal.Segment.Equals(segmentName) == true).ToArray();

    public IEnumerable<EdiPropertyDescriptor> GetOrderedProperties(IEdiGrammar grammar) =>
        GetOrderedProperties(new EdiPathComparer(grammar));

    public IEnumerable<EdiPropertyDescriptor> GetOrderedProperties(IComparer<EdiPath> comparer) =>
        Descriptor.Properties.OrderBy(p => p.PathInfo?.PathInternal ?? default(EdiPath), comparer);
    
    public override string ToString() {
        var text = new System.Text.StringBuilder();
        text.Append($"{StructureType}");
        switch (StructureType) {
            case EdiStructureType.Element:
                text.Append($" {Descriptor.Attributes.OfType<EdiPathAttribute>().FirstOrDefault()?.PathInternal.ToString("e")}"); // element
                break;
            case EdiStructureType.SegmentGroup:
                text.Append($" {GroupStart.ToString("s")}"); // only segment
                break;
            default:
                text.Append($" {Descriptor.Attributes.OfType<EdiPathAttribute>().FirstOrDefault()?.PathInternal.ToString("s")}"); // the rest
                break;
        }
        if (Index > 0)
            text.Append($"[{Index + 1}]");
        return text.ToString();
    }

    public void Close() {
        if (_isClosed)
            throw new EdiException("Cannot close an already closed Structure");
        _isClosed = true;
    }
}
