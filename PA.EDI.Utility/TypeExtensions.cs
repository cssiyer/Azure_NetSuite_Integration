using System.Reflection;

namespace PA.EDI.Utility;

public static class TypeExtensions
{

    public static bool AssignableToTypeName(this Type type, string fullTypeName, out Type match)
    {
        Type current = type;

        while (current != null)
        {
            if (string.Equals(current.FullName, fullTypeName, StringComparison.Ordinal))
            {
                match = current;
                return true;
            }

            current = current.BaseType;
        }

        foreach (Type i in type.GetInterfaces())
        {
            if (string.Equals(i.Name, fullTypeName, StringComparison.Ordinal))
            {
                match = type;
                return true;
            }
        }

        match = null;
        return false;
    }

    public static bool AssignableToTypeName(this Type type, string fullTypeName)
    {
        Type match;
        return type.AssignableToTypeName(fullTypeName, out match);
    }
}