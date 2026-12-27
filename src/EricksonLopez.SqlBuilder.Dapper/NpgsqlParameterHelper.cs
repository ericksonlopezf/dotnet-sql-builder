// Copyright © Erickson Lopez. MIT License.
using System.Data;
using System.Reflection;
using System.Threading;

namespace EricksonLopez.SqlBuilder.Dapper;

internal static class NpgsqlParameterHelper
{
    private static PropertyInfo? _npgsqlDbTypeProperty;
    private static bool _initialized;

    public static void SetJsonb(IDbDataParameter parameter)
    {
        if (parameter.GetType().Name != "NpgsqlParameter") return;

        if (!Volatile.Read(ref _initialized))
        {
            var prop = parameter.GetType().GetProperty("NpgsqlDbType");
            _npgsqlDbTypeProperty = prop;
            Volatile.Write(ref _initialized, true);
        }

        // NpgsqlDbType.Jsonb is 36
        _npgsqlDbTypeProperty?.SetValue(parameter, 36);
    }
}
