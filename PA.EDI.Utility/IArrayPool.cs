namespace PA.EDI.Utility;

public interface IArrayPool<T>
{
    T[] Rent(int minimumLength);
    void Return(T[] array);
}
