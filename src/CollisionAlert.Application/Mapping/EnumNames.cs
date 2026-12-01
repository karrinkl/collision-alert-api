using System.Text;

namespace CollisionAlert.Application.Mapping;

/// <summary>Преобразование имён перечислений в snake_case для API и обратно.
/// При разборе регистр и знаки подчёркивания не учитываются.</summary>
public static class EnumNames
{
    public static string ToApi<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var name = value.ToString();
        var builder = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (i > 0 && char.IsUpper(ch))
                builder.Append('_');
            builder.Append(char.ToLowerInvariant(ch));
        }
        return builder.ToString();
    }

    public static bool TryParse<TEnum>(string? text, out TEnum value)
        where TEnum : struct, Enum
    {
        value = default;
        if (text is null)
            return false;
        var normalized = text.Replace("_", string.Empty);
        foreach (var name in Enum.GetNames<TEnum>())
        {
            if (string.Equals(name, normalized,
                    StringComparison.OrdinalIgnoreCase))
            {
                value = Enum.Parse<TEnum>(name);
                return true;
            }
        }
        return false;
    }
}
