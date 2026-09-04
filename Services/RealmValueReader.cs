using Realms;

namespace LazerDifficultyCleaner.GUI;

public static class RealmValueReader
{
    public static string GetString(IRealmObjectBase obj, string property)
    {
        try
        {
            return obj.DynamicApi.Get<string>(property) ?? "";
        }
        catch (Exception ex)
        {
            throw ReadError(obj, property, ex);
        }
    }

    public static int GetInt(IRealmObjectBase obj, string property)
    {
        try
        {
            return obj.DynamicApi.Get<int>(property);
        }
        catch (Exception ex)
        {
            throw ReadError(obj, property, ex);
        }
    }

    public static double GetDouble(IRealmObjectBase obj, string property)
    {
        try
        {
            return obj.DynamicApi.Get<double>(property);
        }
        catch (Exception ex)
        {
            throw ReadError(obj, property, ex);
        }
    }

    public static bool GetBool(IRealmObjectBase obj, string property)
    {
        try
        {
            return obj.DynamicApi.Get<bool>(property);
        }
        catch (Exception ex)
        {
            throw ReadError(obj, property, ex);
        }
    }

    public static Guid GetGuid(IRealmObjectBase obj, string property)
    {
        try
        {
            return obj.DynamicApi.Get<Guid>(property);
        }
        catch (Exception ex)
        {
            throw ReadError(obj, property, ex);
        }
    }

    private static InvalidOperationException ReadError(
        IRealmObjectBase obj,
        string property,
        Exception innerException
    ) =>
        new(
            $"Could not read property '{property}' from Realm object '{obj.GetType().Name}'.",
            innerException
        );
}
